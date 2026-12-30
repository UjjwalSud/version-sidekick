namespace VersionSidekick.Presentation.Branches;

/// <summary>A branch with its actions.</summary>
/// <param name="otherFolder">Another folder that has the branch checked out, or null. For a remote branch, that of the local one.</param>
/// <param name="worktree">The worktree that has the branch checked out, or null.</param>
/// <param name="canOpenSeparately">Whether no folder has the branch checked out.</param>
public class BranchViewModel(Branch branch, string? otherFolder, PathViewModel? worktree, bool canOpenSeparately, BranchesViewModel owner)
{
    public Branch Branch { get; } = branch;

    public string Name => Branch.Name;

    public bool IsRemote => Branch.IsRemote;

    public bool IsCurrent => Branch.IsCurrent;

    public bool IsOther => !Branch.IsCurrent;

    public bool CanOpenSeparately { get; } = canOpenSeparately;

    public string? OtherFolder { get; } = otherFolder;

    public PathViewModel? Worktree { get; } = worktree;

    public bool IsWorktree => Worktree is not null;

    public string Icon => IsWorktree ? "worktree" : "branch";

    public string? FolderText => OtherFolder is null ? null : $"Open in {OtherFolder}";

    /// <summary>Commits behind and ahead, such as "↓2 ↑1".</summary>
    public string Track => string.Join(' ', new[] { Branch.Behind > 0 ? $"↓{Branch.Behind}" : "", Branch.Ahead > 0 ? $"↑{Branch.Ahead}" : "" }.Where(t => t.Length > 0));

    public IAsyncRelayCommand SwitchCommand { get; } = new AsyncRelayCommand(() => owner.SwitchAsync(branch, otherFolder));

    /// <summary>Creates a branch that starts from this one.</summary>
    public IAsyncRelayCommand CreateCommand { get; } = new AsyncRelayCommand(() => owner.CreateFromAsync(branch));

    public IAsyncRelayCommand OpenSeparatelyCommand { get; } = new AsyncRelayCommand(() => owner.OpenSeparatelyAsync(branch), () => canOpenSeparately);

    public IAsyncRelayCommand MergeCommand { get; } = new AsyncRelayCommand(() => owner.MergeAsync(branch));

    public IAsyncRelayCommand DeleteCommand { get; } = new AsyncRelayCommand(() => owner.DeleteAsync(branch, otherFolder, worktree is not null));
}
