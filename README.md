# SunriseHostel

SunriseHostel is a .NET 10 hostel concierge application. It provides booking assistance, kitchen/menu information, food-order validation, human approval workflows, an MCP server, and a Foundry-backed orchestrator.

### Demo Video Link

https://nagarro-my.sharepoint.com/:v:/p/aadil_hussain/IQCDh7Jg-OtvSofxENZ6O-bGAbbtrKbzIsB90Te2u4sKR3Y?e=1UIpFB

The current implementation is intentionally lightweight and local-only:

- JSON files provide mock booking, menu, and kitchen-hours data.
- The Foundry model provides the orchestrator's delegation and response composition.
- Booking and Kitchen specialists are exposed to the orchestrator as separate tools.
- Specialist business tools are served through the local MCP server.
- Conversation sessions, approvals, booking updates, and menu stock changes are stored in memory.
- No database, production authentication provider, external order system, or production hosting configuration is required.

## Current functionality

### Orchestration and context

- Uses the configured Foundry endpoint and model deployment for the orchestrator.
- Delegates complete booking instructions to `booking_specialist`.
- Delegates complete kitchen instructions to `kitchen_specialist`.
- Can call both specialist tools for a request spanning booking and kitchen topics.
- Combines specialist responses into one guest-facing response.
- Keeps bounded short-term conversation history per local session.
- Establishes guest ID and room once when a local session is created.
- Does not accept guest ID or room in normal message requests.
- Blocks requests that explicitly target a different room.
- Allows natural-language questions such as "which room am I in?" while still blocking explicit references to another room identifier.
- Declines requests unrelated to booking or kitchen functionality.
- Enforces model, specialist, and per-tool execution budgets.

### Booking functionality

- Look up a booking using the trusted session guest context.
- Validate check-in requests.
- Validate checkout requests.
- Require approval according to the configured approval policy.
- Execute approved check-in and checkout actions in memory.
- Add approval results back to the conversation history.

### Kitchen functionality

- Read kitchen opening hours.
- Determine whether the kitchen is currently open.
- Treat explicit read-only wording such as "Do not place an order" as a status request, not an order request.
- Return menu items, prices, stock, and allergens.
- Validate menu items and quantities for an order.
- Check available stock before accepting an order.
- Require approval according to the configured approval policy.
- Execute approved orders in memory and reduce the in-memory stock count.

### MCP functionality

The MCP server exposes these tools:

| Tool | Purpose |
|---|---|
| `booking_get` | Get a booking for the trusted guest and room |
| `booking_request_action` | Validate a check-in or checkout request |
| `kitchen_get_status` | Get kitchen status and menu data |
| `kitchen_place_order` | Validate a kitchen order |

The Booking and Kitchen MCP clients have separate allow-lists. Booking code cannot call Kitchen MCP tools, and Kitchen code cannot call Booking MCP tools.

The Web application starts the MCP server automatically when a specialist needs to call a business tool.

## Architecture

```text
Local client
    |
    +--> POST /api/sessions
    |        creates trusted in-memory guest context
    |
    +--> POST /api/concierge/messages
             |
             v
      ConversationContextStore
             |
             v
      Foundry Concierge Orchestrator
             |
             +--> booking_specialist tool
             |        |
             |        v
             |   BookingSpecialist --> BookingMcpClient --> MCP Server
             |
             +--> kitchen_specialist tool
             |        |
             |        v
             |   KitchenSpecialist --> KitchenMcpClient --> MCP Server
             |
             +--> ApprovalService --> InMemoryApprovalActionExecutor
                                      |
                                      +--> In-memory booking status
                                      +--> In-memory kitchen stock
```

The model does not receive guest identity from the user message. Specialist tools capture the trusted session context supplied by the application.

### Projects

| Project | Responsibility |
|---|---|
| `SunriseHostel.Domain` | Domain models such as bookings, menu items, orders, and approvals |
| `SunriseHostel.Application` | Orchestration contracts, context, specialist tools, approval workflow, policies, and MCP contracts |
| `SunriseHostel.Infrastructure` | Foundry client, JSON repositories, services, MCP clients, and in-memory action execution |
| `SunriseHostel.Web` | ASP.NET Core HTTP API and local session bootstrap |
| `SunriseHostel.McpServer` | Local MCP server exposing hostel tools |
| `SunriseHostel.UnitTests` | Unit and regression tests for booking, kitchen, MCP, and approval behavior |
| `SunriseHostel.IntegrationTests` | Integration coverage for application workflows |
| `SunriseHostel.ContractTests` | MCP/API contract coverage |

## Prerequisites

- .NET SDK `10.0.402` or a compatible .NET 10 SDK
- Visual Studio 2026 or another .NET-compatible IDE
- A valid Foundry-compatible endpoint, model deployment, and API key for concierge message requests

The required SDK version is defined in `global.json`.

## Run with Visual Studio

1. Open `SunriseHostel.slnx` in Visual Studio.
2. Right-click `src/SunriseHostel.Web` and select **Set as Startup Project**.
3. Press **F5** or **Ctrl+F5**.
4. The application starts using the HTTP launch profile at:

```text
http://localhost:5099
```

The MCP server does not need to be started separately. The Web application starts it automatically when a specialist calls an MCP tool.

## Run with the .NET CLI

From the repository root:

```powershell
dotnet restore SunriseHostel.slnx
dotnet run --project src/SunriseHostel.Web/SunriseHostel.Web.csproj
```

To build the solution without starting it:

```powershell
dotnet build SunriseHostel.slnx
```

## Configure Foundry

The main Web configuration is in `src/SunriseHostel.Web/appsettings.json`:

```json
{
  "Mcp": {
    "ServerProjectPath": "../SunriseHostel.McpServer/SunriseHostel.McpServer.csproj"
  },
  "Foundry": {
    "ProjectEndpoint": "https://your-resource.openai.azure.com/openai/v1",
    "ModelDeployment": "your-model-deployment"
  },
  "ExecutionBudget": {
    "MaxModelCalls": 6,
    "MaxSpecialistCalls": 4,
    "MaxCallsPerTool": 2
  },
  "Approval": {
    "RequiredActions": [
      "CheckIn",
      "CheckOut",
      "PlaceKitchenOrder"
    ]
  }
}
```

The Foundry agent factory supports:

- `Foundry:ProjectEndpoint`
- `Foundry:ModelDeployment`
- `Foundry:ApiKey`

Do not commit an API key to `appsettings.json`. For local development, store it in User Secrets:

```powershell
dotnet user-secrets set "Foundry:ApiKey" "your-api-key" --project src/SunriseHostel.Web/SunriseHostel.Web.csproj
```

The current implementation uses an OpenAI-compatible client against the configured Foundry endpoint. The model performs orchestration and delegates to the specialist tools; the specialist tools continue to enforce business rules in code.

## Basic health check

```powershell
Invoke-RestMethod http://localhost:5099/ | ConvertTo-Json
```

Expected response:

```json
{
  "application": "Sunrise Hostel Concierge",
  "status": "Running"
}
```

## HTTP API

### 1. Start a local guest session

This endpoint simulates the application identifying the logged-in guest. In a real application, the guest ID and room would come from authentication or an application session. The returned session stores the trusted context in memory.

Endpoint:

```text
POST /api/sessions
```

Request body:

```json
{
  "guestId": "guest-305",
  "room": "305"
}
```

PowerShell example:

```powershell
$body = @{
    guestId = "guest-305"
    room = "305"
} | ConvertTo-Json

$session = Invoke-RestMethod `
    -Method Post `
    -Uri "http://localhost:5099/api/sessions" `
    -ContentType "application/json" `
    -Body $body

$session
```

Save the returned `sessionId`. Normal conversation and approval requests use only this session ID.

### 2. Send a concierge message

Endpoint:

```text
POST /api/concierge/messages
```

Request body:

```json
{
  "sessionId": "returned-session-id",
  "message": "What is my booking status?"
}
```

PowerShell example:

```powershell
$body = @{
    sessionId = $session.sessionId
    message = "What is my booking status?"
} | ConvertTo-Json

$response = Invoke-RestMethod `
    -Method Post `
    -Uri "http://localhost:5099/api/concierge/messages" `
    -ContentType "application/json" `
    -Body $body

$response
```

The message does not contain a guest ID or room number. The orchestrator and specialist tools use the context stored for the session.

Example messages:

```json
{
  "sessionId": "returned-session-id",
  "message": "When is my checkout, and which room am I in?"
}
```

```json
{
  "sessionId": "returned-session-id",
  "message": "Order a vegetable sandwich and a coffee to my room."
}
```

```json
{
  "sessionId": "returned-session-id",
  "message": "I check out tomorrow at 7 am. Can I get breakfast ready?"
}
```

The last example can be delegated to both specialist tools. The orchestrator combines their results into one response.

A response can include:

```json
{
  "success": true,
  "sessionId": "returned-session-id",
  "message": "Your request is awaiting approval.",
  "requiresApproval": true,
  "approvalId": "approval-id",
  "specialistName": "Orchestrator",
  "participants": ["Booking", "Kitchen"]
}
```

### 3. Resolve an approval

Endpoint:

```text
POST /api/approvals/{approvalId}/resolve
```

Request body:

```json
{
  "sessionId": "returned-session-id",
  "approved": true
}
```

PowerShell example:

```powershell
$body = @{
    sessionId = $session.sessionId
    approved = $true
} | ConvertTo-Json

Invoke-RestMethod `
    -Method Post `
    -Uri "http://localhost:5099/api/approvals/$approvalId/resolve" `
    -ContentType "application/json" `
    -Body $body
```

An approved request returns the approval status and execution message. The result is also added to the conversation history so the next message can continue the session.

Set `approved` to `false` to reject a pending request. Approval requests expire after five minutes by default.

## Example local booking workflow

The sample data contains a booked guest:

- Guest ID: `guest-204`
- Room: `204`
- Status: `Booked`

1. Start the Web application.
2. Create a session for `guest-204` and room `204`.
3. Send `Please check me in`.
4. Copy the returned `approvalId`.
5. Resolve the approval using the same `sessionId`.
6. The booking status changes to `CheckedIn` in memory.

For checkout, create a session for a checked-in guest such as `guest-305` or `guest-221` and send a checkout request.

## Example local kitchen workflow

1. Create a session for `guest-305` and room `305`.
2. Send `Is the kitchen open now?`.
3. Send a follow-up such as `And what is on the menu?` using the same session ID.
4. Send `Order a fresh coffee`.
5. Copy the returned `approvalId`.
6. Approve the request.
7. The order is confirmed and the item stock is reduced in memory.

The orchestrator uses the conversation history for follow-ups. It also declines unrelated requests, such as weather questions, and blocks explicit requests for another room's booking.

Read-only status requests can be made explicitly:

```text
Show the current kitchen opening status only. Do not place an order.
```

The response includes the current kitchen status (`open` or `closed`), does not invoke order handling, and does not require approval.

## Sample data

The application reads these files from the repository `data` folder:

- `data/guests-bookings.json`
- `data/menu.json`
- `data/kitchen-hours.json`

The Web application resolves the data directory from the local solution structure. The MCP server copies the same data files to its output `Data` directory during build.

## In-memory behavior

The following data is reset when the Web application restarts:

- Conversation sessions and message history
- Pending approvals
- Approved and rejected approval history
- Updated booking statuses
- Reduced menu stock
- Confirmed order state

The original JSON files are not modified by the application.

## Current limitations

This implementation is intended for local Visual Studio demonstration and assignment evaluation. The following remain intentionally local or deferred:

- The session-start endpoint simulates a logged-in guest; there is no real authentication provider.
- Conversation and approval state are not durable.
- The MCP server is launched locally through `dotnet run`.
- There is no production order or booking integration.
- There are no health checks or telemetry.
- Date/time extraction and advanced natural-language parsing remain limited.
- Overnight kitchen-hour handling is not implemented.
- Automated unit, integration, and contract test coverage remains deferred.

The application is not intended for production deployment.
