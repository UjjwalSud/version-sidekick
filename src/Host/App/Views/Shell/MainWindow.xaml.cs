using System.Windows;
using MyGit.Presentation.Shell;

namespace MyGit.App.Views.Shell;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
