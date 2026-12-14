using System.Windows.Input;

namespace PicPicker.App.ViewModels;

/// <summary>The page shown when no project is open: create one, open one, or continue a recent one.</summary>
internal sealed class StartViewModel(MainWindowViewModel window) : ViewModelBase
{
    /// <summary>The version of the application, as a text to show.</summary>
    public string VersionText => window.VersionText;

    /// <summary>Projects opened before, most recent first.</summary>
    public IReadOnlyList<RecentProjectItem> RecentProjects => window.RecentProjects;

    /// <summary>True if there are projects to continue.</summary>
    public bool HasRecentProjects => RecentProjects.Count > 0;

    /// <summary>Starts creating a new project.</summary>
    public ICommand NewProjectCommand => window.NewProjectCommand;

    /// <summary>Lets the user pick a project file to open.</summary>
    public ICommand OpenProjectCommand => window.OpenProjectCommand;

    /// <summary>Opens a project from the list.</summary>
    public ICommand OpenRecentProjectCommand => window.OpenRecentProjectCommand;

    /// <summary>Removes a project from the list without touching its files.</summary>
    public ICommand ForgetRecentProjectCommand => window.ForgetRecentProjectCommand;
}
