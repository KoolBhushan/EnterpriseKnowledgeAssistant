using EnterpriseKnowledgeAssistant.Domain.ValueObjects;

namespace EnterpriseKnowledgeAssistant.Application.Abstractions.Security;

/// <summary>
/// Provides the current user context for access-control enforcement.
/// </summary>
public interface IUserContextProvider
{
    UserContext GetCurrentUser();
    void SetCurrentUser(UserContext userContext);
}
