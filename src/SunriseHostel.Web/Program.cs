
using SunriseHostel.Infrastructure.DependencyInjection;
using SunriseHostel.Application.Agents;
using SunriseHostel.Application.Approvals;
using SunriseHostel.Domain.Context;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

// Resolve the mock data directory from the solution structure.
var dataDirectory = Path.GetFullPath(
    Path.Combine(
        builder.Environment.ContentRootPath,
        "..",
        "..",
        "data"));

// Resolve the MCP server project path from appsettings.json.
var configuredMcpPath =
    builder.Configuration["Mcp:ServerProjectPath"]
    ?? throw new InvalidOperationException(
        "Mcp:ServerProjectPath is not configured.");

var mcpServerProjectPath = Path.GetFullPath(
    Path.Combine(
        builder.Environment.ContentRootPath,
        configuredMcpPath));

// Register application infrastructure and MCP clients.
builder.Services.AddSunriseHostelInfrastructure(dataDirectory);

builder.Services.AddSunriseHostelMcpClients(
    mcpServerProjectPath,
    dataDirectory);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/", () => Results.Ok(new
{
    Application = "Sunrise Hostel Concierge",
    Status = "Running"
}));

app.MapPost("/api/sessions", (
    SessionStartRequest request,
    IConversationContextStore contextStore) =>
{
    if (string.IsNullOrWhiteSpace(request.GuestId) ||
        string.IsNullOrWhiteSpace(request.Room))
    {
        return Results.BadRequest(new
        {
            Error = "GuestId and Room are required to start a local guest session."
        });
    }

    var session = contextStore.Create(
        new GuestContext(request.GuestId, request.Room));

    return Results.Ok(new
    {
        session.SessionId,
        session.GuestContext.GuestId,
        session.GuestContext.Room
    });
});

app.MapPost("/api/concierge/messages", async (
    ConciergeMessageRequest request,
    ConciergeOrchestrator orchestrator,
    IConversationContextStore contextStore,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.SessionId) ||
        string.IsNullOrWhiteSpace(request.Message))
    {
        return Results.BadRequest(new
        {
            Error = "SessionId and Message are required."
        });
    }

    try
    {
        var response = await orchestrator.HandleAsync(
            new OrchestratorRequest(
                request.SessionId,
                contextStore.Get(request.SessionId).GuestContext,
                request.Message),
            cancellationToken);

        return response.Success
            ? Results.Ok(response)
            : Results.BadRequest(response);
    }
    catch (KeyNotFoundException exception)
    {
        return Results.NotFound(new { Error = exception.Message });
    }
});

app.MapPost("/api/approvals/{approvalId}/resolve", async (
    string approvalId,
    ApprovalResolutionRequest request,
    ApprovalService approvalService,
    IConversationContextStore contextStore,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.SessionId))
    {
        return Results.BadRequest(new
        {
            Error = "SessionId is required."
        });
    }

    try
    {
        var approval = await approvalService.ResolveAsync(
            approvalId,
            request.SessionId,
            contextStore.Get(request.SessionId).GuestContext,
            request.Approved,
            cancellationToken);

        contextStore.Get(request.SessionId).AddAssistantMessage(
            approval.ExecutionMessage ??
            $"Approval request {approval.Status.ToString().ToLowerInvariant()}.");

        return Results.Ok(new
        {
            approval.ApprovalId,
            approval.Status,
            approval.ExecutionMessage,
            approval.ResolvedAt
        });
    }
    catch (KeyNotFoundException exception)
    {
        return Results.NotFound(new { Error = exception.Message });
    }
    catch (UnauthorizedAccessException exception)
    {
        return Results.Forbid();
    }
    catch (InvalidOperationException exception)
    {
        return Results.Conflict(new { Error = exception.Message });
    }
});

app.Run();

public sealed record ConciergeMessageRequest(
    string SessionId,
    string Message);

public sealed record SessionStartRequest(
    string GuestId,
    string Room);

public sealed record ApprovalResolutionRequest(
    string SessionId,
    bool Approved);
