using SunriseHostel.Application.Agents;
using SunriseHostel.Application.Approvals;
using SunriseHostel.Application.Mcp;
using SunriseHostel.Domain.Approval;
using SunriseHostel.Domain.Context;
using SunriseHostel.Domain.Models;
using SunriseHostel.Infrastructure.Approvals;

namespace SunriseHostel.UnitTests;

public sealed class KitchenReadOnlyRegressionTests
{
    [Fact]
    public async Task Explicit_read_only_kitchen_status_request_does_not_become_an_order()
    {
        var client = new FakeKitchenClient();
        var specialist = new KitchenSpecialist(
            client,
            new ApprovalService(
                new InMemoryApprovalRepository(),
                new NoOpApprovalActionExecutor(),
                new ApprovalPolicy([ApprovalAction.PlaceKitchenOrder])));

        var result = await specialist.HandleAsync(
            new GuestContext("guest-305", "305"),
            "status-session",
            "Show the current kitchen opening status only. Do not place an order.");

        Assert.True(result.Success);
        Assert.Contains("kitchen is open", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(result.RequiresApproval);
        Assert.Equal(1, client.StatusCalls);
        Assert.Equal(0, client.OrderCalls);
    }

    private sealed class FakeKitchenClient : IKitchenMcpClient
    {
        public int StatusCalls { get; private set; }
        public int OrderCalls { get; private set; }
        public IReadOnlySet<string> AllowedTools => new HashSet<string>();

        public Task<KitchenStatusToolResponse> GetKitchenStatusAsync(
            CancellationToken cancellationToken = default)
        {
            StatusCalls++;
            return Task.FromResult(new KitchenStatusToolResponse(
                true,
                "12:00",
                "Lunch",
                [new MenuItem
                {
                    ItemId = "sandwich",
                    Name = "Sandwich",
                    Price = 8m,
                    Stock = 2,
                    Allergens = []
                }]));
        }

        public Task<KitchenOrderToolResponse> PlaceKitchenOrderAsync(
            KitchenOrderToolRequest request,
            CancellationToken cancellationToken = default)
        {
            OrderCalls++;
            throw new InvalidOperationException("Read-only request attempted to place an order.");
        }
    }

    private sealed class NoOpApprovalActionExecutor : IApprovalActionExecutor
    {
        public Task<string> ExecuteAsync(
            ApprovalRequest request,
            CancellationToken cancellationToken = default) =>
            Task.FromResult("not used");
    }
}
