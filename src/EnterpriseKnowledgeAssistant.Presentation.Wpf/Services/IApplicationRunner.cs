using EnterpriseKnowledgeAssistant.Application.Features.Chat.Commands;
using EnterpriseKnowledgeAssistant.Application.Features.Chat.Dtos;
using EnterpriseKnowledgeAssistant.Application.Features.Documents.Commands;
using EnterpriseKnowledgeAssistant.Application.Features.Documents.Dtos;

namespace EnterpriseKnowledgeAssistant.Presentation.Wpf.Services;

/// <summary>
/// Executes Application use cases within an explicit DI scope for WPF operations.
/// </summary>
public interface IApplicationRunner
{
    Task<IReadOnlyList<DocumentSummaryDto>> ListDocumentsAsync(CancellationToken cancellationToken);
    Task<IngestDocumentResult> IngestDocumentAsync(IngestDocumentCommand command, CancellationToken cancellationToken);
    Task DeleteDocumentAsync(DeleteDocumentCommand command, CancellationToken cancellationToken);
    Task<AskQuestionResponseDto> AskQuestionAsync(AskQuestionCommand command, CancellationToken cancellationToken);
}
