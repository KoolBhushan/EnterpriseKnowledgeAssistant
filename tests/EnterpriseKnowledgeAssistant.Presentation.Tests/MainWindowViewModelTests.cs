using EnterpriseKnowledgeAssistant.Application.Abstractions.Security;
using EnterpriseKnowledgeAssistant.Application.Features.Chat.Commands;
using EnterpriseKnowledgeAssistant.Application.Features.Chat.Dtos;
using EnterpriseKnowledgeAssistant.Application.Features.Documents.Commands;
using EnterpriseKnowledgeAssistant.Application.Features.Documents.Dtos;
using EnterpriseKnowledgeAssistant.Domain.Enums;
using DomainDocumentFormat = EnterpriseKnowledgeAssistant.Domain.Enums.DocumentFormat;
using EnterpriseKnowledgeAssistant.Domain.ValueObjects;
using EnterpriseKnowledgeAssistant.Presentation.Wpf.Services;
using EnterpriseKnowledgeAssistant.Presentation.Wpf.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace EnterpriseKnowledgeAssistant.Presentation.Tests;

public sealed class MainWindowViewModelTests
{
    private sealed class FakeApplicationRunner : IApplicationRunner
    {
        public List<DocumentSummaryDto> Docs { get; } = [];
        public Func<AskQuestionCommand, AskQuestionResponseDto>? OnAsk { get; set; }
        public bool ShouldThrowOnAsk { get; set; }

        public Task<IReadOnlyList<DocumentSummaryDto>> ListDocumentsAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<DocumentSummaryDto>>(Docs.ToArray());

        public Task<IngestDocumentResult> IngestDocumentAsync(IngestDocumentCommand command, CancellationToken cancellationToken)
        {
            var id = Guid.NewGuid();
            Docs.Add(new DocumentSummaryDto(
                id,
                Path.GetFileNameWithoutExtension(command.FilePath),
                Path.GetFileName(command.FilePath),
                command.FilePath,
                DomainDocumentFormat.Markdown,
                DocumentStatus.Indexed,
                null,
                3,
                command.AllowedRoles?.ToArray() ?? [],
                DateTimeOffset.UtcNow,
                DateTimeOffset.UtcNow));

            return Task.FromResult(new IngestDocumentResult(id, Path.GetFileNameWithoutExtension(command.FilePath), 3, false));
        }

        public Task DeleteDocumentAsync(DeleteDocumentCommand command, CancellationToken cancellationToken)
        {
            Docs.RemoveAll(d => d.Id == command.DocumentId);
            return Task.CompletedTask;
        }

        public Task<AskQuestionResponseDto> AskQuestionAsync(AskQuestionCommand command, CancellationToken cancellationToken)
        {
            if (ShouldThrowOnAsk)
                throw new InvalidOperationException("Sensitive internal details");

            return Task.FromResult(OnAsk!(command));
        }
    }

    private sealed class FakeFileDialogService(string? pickedFile) : IFileDialogService
    {
        public string? PickDocumentFile() => pickedFile;
    }

    private sealed class FakeUserContextProvider : IUserContextProvider
    {
        private UserContext _user = new("u1", "Default", ["Employee"]);
        public UserContext GetCurrentUser() => _user;
        public void SetCurrentUser(UserContext userContext) => _user = userContext;
    }

    [Fact]
    public async Task AskQuestionCommand_PopulatesChatHistoryAndCitations()
    {
        var runner = new FakeApplicationRunner
        {
            OnAsk = _ => new AskQuestionResponseDto(
                "Use MFA for VPN access [VPN Guide | Setup, p.2].",
                HasGroundedSources: true,
                [new CitationDto(Guid.NewGuid(), "VPN Guide", "Setup", 2, "Enable MFA before connecting.", 0.91)],
                "deterministic-extractive-v1",
                50,
                15)
        };

        var vm = new MainWindowViewModel(
            runner,
            new FakeFileDialogService(null),
            new FakeUserContextProvider(),
            NullLogger<MainWindowViewModel>.Instance);

        vm.QuestionText = "How do I connect to VPN?";
        await vm.AskQuestionCommand.ExecuteAsync(null);

        Assert.Equal(string.Empty, vm.QuestionText);
        Assert.Equal(2, vm.ChatHistory.Count);
        Assert.True(vm.ChatHistory[0].IsUser);
        Assert.False(vm.ChatHistory[1].IsUser);
        var citation = Assert.Single(vm.SelectedCitations);
        Assert.Equal("VPN Guide", citation.DocumentTitle);
        Assert.Null(vm.ErrorMessage);
    }

    [Fact]
    public async Task AskQuestionCommand_OnFailure_ShowsFriendlyErrorWithoutExposingExceptionDetails()
    {
        var runner = new FakeApplicationRunner { ShouldThrowOnAsk = true };
        var vm = new MainWindowViewModel(
            runner,
            new FakeFileDialogService(null),
            new FakeUserContextProvider(),
            NullLogger<MainWindowViewModel>.Instance);

        vm.QuestionText = "Test failure";
        await vm.AskQuestionCommand.ExecuteAsync(null);

        Assert.NotNull(vm.ErrorMessage);
        Assert.DoesNotContain("Sensitive internal details", vm.ErrorMessage);
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public async Task UploadAndDeleteCommands_UpdateDocumentsCollection_AndRoleSwitchUpdatesUserContext()
    {
        var runner = new FakeApplicationRunner();
        var userProvider = new FakeUserContextProvider();
        var vm = new MainWindowViewModel(
            runner,
            new FakeFileDialogService("C:\\docs\\policy.md"),
            userProvider,
            NullLogger<MainWindowViewModel>.Instance);

        vm.SelectedRoleProfile = "HR";
        Assert.Contains("HR", userProvider.GetCurrentUser().Roles);

        await vm.UploadDocumentCommand.ExecuteAsync(null);
        Assert.Single(vm.Documents);

        vm.SelectedDocument = vm.Documents[0];
        await vm.DeleteSelectedDocumentCommand.ExecuteAsync(null);
        Assert.Empty(vm.Documents);
    }
}
