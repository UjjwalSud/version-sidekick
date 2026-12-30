namespace VersionSidekick.Presentation.Repositories;

/// <summary>An entry of the "Move to folder" menu.</summary>
public class GroupChoiceViewModel(string title, Action choose, bool isCurrent = false)
{
    public string Title { get; } = title;

    public IRelayCommand ChooseCommand { get; } = new RelayCommand(choose, () => !isCurrent);
}
