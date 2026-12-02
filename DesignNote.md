# Design Note

1. **Why an orchestrator and two specialists?** 

The orchestrator owns conversation context, routing, execution budgets, and response composition, while `BookingSpecialist` and `KitchenSpecialist` isolate domain rules and reduce accidental cross-domain actions. 

**Delegation is implemented in `ConciergeOrchestrator.HandleAsync`**: it creates the specialist tools through `SpecialistToolSet.CreateTools`, which exposes `booking_specialist` and `kitchen_specialist` via `AIFunctionFactory`; direct kitchen menu requests can also be routed directly to `KitchenSpecialist`. 

A single agent could answer both domains, but it would have a larger tool and policy surface, weaker separation of responsibilities, and more reliance on prompt compliance. The current design makes it easier to test, restrict, and evolve booking and kitchen behavior independently while still allowing the orchestrator to call both for a combined request.

2. **How are approval and tool access enforced?** 

**Approval is enforced in application code, not just instructions**: `ApprovalPolicy` defines required actions, `ApprovalService` creates or resolves pending approvals, and `BookingSpecialist`/`KitchenSpecialist` only execute mutating actions through that service. Read-only booking and kitchen status operations do not create approvals; configured actions such as check-in, checkout, and kitchen orders do. 

**Tool access is also code-restricted**: `BookingMcpClient` and `KitchenMcpClient` use separate allow-lists from `McpToolNames`, and `EnsureAllowed` rejects a client attempting to call a tool outside its domain. The orchestrator's `ExecutionBudget` limits model calls, specialist calls, and calls per tool, while trusted guest identity and room context come from the server-side session rather than the model message. 

**A system prompt is useful for guidance**, but it is not a security boundary because models can misunderstand, omit, or be influenced away from instructions; deterministic policy checks, allow-lists, trusted context, and approval gates are required for enforcement.

3. **How were the hard cases tested?** 

Focused regression tests cover MCP kitchen status retrieval and data loading, explicit read-only kitchen wording such as `Show the current kitchen opening status only. Do not place an order.`, and the guarantee that no order call or approval is produced. 

Booking coverage verifies fresh JSON lookup, process-local status changes, and natural-language questions such as `When is my checkout, and which room am I in?`, which must not be mistaken for a request about another room. 

Existing serialization and direct kitchen specialist tests were rerun alongside these regressions; the final focused unit-test run passed all 6 tests. The MCP regression also verifies the real stdio client/server path, while fake clients isolate specialist behavior and make unintended order execution fail immediately.
