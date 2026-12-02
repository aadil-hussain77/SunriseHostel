using SunriseHostel.Infrastructure.Mcp;

namespace SunriseHostel.UnitTests;

public sealed class CurrentStatusAndBookingRegressionTests
{
    [Fact]
    public async Task Mcp_client_returns_current_kitchen_status()
    {
        var solutionDirectory = FindSolutionDirectory();
        var serverProjectPath = Path.Combine(
            solutionDirectory,
            "src",
            "SunriseHostel.McpServer",
            "SunriseHostel.McpServer.csproj");
        var dataDirectory = Path.Combine(solutionDirectory, "data");

        await using var connection = new McpConnectionManager(
            serverProjectPath,
            dataDirectory);
        var client = new KitchenMcpClient(connection);

        var status = await client.GetKitchenStatusAsync();

        Assert.False(string.IsNullOrWhiteSpace(status.CurrentTime));
        Assert.NotNull(status.Menu);
    }

    private static string FindSolutionDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null &&
               !File.Exists(Path.Combine(directory.FullName, "SunriseHostel.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new DirectoryNotFoundException(
                "Could not locate the SunriseHostel solution directory.");
    }
}
