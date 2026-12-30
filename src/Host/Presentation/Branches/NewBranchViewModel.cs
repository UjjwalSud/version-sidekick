namespace VersionSidekick.Presentation.Branches;

/// <summary>The window that creates a branch, or opens an existing one in a separate folder.</summary>
public partial class NewBranchViewModel : ObservableObject
{
    private readonly RepositorySession _session;
    private readonly IWorktreeService _worktrees;
    private bool _isSuggesting;
    private bool _isFolderChosen;
    private int _checks;

    /// <summary>Creates a branch.</summary>
    /// <param name="start">The base that is chosen at first.</param>
    public NewBranchViewModel(RepositorySession session, IWorktreeService worktrees, IReadOnlyList<BaseBranchViewModel> bases, BaseBranchViewModel start)
    {
        (_session, _worktrees, Bases, Base) = (session, worktrees, bases, start);
        IsNew = true;
        Update();
    }

    /// <summary>Opens an existing branch in a separate folder.</summary>
    public NewBranchViewModel(RepositorySession session, IWorktreeService worktrees, string branch)
    {
        (_session, _worktrees, Bases) = (session, worktrees, []);
        (Name, IsSeparate) = (branch, true);
        Update();
    }

    public string Title => IsNew ? "Create branch" : "Open in separate folder";

    public string Action => IsNew ? "Create" : "Open";

    /// <summary>False if the branch exists already, so that only the folder is asked for.</summary>
    public bool IsNew { get; }

    public IReadOnlyList<BaseBranchViewModel> Bases { get; }

    [ObservableProperty] public partial string Name { get; set; } = "";

    [ObservableProperty] public partial BaseBranchViewModel? Base { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsCheckout), nameof(CanChooseCheckout))]
    public partial bool IsSeparate { get; set; }

    /// <summary>Whether to switch to the new branch. A separate folder always has its branch checked out.</summary>
    public bool IsCheckout
    {
        get => field || !CanChooseCheckout;
        set => SetProperty(ref field, value);
    } = true;

    /// <summary>Before the first commit, a branch exists only while it is checked out.</summary>
    public bool HasCommits => _session.Status?.HeadCommit is not null;

    public bool CanChooseCheckout => HasCommits && !IsSeparate;

    /// <summary>Follows the name until the user changes it.</summary>
    [ObservableProperty] public partial string Folder { get; set; } = "";

    /// <summary>What to change first, or empty.</summary>
    [ObservableProperty] public partial string Problem { get; private set; } = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AcceptCommand))]
    public partial bool CanAccept { get; private set; }

    /// <summary>Becomes true when the user accepts, which closes the window.</summary>
    [ObservableProperty] public partial bool? Result { get; private set; }

    partial void OnNameChanged(string value) => Update();

    partial void OnIsSeparateChanged(bool value) => Update();

    partial void OnFolderChanged(string value)
    {
        if (_isSuggesting) return;
        _isFolderChosen = true;
        Update();
    }

    [RelayCommand]
    private void Browse()
    {
        if (_session.Dialogs.PickFolder("Choose an empty folder") is { } folder) Folder = folder;
    }

    [RelayCommand(CanExecute = nameof(CanAccept))]
    private void Accept() => Result = true;

    /// <summary>A folder next to the original repository, also from inside a worktree.</summary>
    private string SuggestFolder() => Name.Trim().Length == 0 ? "" : $"{_session.Status?.Original ?? _session.Repository}-{BranchNameHelper.ToFolderName(Name)}";

    private async void Update()
    {
        if (!_isFolderChosen)
        {
            _isSuggesting = true;
            Folder = SuggestFolder();
            _isSuggesting = false;
        }
        var check = ++_checks;
        CanAccept = false;
        var problem = Name.Trim().Length == 0 ? "Enter a name for the branch."
            : !IsSeparate ? ""
            : Folder.Trim().Length == 0 ? "Choose a folder."
            : Describe(await _worktrees.CheckFolderAsync(Folder.Trim()));
        // The user may have typed on meanwhile.
        if (check != _checks) return;
        Problem = problem;
        CanAccept = problem.Length == 0;
    }

    private static string Describe(FolderCheck check) => check.Problem switch
    {
        FolderProblem.None => "",
        FolderProblem.NotEmpty => "This folder is not empty. Choose another one.",
        FolderProblem.InsideRepository => $"This folder is inside the repository {Path.GetFileName(check.Repository)}. Choose a folder outside it.",
        _ => "This folder cannot be used. Enter a full path, such as D:\\Work\\my-branch.",
    };
}
