using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace SunriseHostel.Application.Agents;

public interface IAgentFactory
{
    AIAgent CreateAgent(
        string name,
        string instructions,
        IList<AITool>? tools = null);
}
