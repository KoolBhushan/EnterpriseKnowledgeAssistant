using EnterpriseKnowledgeAssistant.Application.Features.Chat.Commands;
using EnterpriseKnowledgeAssistant.Application.Features.Documents.Commands;
using EnterpriseKnowledgeAssistant.Application.Features.Documents.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace EnterpriseKnowledgeAssistant.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<IngestDocumentUseCase>();
        services.AddScoped<DeleteDocumentUseCase>();
        services.AddScoped<ListDocumentsUseCase>();
        services.AddScoped<AskQuestionUseCase>();

        return services;
    }
}
