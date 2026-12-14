using PicPicker.App.Localization;
using PicPicker.App.Services;
using PicPicker.App.ViewModels;
using PicPicker.Core.IO;
using PicPicker.Core.Projects;

namespace PicPicker.Tests.Support;

/// <summary>
/// The window's view model with everything around it replaced by fakes, plus the steps a
/// user would take in it. Each harness has its own folder for pictures, targets and settings.
/// </summary>
internal sealed class WindowHarness : IAsyncDisposable
{
    public WindowHarness()
    {
        Texts = new Localizer();
        Window = CreateWindow();
    }

    public TemporaryFolder Folder { get; } = new();

    public FakeFolderPicker Picker { get; } = new();

    public FakeErrorLog ErrorLog { get; } = new();

    public Localizer Texts { get; }

    public MainWindowViewModel Window { get; private set; }

    public string SettingsPath => Folder.PathOf("settings/settings.json");

    public ReviewViewModel Review => Assert.IsType<ReviewViewModel>(Window.CurrentPage);

    /// <summary>
    /// Simulates quitting and starting the application again: same settings, fresh window.
    /// If quitting points out an unsaved selection, the answer is to quit without saving it.
    /// </summary>
    public async Task RestartAsync()
    {
        var quitting = Window.TryQuitAsync();
        await Wait.UntilAsync(() => quitting.IsCompleted || Window.Dialog is not null, "quitting or its dialog");
        if (!quitting.IsCompleted)
        {
            await AnswerDialogAsync(choice => !choice.IsPrimary && !choice.IsCancel);
        }

        Assert.True(await quitting);
        Window = CreateWindow();
        await Window.StartAsync(pathArgument: null);
    }

    /// <summary>Creates a source folder with the given pictures and returns its path.</summary>
    public string CreatePictures(string folderName, params string[] fileNames)
    {
        foreach (var fileName in fileNames)
        {
            Folder.CreateFile($"{folderName}/{fileName}");
        }

        return Folder.CreateFolder(folderName);
    }

    /// <summary>Goes through "new project" the way a user does: choose folders, confirm.</summary>
    public async Task CreateProjectAsync(string targetName, params string[] sourceFolders)
    {
        var creating = Window.NewProjectCommand.ExecuteAsync(null);
        await FillInSetupAsync(Folder.PathOf(targetName), sourceFolders);
        await creating;
    }

    /// <summary>Fills in the project setup page that is showing and confirms it.</summary>
    public async Task FillInSetupAsync(string targetFolder, params string[] sourceFolders)
    {
        await Wait.UntilAsync(() => Window.CurrentPage is ProjectSetupViewModel, "the project setup page");
        var setup = (ProjectSetupViewModel)Window.CurrentPage;

        Picker.FolderChoices.Enqueue(sourceFolders);
        await setup.AddSourceFoldersCommand.ExecuteAsync(null);
        Picker.FolderChoices.Enqueue([targetFolder]);
        await setup.ChooseTargetFolderCommand.ExecuteAsync(null);
        _ = setup.ConfirmCommand.ExecuteAsync(null);
    }

    /// <summary>Waits for the next dialog and picks the answer that matches.</summary>
    public async Task<DialogViewModel> AnswerDialogAsync(Func<DialogChoice, bool> answer)
    {
        await Wait.UntilAsync(() => Window.Dialog is not null, "a dialog");
        var dialog = Window.Dialog!;
        dialog.ChooseCommand.Execute(dialog.Choices.First(answer));
        await Wait.UntilAsync(() => !ReferenceEquals(Window.Dialog, dialog), "the dialog to close");
        return dialog;
    }

    public async ValueTask DisposeAsync()
    {
        if (Window.Review is { } review)
        {
            await review.OpenProject.FlushAsync();
        }

        Folder.Dispose();
    }

    private MainWindowViewModel CreateWindow()
    {
        var fileSystem = new PhysicalFileSystem();
        return new MainWindowViewModel(Texts, new AppServices(
            new ProjectService(fileSystem, FixedClock.Default),
            fileSystem,
            new AppSettingsStore(SettingsPath, fileSystem),
            Picker,
            new FakeFileManager(),
            new FakeImageLoader(),
            ErrorLog,
            FixedClock.Default));
    }
}
