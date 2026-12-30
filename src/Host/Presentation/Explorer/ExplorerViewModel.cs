namespace VersionSidekick.Presentation.Explorer;

/// <summary>The Repository Explorer panel: folders and repositories in the user's order, and the pages and branches of the open repository.</summary>
public partial class ExplorerViewModel : ScreenViewModel
{
    private readonly StashesViewModel _stashes;
    private readonly RepositoriesViewModel _repositories;
    private readonly HashSet<string> _collapsed = [];

    /// <summary>The repository whose branches and stashes have loaded.</summary>
    private string? _loaded;
    private string[] _content = [];
    private DocumentKind _document = DocumentKind.Incoming;

    public ExplorerViewModel(RepositorySession session, BranchesViewModel branches, StashesViewModel stashes, RepositoriesViewModel repositories) : base(session)
    {
        (Branches, _stashes, _repositories) = (branches, stashes, repositories);
        repositories.List.Changed += _ =>
        {
            // While another repository is being opened, the branches are still those of the last one.
            if (_loaded == Session.Repository) Refresh();
        };
        repositories.StatusChanged += () =>
        {
            foreach (var node in Nodes.Where(n => n.Folder is not null)) node.Track = node.Folder!.Track;
            foreach (var node in Nodes.SelectMany(n => n.Children.Prepend(n)).Where(n => n.Repository is not null)) node.Icon = node.Repository!.Icon;
        };
        Refresh();
    }

    public BranchesViewModel Branches { get; }

    public IRelayCommand NewFolderCommand => _repositories.NewFolderCommand;

    protected override IEnumerable<IRelayCommand> Commands => Nodes.SelectMany(n => n.Folder?.SessionCommands ?? []);

    [ObservableProperty] public partial string Search { get; set; } = "";
    [ObservableProperty] public partial IReadOnlyList<TreeNodeViewModel> Nodes { get; private set; } = [];
    [ObservableProperty] public partial string Remote { get; private set; } = "";

    /// <summary>Call after the branches, stashes and repositories have loaded.</summary>
    public override Task LoadAsync(RepositoryStatus status)
    {
        Remote = status.Upstream is null ? "Not published" : $"Tracks {status.Upstream}";
        _loaded = Repository;
        Refresh();
        return Task.CompletedTask;
    }

    /// <summary>Highlights the row of the document being shown.</summary>
    public void SetDocument(DocumentKind document)
    {
        _document = document == DocumentKind.Outgoing ? DocumentKind.Incoming : document;
        foreach (var node in All(Nodes).Where(n => n.Document is not null)) node.IsActive = node.Document == _document;
    }

    [RelayCommand]
    private void ActivateSelected()
    {
        var node = All(Nodes).FirstOrDefault(n => n.IsSelected);
        (node?.ActivateCommand ?? node?.OpenCommand)?.Execute(null);
    }

    private bool CanMove => !IsSearching;

    private bool IsSearching => Search.Trim().Length > 0;

    /// <summary>Runs when a repository or folder is dropped in another place.</summary>
    [RelayCommand(CanExecute = nameof(CanMove))]
    private void Move(NodeMove move)
    {
        if (move.Node.Folder is { } folder) _repositories.List.MoveFolder(folder.Name, move.Before?.Folder?.Name);
        else if (move.Node.Repository is { } repository) _repositories.List.Move(repository.FullPath, move.Folder?.Folder?.Name, move.Before?.Repository?.FullPath);
    }

    partial void OnSearchChanged(string value) => Build();

    /// <summary>A refresh that finds nothing new must not disturb the tree.</summary>
    private void Refresh()
    {
        string[] content =
        [
            _loaded ?? "", .. Branches.Find("", false).Concat(Branches.Find("", true)).Select(b => $"{b.Name} {b.IsCurrent} {b.Track} {b.CanOpenSeparately} {b.Icon} {b.OtherFolder}"),
            $"{_stashes.Stashes.Count}", .. _repositories.List.GetFolders(), .. _repositories.GetInOrder().Select(r => $"{r.Entry.Group}|{r.FullPath}"),
        ];
        if (content.SequenceEqual(_content)) return;
        _content = content;
        Build();
    }

    private void Build()
    {
        var selected = All(Nodes).FirstOrDefault(n => n.IsSelected);
        var repositories = _repositories.GetInOrder();
        if (IsSearching)
        {
            Nodes = [.. repositories.Where(r => r.IsOpen).Select(RepositoryNode)];
            return;
        }
        Nodes =
        [
            .. _repositories.List.GetFolders().Select(f => FolderNode(f, [.. repositories.Where(r => f.Equals(r.Entry.Group, StringComparison.OrdinalIgnoreCase))])),
            .. repositories.Where(r => r.Entry.Group is null).Select(RepositoryNode),
        ];

        TreeNodeViewModel FolderNode(string name, IReadOnlyList<RepositoryViewModel> inside)
        {
            var folder = new FolderViewModel(name, inside, Session, _repositories);
            return Folder(name, false, [.. inside.Select(RepositoryNode)], key: $"folder {name}", folder, isSelected: selected?.Folder?.Name == name);
        }

        TreeNodeViewModel RepositoryNode(RepositoryViewModel repository) => new(repository.Name, repository.Icon)
        {
            Repository = repository,
            IsBold = repository.IsOpen,
            IsSelected = repository == selected?.Repository,
            Children = repository.IsOpen ? OpenRepository() : [],
            ActivateCommand = repository.IsOpen ? null : repository.OpenCommand,
        };
    }

    private List<TreeNodeViewModel> OpenRepository()
    {
        var searching = IsSearching;
        List<TreeNodeViewModel> children = [];
        if (!searching)
        {
            children.Add(Page("Incoming / outgoing", "compare", DocumentKind.Incoming));
            children.Add(Page("History", "history", DocumentKind.History));
        }

        var local = Branches.Find(Search, remote: false);
        var remote = Branches.Find(Search, remote: true);
        children.Add(Folder("Branches", searching,
        [
            Folder($"Local ({local.Count})", searching, [.. local.Select(BranchNode)], key: "Local"),
            Folder($"Remote ({remote.Count})", searching, [.. remote.Select(BranchNode)], key: "Remote"),
        ]));
        if (!searching) children.Add(Page($"Stashes ({_stashes.Stashes.Count})", "stash", DocumentKind.Stashes));
        return children;
    }

    private TreeNodeViewModel Page(string title, string icon, DocumentKind document) => new(title, icon)
    {
        Document = document,
        IsActive = document == _document,
        OpenCommand = new RelayCommand(() => Session.Show(document)),
    };

    private static TreeNodeViewModel BranchNode(BranchViewModel branch) => new(branch.Name, branch.Icon)
    {
        Branch = branch,
        Track = branch.Track,
        IsActive = branch.IsCurrent,
        IsBold = branch.IsCurrent,
        IsMuted = branch.IsRemote,
        ActivateCommand = branch.SwitchCommand,
    };

    private TreeNodeViewModel Folder(string title, bool forceOpen, IReadOnlyList<TreeNodeViewModel> children, string? key = null,
        FolderViewModel? folder = null, bool isSelected = false)
    {
        key ??= title;
        return new TreeNodeViewModel(title, "folder")
        {
            Children = children,
            Folder = folder,
            Track = folder?.Track ?? "",
            IsSelected = isSelected,
            IsExpanded = forceOpen || !_collapsed.Contains(key),
            ExpandedChanged = expanded =>
            {
                if (expanded) _collapsed.Remove(key);
                else _collapsed.Add(key);
            },
        };
    }

    private static IEnumerable<TreeNodeViewModel> All(IEnumerable<TreeNodeViewModel> nodes) =>
        nodes.SelectMany(n => All(n.Children).Prepend(n));
}
