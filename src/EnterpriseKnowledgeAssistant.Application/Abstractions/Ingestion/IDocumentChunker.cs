using EnterpriseKnowledgeAssistant.Application.Abstractions.Ingestion;
using EnterpriseKnowledgeAssistant.Domain.Entities;
using EnterpriseKnowledgeAssistant.Domain.ValueObjects;

namespace EnterpriseKnowledgeAssistant.Application.Abstractions.Ingestion;

/// <summary>
/// Splits extracted document segments into bounded, metadata-preserving chunks.
/// </summary>
public interface IDocumentChunker
{
    IReadOnlyList<DocumentChunk> Chunk(
        Guid documentId,
        IReadOnlyList<ExtractedSegment> segments,
        ChunkingOptions options);
}
