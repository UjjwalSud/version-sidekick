namespace VersionSidekick.Presentation.Explorer;

/// <summary>The Repository Explorer panel.</summary>
public partial class ExplorerViewModel(RepositorySession session, BranchesViewModel branches, StashesViewModel stashes, RepositoriesViewModel repositories)
    : ScreenViewModel(session)
{
    private readonly HashSet<string> _collapsed = [];
    private string[] _content = [];
    private DocumentKind _document = DocumentKind.Incoming;

    public BranchesViewModel Branches { get; } = branches;

    [ObservableProperty] public partial string Search { get; set; } = "";
    [ObservableProperty] public partial IReadOnlyList<TreeNodeViewModel> Nodes { get; private set; } = [];
    [ObservableProperty] public partial string Remote { get; private set; } = "";

    /// <summary>Call after the branches, stashes and repositories have loaded.</summary>
    public override Task LoadAsync(RepositoryStatus status)
    {
        Remote = status.Upstream is null ? "Not published" : $"Tracks {status.Upstream}";
        // A refresh that finds nothing new must not disturb the tree.
        string[] content = [Repository, .. Branches.Find("", false).Concat(Branches.Find("", true)).Select(b => $"{b.Name} {b.IsCurrent} {b.Track}"), $"{stashes.Stashes.Count}", .. repositories.Recent.Select(r => r.FullPath)];
        if (content.SequenceEqual(_content)) return Task.CompletedTask;
        _content = content;
        Build();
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

    partial void OnSearchChanged(string value) => Build();

    private void Build()
    {
        if (Session.Repository is not { } repository) return;
        var searching = Search.Trim().Length > 0;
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
        if (!searching) children.Add(Page($"Stashes ({stashes.Stashes.Count})", "stash", DocumentKind.Stashes));

        List<TreeNodeViewModel> nodes =
        [
            new(Session.RepositoryName, "repo")
            {
                IsBold = true, Children = children, Location = new PathViewModel(repository, Session),
            },
        ];
        if (!searching)
        {
            nodes.Add(Folder("Other repositories", false, [.. repositories.Recent.Where(r => !r.IsOpen)
                .Select(r => new TreeNodeViewModel(r.Name, "repo") { ActivateCommand = r.OpenCommand, Location = r.Location })]));
        }
        Nodes = nodes;
    }

    private TreeNodeViewModel Page(string title, string icon, DocumentKind document) => new(title, icon)
    {
        Document = document,
        IsActive = document == _document,
        OpenCommand = new RelayCommand(() => Session.Show(document)),
    };

    private static TreeNodeViewModel BranchNode(BranchViewModel branch) => new(branch.Name, "branch")
    {
        Branch = branch,
        IsActive = branch.IsCurrent,
        IsBold = branch.IsCurrent,
        IsMuted = branch.IsRemote,
        ActivateCommand = branch.SwitchCommand,
    };

    private TreeNodeViewModel Folder(string title, bool forceOpen, IReadOnlyList<TreeNodeViewModel> children, string? key = null)
    {
        key ??= title;
        return new TreeNodeViewModel(title, "folder")
        {
            Children = children,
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
