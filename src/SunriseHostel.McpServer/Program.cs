using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SunriseHostel.Infrastructure.DependencyInjection;
using SunriseHostel.McpServer;

var builder = Host.CreateApplicationBuilder(args);

var dataDirectory = GetArgument(args, "--data-directory")
    ?? Path.Combine(AppContext.BaseDirectory, "Data");

builder.Services.AddSunriseHostelInfrastructure(
    dataDirectory);

builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithTools<HostelMcpTools>();

await builder.Build().RunAsync();

static string? GetArgument(string[] args, string name)
{
    var index = Array.IndexOf(args, name);
    return index >= 0 && index + 1 < args.Length
        ? args[index + 1]
        : null;
}
