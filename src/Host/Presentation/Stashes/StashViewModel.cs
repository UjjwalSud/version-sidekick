namespace VersionSidekick.Presentation.Stashes;

/// <summary>A stash with its actions.</summary>
public class StashViewModel(Stash stash, StashesViewModel owner)
{
    public Stash Stash { get; } = stash;

    public string Title => $"stash@{{{Stash.Index}}} — {Stash.Message}";

    public string Date => Stash.Date.LocalDateTime.ToString("g");

    public IAsyncRelayCommand ApplyCommand { get; } = new AsyncRelayCommand(() => owner.ApplyAsync(stash, drop: false));

    public IAsyncRelayCommand PopCommand { get; } = new AsyncRelayCommand(() => owner.ApplyAsync(stash, drop: true));

    public IAsyncRelayCommand DropCommand { get; } = new AsyncRelayCommand(() => owner.DropAsync(stash));
}
