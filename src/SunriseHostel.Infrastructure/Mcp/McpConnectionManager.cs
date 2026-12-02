
using ModelContextProtocol.Client;

namespace SunriseHostel.Infrastructure.Mcp;

public sealed class McpConnectionManager : IAsyncDisposable
{
    private readonly string _serverProjectPath;
    private readonly string _dataDirectory;
    private readonly SemaphoreSlim _connectionLock = new(1, 1);

    private McpClient? _client;
    private bool _disposed;

    public McpConnectionManager(string serverProjectPath, string dataDirectory)
    {
        _serverProjectPath = Path.GetFullPath(serverProjectPath);
        _dataDirectory = Path.GetFullPath(dataDirectory);

        if (!File.Exists(_serverProjectPath))
        {
            throw new FileNotFoundException(
                "MCP server project was not found.",
                _serverProjectPath);
        }
    }

    private async Task<McpClient> GetClientAsync(
        CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (_client is not null)
            return _client;

        await _connectionLock.WaitAsync(cancellationToken);

        try
        {
            if (_client is not null)
                return _client;

            var transport = new StdioClientTransport(
                new StdioClientTransportOptions
                {
                    Name = "SunriseHostel MCP Server",
                    Command = "dotnet",
                    Arguments =
                    [
                        "run",
                        "--no-build",
                        "--project",
                        _serverProjectPath,
                        "--no-launch-profile",
                        "--",
                        "--data-directory",
                        _dataDirectory
                    ],
                    WorkingDirectory =
                        Path.GetDirectoryName(_serverProjectPath)!
                });

            _client = await McpClient.CreateAsync(
                transport,
                cancellationToken: cancellationToken);

            return _client;
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    public async Task<IList<McpClientTool>> ListToolsAsync(
        CancellationToken cancellationToken = default)
    {
        var client = await GetClientAsync(cancellationToken);

        return await client.ListToolsAsync(
            cancellationToken: cancellationToken);
    }

    public async Task<string> CallToolAsync(
        string toolName,
        IReadOnlyDictionary<string, object?> arguments,
        CancellationToken cancellationToken = default)
    {
        var client = await GetClientAsync(cancellationToken);

        var result = await client.CallToolAsync(
            toolName,
            arguments,
            cancellationToken: cancellationToken);

        if (result.IsError == true)
        {
            throw new InvalidOperationException(
                $"MCP tool '{toolName}' returned an error.");
        }

        return string.Join(
            Environment.NewLine,
            result.Content
                .OfType<ModelContextProtocol.Protocol.TextContentBlock>()
                .Select(content => content.Text));
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        _disposed = true;

        await _connectionLock.WaitAsync();

        try
        {
            if (_client is not null)
            {
                await _client.DisposeAsync();
                _client = null;
            }
        }
        finally
        {
            _connectionLock.Release();
            _connectionLock.Dispose();
        }
    }
}
