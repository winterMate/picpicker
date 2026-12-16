using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PicPicker.App.Input;
using PicPicker.App.Localization;
using PicPicker.App.Services;
using PicPicker.Core.Persistence;
using PicPicker.Core.Projects;

namespace PicPicker.App.ViewModels;

/// <summary>
/// The window: decides which page is shown, opens, creates and switches projects,
/// and shows dialogs and progress on behalf of the pages.
/// </summary>
internal sealed partial class MainWindowViewModel : ViewModelBase
{
    private const string ApplicationName = "PicPicker";
    private const string ProjectFileExtension = ".json";

    private const string ChoiceCancel = ShellOverlays.ChoiceCancel;
    private const string ChoiceSave = "save";
    private const string ChoiceLeave = "leave";
    private const string ChoiceWait = "wait";
    private const string ChoiceStop = "stop";

    private readonly AppServices _services;
    private readonly ProjectService _projects;
    private readonly Localizer _texts;
    private readonly ErrorTexts _errorTexts;
    private readonly ShellOverlays _shell;
    private readonly HintMemory _hints;

    private AppSettings _settings;
    private ReviewViewModel? _review;

    /// <summary>
    /// The folder the application was started with, as long as no project came of it: a new
    /// project begins with it as its source folder. Null if there is none.
    /// </summary>
    private string? _startFolder;

    /// <summary>Creates the window's view model. Call <see cref="StartAsync"/> to show the first page.</summary>
    public MainWindowViewModel(Localizer texts, AppServices services)
    {
        _services = services;
        _projects = services.Projects;
        _texts = texts;
        _errorTexts = new ErrorTexts(texts);
        _settings = services.Settings.Load();
        _hints = new HintMemory(_settings.SeenHints, _settings.AreHintsOff);
        _hints.Changed += (_, _) => UpdateSettings(_settings with { SeenHints = _hints.SeenNames, AreHintsOff = _hints.IsOff });
        _shell = new ShellOverlays(texts, services.ErrorLog);
        _shell.PropertyChanged += (_, change) =>
        {
            OnPropertyChanged(change.PropertyName);
            OnPropertyChanged(nameof(IsMenuAvailable));
        };

        CurrentPage = new StartViewModel(this);
    }

    /// <summary>Raised when the window should close because the user quit.</summary>
    public event EventHandler? CloseRequested;

    /// <summary>The page shown.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsReviewing))]
    public partial ViewModelBase CurrentPage { get; private set; }

    /// <summary>The dialog waiting for an answer; null if there is none.</summary>
    public DialogViewModel? Dialog => _shell.Dialog;

    /// <summary>The progress display while something takes time; null otherwise.</summary>
    public BusyViewModel? Busy => _shell.Busy;

    /// <summary>True while the overview of shortcuts is shown.</summary>
    [ObservableProperty]
    public partial bool IsShortcutHelpVisible { get; set; }

    /// <summary>The introduction while it is shown; null otherwise.</summary>
    [ObservableProperty]
    public partial IntroductionViewModel? Introduction { get; private set; }

    /// <summary>True while the window fills the screen.</summary>
    [ObservableProperty]
    public partial bool IsFullScreen { get; set; }

    /// <summary>The open project's review page; null if no project is open.</summary>
    public ReviewViewModel? Review => _review;

    /// <summary>True if a project is open.</summary>
    public bool HasProject => _review is not null;

    /// <summary>True if the review page of the open project is the page shown.</summary>
    public bool IsReviewing => _review is not null && ReferenceEquals(CurrentPage, _review);

    /// <summary>
    /// True if the menu may be used: no dialog waits for an answer and nothing is in progress.
    /// Inside the window both cover the menu; a menu outside the window has to ask.
    /// </summary>
    public bool IsMenuAvailable => Dialog is null && Busy is null;

    /// <summary>Title of the window: the project name, if a project is open.</summary>
    public string WindowTitle => _review is null ? ApplicationName : $"{_review.ProjectName} – {ApplicationName}";

    /// <summary>The version of the application, as a text to show, for example "Version 1.0.0".</summary>
    public string VersionText => _texts.Format("App_Version", ("version", AppVersion.Current));

    /// <summary>Projects opened before, most recent first.</summary>
    public IReadOnlyList<RecentProjectItem> RecentProjects => _settings.RecentProjects
        .Select(recent => RecentProjectList.ToItem(recent, _texts, _services.FileSystem))
        .ToList();

    /// <summary>The languages to choose from.</summary>
    public IReadOnlyList<LanguageItem> Languages => _texts.AvailableLanguages
        .Select(language => new LanguageItem(language, Capitalize(language.NativeName), language.Name == _texts.Language.Name))
        .ToList();

    /// <summary>All keyboard shortcuts with their descriptions.</summary>
    public IReadOnlyList<ShortcutHelpItem> ShortcutHelpItems => ShortcutHelp.Build(_texts);

    /// <summary>The settings as they should be stored, for the window to add its size to.</summary>
    public AppSettings Settings
    {
        get => _settings;
        set => _settings = value;
    }

    /// <summary>
    /// Shows the first page. Without an argument that is the start page, or straight the page for
    /// a new project if no project is known yet; on the very first start the introduction lies on
    /// top of it. With a path as argument it is the project stored there, or else a preview of the
    /// images in that folder (for a file: the folder it lies in). That folder is also the source
    /// folder a new project starts with, until a project is open.
    /// </summary>
    public async Task StartAsync(string? pathArgument)
    {
        ApplyStartupLanguage();

        if (pathArgument is null)
        {
            if (!_settings.IsIntroductionSeen)
            {
                // Whoever starts with a path wants to see those pictures; the introduction waits for a plain start.
                PresentIntroductionAsync().Forget(ReportUnexpected);
            }

            if (_settings.RecentProjects.Count == 0)
            {
                await NewProjectAsync();
            }
        }
        else if (IsProjectLocation(pathArgument))
        {
            await OpenProjectFileAsync(ToProjectFilePath(pathArgument));
        }
        else if (_services.FileSystem.DirectoryExists(pathArgument))
        {
            await ShowPreviewAsync(pathArgument, imagePath: null);
        }
        else if (_services.FileSystem.FileExists(pathArgument))
        {
            var imagePath = Path.GetFullPath(pathArgument);
            await ShowPreviewAsync(Path.GetDirectoryName(imagePath)!, imagePath);
        }
        else
        {
            // Nothing is there: opening it as a project tells the user so.
            await OpenProjectFileAsync(pathArgument);
        }
    }

    /// <summary>
    /// Prepares quitting: lets the user deal with running work and unsaved changes and makes
    /// sure the project file is written. Returns false if the application must stay open.
    /// </summary>
    public async Task<bool> TryQuitAsync()
    {
        if (Busy is { } busy && !await TryStopRunningWorkAsync(busy))
        {
            return false;
        }

        if (!await TryLeaveProjectAsync())
        {
            return false;
        }

        _services.Settings.Save(_settings);
        return true;
    }

    /// <summary>Takes note of a failure nobody expected and tells the user about it.</summary>
    public void ReportUnexpected(Exception exception) => _shell.ReportUnexpected(exception);

    /// <summary>Carries out a keyboard shortcut. Returns true if it had an effect worth consuming the key for.</summary>
    public bool Handle(Shortcut shortcut)
    {
        if (Dialog is { } dialog)
        {
            return ShortcutRouting.HandleInDialog(dialog, shortcut.Action);
        }

        if (Busy is not null)
        {
            return false;
        }

        if (Introduction is { } introduction && shortcut.Action == ShortcutAction.Confirm)
        {
            introduction.CloseCommand.Execute(null);
            return true;
        }

        return HandleGlobally(shortcut.Action) || (IsReviewing && !IsOverlayOpen && ShortcutRouting.HandleInReview(_review!, shortcut));
    }

    /// <inheritdoc />
    public override void RefreshTexts()
    {
        base.RefreshTexts();
        CurrentPage.RefreshTexts();
        _review?.RefreshTexts();
    }

    /// <summary>Uses the language chosen earlier, or the one of the operating system on first start.</summary>
    private void ApplyStartupLanguage()
    {
        var chosen = _texts.AvailableLanguages.FirstOrDefault(language => language.Name == _settings.Language);
        _texts.SetLanguage(chosen ?? _texts.BestMatchFor(System.Globalization.CultureInfo.CurrentUICulture));
        RefreshTexts();
    }

    private bool IsOverlayOpen => IsShortcutHelpVisible || Introduction is not null || _review?.RecipientsEditor is not null;

    [RelayCommand]
    private async Task NewProjectAsync()
    {
        var setup = new ProjectSetupViewModel(
            _texts,
            _shell,
            _services.FolderPicker,
            _services.FileSystem,
            _projects.ProjectExistsIn,
            _startFolder is null ? null : [_startFolder]);
        var result = await ShowSetupPageAsync(setup);
        if (result is null || !await TryLeaveProjectAsync())
        {
            ShowProjectOrStartPage();
            return;
        }

        await CreateOrOpenProjectAsync(result);
    }

    /// <summary>Creates the project the user set up, or opens the one already in the target folder. Returns true if a project is shown afterwards.</summary>
    private async Task<bool> CreateOrOpenProjectAsync(ProjectSetupResult result)
    {
        if (result.OpenExisting)
        {
            await OpenProjectFileAsync(ProjectFileFormat.PathIn(result.TargetFolder));
            return false;
        }

        var request = new NewProjectRequest(
            result.Name,
            result.SourceFolders.Select(folder => folder.Path).ToList(),
            result.TargetFolder);

        var created = await _projects.CreateAsync(request);
        if (created.IsSuccess)
        {
            _review?.Dispose();
            return await ShowProjectAsync(created.Value);
        }

        await _shell.InformAsync(_texts.Text("Error_Title"), _texts.Format("Error_CannotCreateProject", ("detail", created.Error.Detail)));
        ShowProjectOrStartPage();
        return false;
    }

    /// <summary>Shows the images of a folder without a project, starting at the given image if there is one.</summary>
    private async Task ShowPreviewAsync(string folder, string? imagePath)
    {
        _startFolder = Core.IO.PathRules.Normalize(folder);
        await ShowProjectAsync(_projects.OpenPreview(folder));
        if (imagePath is not null)
        {
            _review?.ShowImage(imagePath);
        }
    }

    /// <summary>
    /// The user did something in the preview that needs a project. Asks for target folder and name,
    /// creates the project, and then carries out what the user wanted on the image they were looking at.
    /// </summary>
    private async Task CreateProjectFromPreviewAsync(ReviewViewModel preview, ProjectRequiredEventArgs wanted)
    {
        var setup = new ProjectSetupViewModel(
            _texts,
            _shell,
            _services.FolderPicker,
            _services.FileSystem,
            _projects.ProjectExistsIn,
            preview.OpenProject.Project.ActiveSources.Select(source => source.Path),
            _texts.Text("Setup_Hint_FromPreview"));

        var result = await ShowSetupPageAsync(setup);

        // Nothing is lost with the preview, so it is only given up once the project stands.
        CurrentPage = preview;
        if (result is null || !await CreateOrOpenProjectAsync(result) || _review is not { IsPreview: false } review)
        {
            return;
        }

        if (wanted.ImagePath is not null)
        {
            review.ShowImage(wanted.ImagePath);
        }

        switch (wanted.Decision)
        {
            case Core.Model.Decision.Keep:
                review.KeepCommand.Execute(null);
                break;
            case Core.Model.Decision.Reject:
                review.RejectCommand.Execute(null);
                break;
        }
    }

    [RelayCommand]
    private async Task OpenProjectAsync()
    {
        var path = await _services.FolderPicker.PickProjectFileAsync(_texts.Text("Menu_OpenProject"));
        if (path is not null)
        {
            await OpenProjectFileAsync(path);
        }
    }

    [RelayCommand]
    private Task OpenRecentProjectAsync(RecentProjectItem project) => OpenProjectFileAsync(project.ProjectFilePath);

    [RelayCommand]
    private void ForgetRecentProject(RecentProjectItem project)
    {
        UpdateSettings(_settings with { RecentProjects = RecentProjectList.Without(_settings.RecentProjects, project.ProjectFilePath) });
    }

    [RelayCommand]
    private async Task CloseProjectAsync()
    {
        if (HasProject && await TryLeaveProjectAsync())
        {
            ShowProjectOrStartPage();
        }
    }

    [RelayCommand]
    private async Task EditSourceFoldersAsync()
    {
        if (_review is not { } review)
        {
            return;
        }

        if (review.IsPreview)
        {
            // The preview asks for a project first; its folders are chosen there.
            review.EditSourceFoldersCommand.Execute(null);
            return;
        }

        var project = review.OpenProject.Project;
        var setup = new ProjectSetupViewModel(
            _texts,
            _shell,
            _services.FolderPicker,
            _services.FileSystem,
            review.ProjectName,
            review.TargetFolder,
            project.ActiveSources.Select(source => new SourceFolderItem(_services.FileSystem, source.Path, source.Id)));

        var result = await ShowSetupPageAsync(setup);
        CurrentPage = review;
        if (result is null)
        {
            return;
        }

        foreach (var folder in result.SourceFolders.Where(folder => folder.SourceId is not null))
        {
            project.RelocateSourceFolder(folder.SourceId!, folder.Path);
        }

        project.SetSourceFolders(result.SourceFolders.Select(folder => folder.Path));
        if (!await review.LoadImagesAsync())
        {
            await CloseAfterStoppedScanAsync(review);
        }
    }

    [RelayCommand]
    private void ManageRecipients() => _review?.ManageRecipientsCommand.Execute(null);

    [RelayCommand]
    private void OpenTargetFolder() => _review?.OpenTargetFolderCommand.Execute(null);

    [RelayCommand]
    private void SetLanguage(LanguageItem language)
    {
        _texts.SetLanguage(language.Culture);
        UpdateSettings(_settings with { Language = language.Culture.Name });
        RefreshTexts();
    }

    [RelayCommand]
    private void ShowShortcuts() => IsShortcutHelpVisible = true;

    [RelayCommand]
    private void HideShortcuts() => IsShortcutHelpVisible = false;

    /// <summary>
    /// Shows the introduction because the user asked for it. Whoever reads it again starts over,
    /// so the hints come back as well; there is no other place to switch them on again.
    /// </summary>
    [RelayCommand]
    private void ShowIntroduction()
    {
        _hints.Restart();
        PresentIntroductionAsync().Forget(ReportUnexpected);
    }

    private async Task PresentIntroductionAsync()
    {
        if (Introduction is not null)
        {
            return;
        }

        var introduction = new IntroductionViewModel();
        Introduction = introduction;
        await introduction.Closed;
        Introduction = null;

        if (!_settings.IsIntroductionSeen)
        {
            UpdateSettings(_settings with { IsIntroductionSeen = true });
        }
    }

    [RelayCommand]
    private void Quit() => CloseRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>True if the path is a project file or a folder that holds one.</summary>
    private bool IsProjectLocation(string fileOrFolder)
    {
        return _services.FileSystem.DirectoryExists(fileOrFolder)
            ? _projects.ProjectExistsIn(fileOrFolder)
            : string.Equals(Path.GetExtension(fileOrFolder), ProjectFileExtension, StringComparison.OrdinalIgnoreCase);
    }

    private string ToProjectFilePath(string fileOrFolder)
    {
        return _services.FileSystem.DirectoryExists(fileOrFolder) ? ProjectFileFormat.PathIn(fileOrFolder) : fileOrFolder;
    }

    private static string Capitalize(string text)
    {
        return text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];
    }

    private bool HandleGlobally(ShortcutAction action)
    {
        switch (action)
        {
            case ShortcutAction.Escape:
                HandleEscape();
                return true;
            case ShortcutAction.NewProject:
                NewProjectCommand.Execute(null);
                return true;
            case ShortcutAction.OpenProject:
                OpenProjectCommand.Execute(null);
                return true;
            case ShortcutAction.CloseProject:
                CloseProjectCommand.Execute(null);
                return true;
            case ShortcutAction.ToggleFullScreen:
                IsFullScreen = !IsFullScreen;
                return true;
            case ShortcutAction.ShowShortcuts:
                IsShortcutHelpVisible = !IsShortcutHelpVisible;
                return true;
            case ShortcutAction.Quit:
                Quit();
                return true;
            default:
                return false;
        }
    }

    /// <summary>Escape takes back the most recent "layer": full screen, then what lies on top, then the application.</summary>
    private void HandleEscape()
    {
        if (IsFullScreen)
        {
            IsFullScreen = false;
        }
        else if (IsShortcutHelpVisible)
        {
            IsShortcutHelpVisible = false;
        }
        else if (Introduction is { } introduction)
        {
            introduction.CloseCommand.Execute(null);
        }
        else if (_review?.RecipientsEditor is { } editor)
        {
            editor.CloseCommand.Execute(null);
        }
        else if (CurrentPage is ProjectSetupViewModel setup)
        {
            setup.CancelCommand.Execute(null);
        }
        else
        {
            Quit();
        }
    }

    private async Task<ProjectSetupResult?> ShowSetupPageAsync(ProjectSetupViewModel setup)
    {
        CurrentPage = setup;
        return await setup.Completion;
    }

    private async Task OpenProjectFileAsync(string projectFilePath)
    {
        if (_review is { IsPreview: false } open && PathsAreSame(ProjectFileFormat.PathIn(open.TargetFolder), projectFilePath))
        {
            CurrentPage = open;
            return;
        }

        if (!await TryLeaveProjectAsync())
        {
            return;
        }

        var opened = await _projects.OpenAsync(projectFilePath);
        if (opened.IsSuccess)
        {
            await ShowProjectAsync(opened.Value);
        }
        else
        {
            await _shell.InformAsync(_texts.Text("Error_CannotOpenProject_Title"), _errorTexts.Describe(opened.Error), [projectFilePath]);
            ShowProjectOrStartPage();
        }
    }

    private static bool PathsAreSame(string first, string second)
    {
        return Core.IO.PathRules.AreSame(first, second);
    }

    /// <summary>
    /// Shows the project and reads its images. Returns false if the user stopped the reading;
    /// the project is closed again then, because without its images there is nothing to show.
    /// </summary>
    private async Task<bool> ShowProjectAsync(OpenProject project)
    {
        var review = new ReviewViewModel(project, _texts, _shell, _services.ImageLoader, _services.FileManager, _hints);
        review.EditSourceFoldersRequested += (_, _) => EditSourceFoldersCommand.Execute(null);
        review.ProjectRequired += (_, wanted) => CreateProjectFromPreviewAsync(review, wanted).Forget(ReportUnexpected);

        _review = review;
        CurrentPage = review;
        RaiseProjectChanged();

        if (!review.IsPreview)
        {
            // The start folder has served its purpose, or the user turned to another project.
            _startFolder = null;
        }

        if (!await review.LoadImagesAsync())
        {
            await CloseAfterStoppedScanAsync(review);
            return false;
        }

        RememberAsRecent(review);
        return true;
    }

    /// <summary>
    /// Closes a project whose images the user did not want to wait for. Everything decided so
    /// far is in the project file; opening the project again reads the images again.
    /// </summary>
    private async Task CloseAfterStoppedScanAsync(ReviewViewModel review)
    {
        await review.OpenProject.FlushAsync();
        if (ReferenceEquals(_review, review))
        {
            review.Dispose();
            _review = null;
            ShowProjectOrStartPage();
        }
    }

    private void ShowProjectOrStartPage()
    {
        CurrentPage = _review is not null ? _review : new StartViewModel(this);
        RaiseProjectChanged();
    }

    /// <summary>
    /// Closes the open project, if any. Unsaved selection changes are pointed out first, and the
    /// project file is guaranteed to be written. Returns false if the project must stay open.
    /// </summary>
    private async Task<bool> TryLeaveProjectAsync()
    {
        if (_review is not { } review)
        {
            return true;
        }

        if (review.HasPendingChanges && !await TryResolvePendingChangesAsync(review))
        {
            return false;
        }

        var error = await review.OpenProject.FlushAsync();
        if (error is not null)
        {
            await _shell.InformAsync(_texts.Text("Error_Title"), _texts.Format("Error_CannotSaveProject", ("detail", error.Detail)), [error.Path]);
            return false;
        }

        RememberAsRecent(review);
        review.Dispose();
        _review = null;
        RaiseProjectChanged();
        return true;
    }

    private async Task<bool> TryResolvePendingChangesAsync(ReviewViewModel review)
    {
        var answer = await _shell.AskAsync(new DialogRequest(
            _texts.Text("Leave_Pending_Title"),
            _texts.Plural("Leave_Pending_Message", review.PendingChanges),
            [
                new DialogChoice(ChoiceSave, _texts.Text("Review_SaveSelection"), IsPrimary: true),
                new DialogChoice(ChoiceLeave, _texts.Text("Leave_Pending_Leave")),
                new DialogChoice(ChoiceCancel, _texts.Text("Dialog_Cancel"), IsCancel: true),
            ]));

        if (answer == ChoiceSave)
        {
            await review.SaveSelectionCommand.ExecuteAsync(null);

            // If something could not be copied, the user has just been told; stay so they can react.
            return !review.HasPendingChanges;
        }

        return answer == ChoiceLeave;
    }

    private async Task<bool> TryStopRunningWorkAsync(BusyViewModel busy)
    {
        if (!busy.CanCancel || busy.IsReadOnly)
        {
            // Reading the source folders changes nothing, so it need not hold up quitting.
            return true;
        }

        var answer = await _shell.AskAsync(new DialogRequest(
            _texts.Text("Leave_Busy_Title"),
            _texts.Text("Leave_Busy_Message"),
            [
                new DialogChoice(ChoiceWait, _texts.Text("Leave_Busy_Wait"), IsPrimary: true, IsCancel: true),
                new DialogChoice(ChoiceStop, _texts.Text("Leave_Busy_Stop")),
            ]));

        if (answer != ChoiceStop)
        {
            return false;
        }

        busy.CancelCommand.Execute(null);
        while (ReferenceEquals(Busy, busy))
        {
            await Task.Delay(TimeSpan.FromMilliseconds(50));
        }

        return true;
    }

    private void RememberAsRecent(ReviewViewModel review)
    {
        if (review.IsPreview)
        {
            // A preview is stored nowhere, so there is nothing to come back to.
            return;
        }

        var path = ProjectFileFormat.PathIn(review.TargetFolder);
        var entry = new RecentProject(path, review.ProjectName, _services.Clock.GetUtcNow(), review.KeptCount, review.RejectedCount, review.OpenCount);

        UpdateSettings(_settings with { RecentProjects = RecentProjectList.With(_settings.RecentProjects, entry) });
    }

    private void UpdateSettings(AppSettings settings)
    {
        _settings = settings;
        _services.Settings.Save(settings);
        OnPropertyChanged(nameof(RecentProjects));
        OnPropertyChanged(nameof(Languages));
        CurrentPage.RefreshTexts();
    }

    private void RaiseProjectChanged()
    {
        OnPropertyChanged(nameof(Review));
        OnPropertyChanged(nameof(HasProject));
        OnPropertyChanged(nameof(IsReviewing));
        OnPropertyChanged(nameof(WindowTitle));
    }
}
