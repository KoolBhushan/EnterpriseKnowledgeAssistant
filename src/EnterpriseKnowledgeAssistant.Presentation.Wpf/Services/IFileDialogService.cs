namespace EnterpriseKnowledgeAssistant.Presentation.Wpf.Services;

/// <summary>
/// Abstraction for selecting knowledge documents from disk.
/// </summary>
public interface IFileDialogService
{
    string? PickDocumentFile();
}
