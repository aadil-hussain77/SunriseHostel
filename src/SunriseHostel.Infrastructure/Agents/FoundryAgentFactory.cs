
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OpenAI;
using System.ClientModel;
using SunriseHostel.Application.Agents;

namespace SunriseHostel.Infrastructure.Agents;

public sealed class FoundryAgentFactory : IAgentFactory
{
    private readonly OpenAIClient _client;
    private readonly string _modelDeployment;

    public FoundryAgentFactory(IConfiguration configuration)
    {
        var endpoint = configuration["Foundry:ProjectEndpoint"]
            ?? throw new InvalidOperationException(
                "Foundry:ProjectEndpoint is not configured.");

        var apiKey = configuration["Foundry:ApiKey"]
            ?? configuration["AzureOpenAI:ApiKey"]
            ?? throw new InvalidOperationException(
                "Foundry:ApiKey is not configured.");

        _modelDeployment = configuration["Foundry:ModelDeployment"]
            ?? configuration["AzureOpenAI:ModelDeployment"]
            ?? throw new InvalidOperationException(
                "Foundry:ModelDeployment is not configured.");

        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var endpointUri) ||
            endpointUri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException(
                "Azure OpenAI endpoint must be a valid HTTPS URL.");
        }

        var options = new OpenAIClientOptions
        {
            Endpoint = endpointUri
        };

        _client = new OpenAIClient(
            new ApiKeyCredential(apiKey),
            options);
    }

    public AIAgent CreateAgent(
        string name,
        string instructions,
    IList<AITool>? tools = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(instructions);
        IChatClient chatClient = _client
            .GetChatClient(_modelDeployment)
            .AsIChatClient();

        return chatClient
            .AsAIAgent(
                instructions: instructions,
                name: name,
                tools: tools);
    }
}
