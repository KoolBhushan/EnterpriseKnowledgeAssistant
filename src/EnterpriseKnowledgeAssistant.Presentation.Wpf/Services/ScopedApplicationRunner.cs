using EnterpriseKnowledgeAssistant.Application.Features.Chat.Commands;
using EnterpriseKnowledgeAssistant.Application.Features.Chat.Dtos;
using EnterpriseKnowledgeAssistant.Application.Features.Documents.Commands;
using EnterpriseKnowledgeAssistant.Application.Features.Documents.Dtos;
using EnterpriseKnowledgeAssistant.Application.Features.Documents.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace EnterpriseKnowledgeAssistant.Presentation.Wpf.Services;

/// <summary>
/// Executes Application use cases inside explicit DI scopes on background threads
/// so synchronous SQLite/vector/embedding work never blocks the WPF UI thread.
/// </summary>
public sealed class ScopedApplicationRunner : IApplicationRunner
{
    private readonly IServiceScopeFactory _scopeFactory;

    public ScopedApplicationRunner(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public Task<IReadOnlyList<DocumentSummaryDto>> ListDocumentsAsync(CancellationToken cancellationToken) =>
        Task.Run(async () =>
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var useCase = scope.ServiceProvider.GetRequiredService<ListDocumentsUseCase>();
            return await useCase.ExecuteAsync(cancellationToken);
        }, cancellationToken);

    public Task<IngestDocumentResult> IngestDocumentAsync(
        IngestDocumentCommand command,
        CancellationToken cancellationToken) =>
        Task.Run(async () =>
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var useCase = scope.ServiceProvider.GetRequiredService<IngestDocumentUseCase>();
            return await useCase.ExecuteAsync(command, cancellationToken);
        }, cancellationToken);

    public Task DeleteDocumentAsync(
        DeleteDocumentCommand command,
        CancellationToken cancellationToken) =>
        Task.Run(async () =>
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var useCase = scope.ServiceProvider.GetRequiredService<DeleteDocumentUseCase>();
            await useCase.ExecuteAsync(command, cancellationToken);
        }, cancellationToken);

    public Task<AskQuestionResponseDto> AskQuestionAsync(
        AskQuestionCommand command,
        CancellationToken cancellationToken) =>
        Task.Run(async () =>
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var useCase = scope.ServiceProvider.GetRequiredService<AskQuestionUseCase>();
            return await useCase.ExecuteAsync(command, cancellationToken);
        }, cancellationToken);
}
