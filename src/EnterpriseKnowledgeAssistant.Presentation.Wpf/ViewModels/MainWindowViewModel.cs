using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EnterpriseKnowledgeAssistant.Application.Abstractions.Security;
using EnterpriseKnowledgeAssistant.Application.Features.Chat.Commands;
using EnterpriseKnowledgeAssistant.Application.Features.Chat.Dtos;
using EnterpriseKnowledgeAssistant.Application.Features.Documents.Commands;
using EnterpriseKnowledgeAssistant.Application.Features.Documents.Dtos;
using EnterpriseKnowledgeAssistant.Domain.ValueObjects;
using EnterpriseKnowledgeAssistant.Presentation.Wpf.Services;
using Microsoft.Extensions.Logging;

namespace EnterpriseKnowledgeAssistant.Presentation.Wpf.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly IApplicationRunner _runner;
    private readonly IFileDialogService _fileDialogService;
    private readonly IUserContextProvider _userContextProvider;
    private readonly ILogger<MainWindowViewModel> _logger;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(UploadDocumentCommand))]
    [NotifyCanExecuteChangedFor(nameof(ReindexSelectedDocumentCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteSelectedDocumentCommand))]
    [NotifyCanExecuteChangedFor(nameof(AskQuestionCommand))]
    private bool isBusy;

    [ObservableProperty]
    private string statusMessage = "Ready";

    [ObservableProperty]
    private string? errorMessage;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ReindexSelectedDocumentCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteSelectedDocumentCommand))]
    private DocumentSummaryDto? selectedDocument;

    [ObservableProperty]
    private string newDocumentAllowedRolesText = "Employee";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AskQuestionCommand))]
    private string questionText = string.Empty;

    [ObservableProperty]
    private string selectedRoleProfile = "Employee";

    [ObservableProperty]
    private ChatTurnViewModel? selectedChatTurn;

    public ObservableCollection<DocumentSummaryDto> Documents { get; } = [];
    public ObservableCollection<ChatTurnViewModel> ChatHistory { get; } = [];
    public ObservableCollection<CitationDto> SelectedCitations { get; } = [];

    public IReadOnlyList<string> AvailableRoleProfiles { get; } =
    [
        "Employee",
        "HR",
        "Finance",
        "Engineering",
        "Admin"
    ];

    public MainWindowViewModel(
        IApplicationRunner runner,
        IFileDialogService fileDialogService,
        IUserContextProvider userContextProvider,
        ILogger<MainWindowViewModel> logger)
    {
        _runner = runner;
        _fileDialogService = fileDialogService;
        _userContextProvider = userContextProvider;
        _logger = logger;

        ApplySelectedRoleProfile(SelectedRoleProfile);
    }

    partial void OnSelectedRoleProfileChanged(string value)
    {
        ApplySelectedRoleProfile(value);
        StatusMessage = $"Active role switched to: {value}";
    }

    partial void OnSelectedChatTurnChanged(ChatTurnViewModel? value)
    {
        if (value is null)
            return;

        UpdateDisplayedCitations(value.Citations);
    }

    [RelayCommand]
    private async Task LoadDocumentsAsync(CancellationToken cancellationToken)
    {
        if (IsBusy)
            return;

        try
        {
            IsBusy = true;
            ErrorMessage = null;
            StatusMessage = "Loading knowledge library...";

            var docs = await _runner.ListDocumentsAsync(cancellationToken);
            Documents.Clear();
            foreach (var doc in docs)
                Documents.Add(doc);

            StatusMessage = $"Loaded {Documents.Count} document(s).";
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Document load cancelled.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load documents.");
            ErrorMessage = "Unable to load the document library. Please try again.";
            StatusMessage = "Error loading documents.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanRunGeneralOperation), IncludeCancelCommand = true)]
    private async Task UploadDocumentAsync(CancellationToken cancellationToken)
    {
        var filePath = _fileDialogService.PickDocumentFile();
        if (string.IsNullOrWhiteSpace(filePath))
            return;

        try
        {
            IsBusy = true;
            ErrorMessage = null;
            StatusMessage = $"Indexing '{System.IO.Path.GetFileName(filePath)}'...";

            var roles = ParseRoles(NewDocumentAllowedRolesText);
            var result = await _runner.IngestDocumentAsync(
                new IngestDocumentCommand(filePath, roles),
                cancellationToken);

            await ReloadDocumentsCoreAsync(cancellationToken);

            StatusMessage = result.WasSkippedUnchanged
                ? $"'{result.Title}' is already up to date."
                : $"Indexed '{result.Title}' ({result.ChunkCount} chunks).";
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Document indexing cancelled.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to ingest document.");
            ErrorMessage = "Unable to index the selected document. Verify the file format and try again.";
            StatusMessage = "Indexing failed.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanModifySelectedDocument))]
    private async Task ReindexSelectedDocumentAsync(CancellationToken cancellationToken)
    {
        if (SelectedDocument is null)
            return;

        try
        {
            IsBusy = true;
            ErrorMessage = null;
            StatusMessage = $"Re-indexing '{SelectedDocument.Title}'...";

            var result = await _runner.IngestDocumentAsync(
                new IngestDocumentCommand(
                    SelectedDocument.SourcePath,
                    SelectedDocument.AllowedRoles,
                    ForceReindex: true),
                cancellationToken);

            await ReloadDocumentsCoreAsync(cancellationToken);
            StatusMessage = $"Re-indexed '{result.Title}' ({result.ChunkCount} chunks).";
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Re-indexing cancelled.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to re-index document {DocumentId}.", SelectedDocument.Id);
            ErrorMessage = "Unable to re-index the selected document.";
            StatusMessage = "Re-indexing failed.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanModifySelectedDocument))]
    private async Task DeleteSelectedDocumentAsync(CancellationToken cancellationToken)
    {
        if (SelectedDocument is null)
            return;

        var docId = SelectedDocument.Id;
        var title = SelectedDocument.Title;

        try
        {
            IsBusy = true;
            ErrorMessage = null;
            StatusMessage = $"Deleting '{title}'...";

            await _runner.DeleteDocumentAsync(new DeleteDocumentCommand(docId), cancellationToken);
            await ReloadDocumentsCoreAsync(cancellationToken);
            StatusMessage = $"Deleted '{title}'.";
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Deletion cancelled.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete document {DocumentId}.", docId);
            ErrorMessage = "Unable to delete the selected document.";
            StatusMessage = "Deletion failed.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanAskQuestion), IncludeCancelCommand = true)]
    private async Task AskQuestionAsync(CancellationToken cancellationToken)
    {
        var question = QuestionText.Trim();
        if (string.IsNullOrWhiteSpace(question))
            return;

        try
        {
            IsBusy = true;
            ErrorMessage = null;
            StatusMessage = "Searching authorized documents and generating answer...";

            ChatHistory.Add(new ChatTurnViewModel("You", isUser: true, question));
            QuestionText = string.Empty;

            var response = await _runner.AskQuestionAsync(
                new AskQuestionCommand(question),
                cancellationToken);

            var meta = response.HasGroundedSources
                ? $"Model: {response.ModelId} | Sources: {response.Citations.Count}"
                : "No authorized sources matched";

            var assistantTurn = new ChatTurnViewModel(
                "Enterprise Assistant",
                isUser: false,
                response.Answer,
                response.Citations,
                meta);

            ChatHistory.Add(assistantTurn);
            SelectedChatTurn = assistantTurn;
            UpdateDisplayedCitations(response.Citations);

            StatusMessage = response.HasGroundedSources
                ? $"Answered with {response.Citations.Count} citation(s)."
                : "No relevant authorized sources found.";
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Question cancelled.";
        }
        catch (System.Net.Http.HttpRequestException ex)
        {
            _logger.LogError(ex, "AI endpoint request failed.");
            ErrorMessage = "Unable to reach the configured AI endpoint. Verify Ollama is running and the model is available.";
            StatusMessage = "AI endpoint unreachable.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to answer question.");
            ErrorMessage = "Unable to generate an answer right now. Please try again.";
            StatusMessage = "Query failed.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanRunGeneralOperation() => !IsBusy;

    private bool CanModifySelectedDocument() => !IsBusy && SelectedDocument is not null;

    private bool CanAskQuestion() => !IsBusy && !string.IsNullOrWhiteSpace(QuestionText);

    private async Task ReloadDocumentsCoreAsync(CancellationToken cancellationToken)
    {
        var docs = await _runner.ListDocumentsAsync(cancellationToken);
        Documents.Clear();
        foreach (var doc in docs)
            Documents.Add(doc);
    }

    private void UpdateDisplayedCitations(IReadOnlyList<CitationDto> citations)
    {
        SelectedCitations.Clear();
        foreach (var citation in citations)
            SelectedCitations.Add(citation);
    }

    private void ApplySelectedRoleProfile(string role)
    {
        var roles = string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase)
            ? new[] { "Admin", "HR", "Finance", "Engineering", "Employee" }
            : new[] { role };

        _userContextProvider.SetCurrentUser(new UserContext(
            $"desktop-{role.ToLowerInvariant()}",
            $"{role} User",
            roles));
    }

    private static string[] ParseRoles(string rolesText) =>
        string.IsNullOrWhiteSpace(rolesText)
            ? []
            : rolesText.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
