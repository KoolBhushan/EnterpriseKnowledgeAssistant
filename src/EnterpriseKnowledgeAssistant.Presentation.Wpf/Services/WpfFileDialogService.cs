using Microsoft.Win32;

namespace EnterpriseKnowledgeAssistant.Presentation.Wpf.Services;

public sealed class WpfFileDialogService : IFileDialogService
{
    public string? PickDocumentFile()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select Knowledge Document",
            Filter = "Supported Documents (*.pdf;*.docx;*.md;*.markdown;*.txt;*.json)|*.pdf;*.docx;*.md;*.markdown;*.txt;*.json|All Files (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
