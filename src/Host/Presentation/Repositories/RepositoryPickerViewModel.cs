namespace VersionSidekick.Presentation.Repositories;

/// <summary>The quick switch in the toolbar: pinned, then recent, then other repositories.</summary>
public partial class RepositoryPickerViewModel(RepositoriesViewModel repositories) : ObservableObject
{
    [ObservableProperty] public partial string Search { get; set; } = "";

    [ObservableProperty] public partial IReadOnlyList<PickerItemViewModel> Items { get; private set; } = [];

    [ObservableProperty] public partial PickerItemViewModel? Selected { get; set; }

    /// <summary>Call when the quick switch opens.</summary>
    public void Reset()
    {
        Search = "";
        repositories.List.Reload();
        repositories.Build();
        Build();
    }

    partial void OnSearchChanged(string value) => Build();

    private void Build()
    {
        var all = repositories.GetAll();
        Items =
        [
            .. all.Where(r => r.IsPinned).Select(r => new PickerItemViewModel(r, "Pinned"))
                .Concat(repositories.Recent.Select(r => new PickerItemViewModel(r, "Recent")))
                .Concat(all.Select(r => new PickerItemViewModel(r, "")))
                .DistinctBy(i => i.Repository)
                .Where(i => i.Repository.Matches(Search)),
        ];
        // The open repository is rarely the one to switch to.
        Selected = Items.FirstOrDefault(i => !i.Repository.IsOpen) ?? Items.FirstOrDefault();
    }

    [RelayCommand]
    private void Next() => Move(1);

    [RelayCommand]
    private void Previous() => Move(-1);

    [RelayCommand]
    private void Open() => Selected?.Repository.OpenCommand.Execute(null);

    private void Move(int step)
    {
        if (Items.Count == 0) return;
        var index = Items.TakeWhile(i => i != Selected).Count();
        Selected = Items[Math.Clamp(index + step, 0, Items.Count - 1)];
    }
}
