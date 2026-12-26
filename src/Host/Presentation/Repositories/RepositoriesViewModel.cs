namespace VersionSidekick.Presentation.Repositories;

/// <summary>The Repositories document: open, clone and create, with the recent list.</summary>
public partial class RepositoriesViewModel : DocumentViewModel
{
    private readonly IRepositoryService _repositories;
    private readonly IRecentRepositories _recent;
    private string? _repository;

    public RepositoriesViewModel(RepositorySession session, IRepositoryService repositories, IRecentRepositories recent)
        : base(session, "Repositories", "repo", canClose: true)
    {
        _repositories = repositories;
        _recent = recent;
        Recent = [];
        RefreshRecent();
    }

    [ObservableProperty] public partial IReadOnlyList<RepositoryViewModel> Recent { get; private set; }

    protected override IEnumerable<IRelayCommand> Commands => [BrowseCommand, CloneCommand, CreateCommand];

    private bool IsIdle => !Session.IsBusy;

    public override Task LoadAsync(RepositoryStatus status)
    {
        RefreshRecent();
        return Task.CompletedTask;
    }

    public async Task OpenAsync(string path) =>
        await Session.RunAsync($"Open {path}", "Repository opened", async _ => await OpenCoreAsync(path));

    public void Remove(string path)
    {
        _recent.Remove(path);
        RefreshRecent();
    }

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task BrowseAsync()
    {
        if (Session.Dialogs.PickFolder("Open repository") is { } folder) await OpenAsync(folder);
    }

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task CloneAsync()
    {
        if (Session.Dialogs.Prompt("Clone repository", "Repository URL:", "Next") is not { Length: > 0 } url) return;
        if (Session.Dialogs.PickFolder("Clone into this folder") is not { } parent) return;
        var name = Path.GetFileNameWithoutExtension(url.TrimEnd('/').Split('/', '\\', ':')[^1]);
        var target = Path.Combine(parent, name);
        await Session.RunAsync($"git clone into {target}", "Repository cloned", async ct =>
        {
            await _repositories.CloneAsync(url, target, Session.CreateProgress(), ct);
            await OpenCoreAsync(target);
        }, canCancel: true);
    }

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task CreateAsync()
    {
        if (Session.Dialogs.PickFolder("Create a repository in this folder") is not { } folder) return;
        await Session.RunAsync("git init", "Repository created", async ct =>
        {
            await _repositories.InitAsync(folder, ct);
            await OpenCoreAsync(folder);
        });
    }

    private async Task OpenCoreAsync(string path)
    {
        Session.Repository = await _repositories.OpenAsync(path);
        _recent.Add(Session.Repository);
    }

    private void RefreshRecent()
    {
        var paths = _recent.GetAll();
        if (_repository == Session.Repository && paths.SequenceEqual(Recent.Select(r => r.FullPath))) return;
        _repository = Session.Repository;
        Recent = [.. paths.Select(p => new RepositoryViewModel(p, Session, this))];
    }
}
