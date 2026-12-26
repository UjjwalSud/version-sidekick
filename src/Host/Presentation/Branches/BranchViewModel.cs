namespace VersionSidekick.Presentation.Branches;

/// <summary>A branch with its actions.</summary>
public class BranchViewModel(Branch branch, BranchesViewModel owner)
{
    public Branch Branch { get; } = branch;

    public string Name => Branch.Name;

    public bool IsRemote => Branch.IsRemote;

    public bool IsCurrent => Branch.IsCurrent;

    public bool IsOther => !Branch.IsCurrent;

    /// <summary>Commits behind and ahead, such as "↓2 ↑1".</summary>
    public string Track => string.Join(' ', new[] { Branch.Behind > 0 ? $"↓{Branch.Behind}" : "", Branch.Ahead > 0 ? $"↑{Branch.Ahead}" : "" }.Where(t => t.Length > 0));

    public IAsyncRelayCommand SwitchCommand { get; } = new AsyncRelayCommand(() => owner.SwitchAsync(branch));

    public IAsyncRelayCommand MergeCommand { get; } = new AsyncRelayCommand(() => owner.MergeAsync(branch));

    public IAsyncRelayCommand DeleteCommand { get; } = new AsyncRelayCommand(() => owner.DeleteAsync(branch));
}
