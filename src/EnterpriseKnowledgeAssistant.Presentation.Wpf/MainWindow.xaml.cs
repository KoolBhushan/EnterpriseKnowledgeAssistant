using EnterpriseKnowledgeAssistant.Presentation.Wpf.ViewModels;
using Wpf.Ui.Controls;

namespace EnterpriseKnowledgeAssistant.Desktop;

public partial class MainWindow : FluentWindow
{
    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
