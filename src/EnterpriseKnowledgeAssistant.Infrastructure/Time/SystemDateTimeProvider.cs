using EnterpriseKnowledgeAssistant.Application.Abstractions.Time;

namespace EnterpriseKnowledgeAssistant.Infrastructure.Time;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
