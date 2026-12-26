using System.Windows;
using VersionSidekick.Presentation.Shell;

namespace VersionSidekick.App.Views.Shell;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
