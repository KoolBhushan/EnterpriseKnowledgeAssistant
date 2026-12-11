using EnterpriseKnowledgeAssistant.Domain.ValueObjects;

namespace EnterpriseKnowledgeAssistant.Application.Features.Documents.Commands;

public sealed record IngestDocumentCommand(
    string FilePath,
    IReadOnlyCollection<string>? AllowedRoles = null,
    bool ForceReindex = false,
    ChunkingOptions? ChunkingOptions = null);

public sealed record IngestDocumentResult(
    Guid DocumentId,
    string Title,
    int ChunkCount,
    bool WasSkippedUnchanged);
