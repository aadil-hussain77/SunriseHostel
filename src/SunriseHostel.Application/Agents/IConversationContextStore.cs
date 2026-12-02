using SunriseHostel.Domain.Context;

namespace SunriseHostel.Application.Agents;

public interface IConversationContextStore
{
    ConversationContext Create(GuestContext guestContext);

    ConversationContext Get(string sessionId);
}
