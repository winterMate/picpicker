using System.Globalization;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using ImageMagick;
using PicPicker.App.Imaging;
using PicPicker.App.Input;
using PicPicker.App.Localization;
using PicPicker.App.Services;
using PicPicker.App.ViewModels;
using PicPicker.App.Views;
using PicPicker.Core.IO;
using PicPicker.Core.Projects;
using PicPicker.Tests.Support;

namespace PicPicker.Tests.App;

/// <summary>
/// Loads every view in a window without a screen and walks through the application once.
/// This catches views that fail to load. With the environment variable
/// PICPICKER_SCREENSHOTS set to a folder, a picture of every step is saved there.
/// </summary>
public class ViewRenderingTests
{
    private const string ScreenshotFolderVariable = "PICPICKER_SCREENSHOTS";

    [Fact]
    public async Task Every_view_loads_and_renders_through_a_complete_pass()
    {
        await HeadlessApp.Session.Dispatch(WalkThroughApplicationAsync, TestContext.Current.CancellationToken);
    }

    /// <returns>Always true; the session only waits for asynchronous work that returns a value.</returns>
    private static async Task<bool> WalkThroughApplicationAsync()
    {
        using var folder = new TemporaryFolder();
        var camera = CreatePictures(folder);
        var picker = new FakeFolderPicker();
        var texts = new Localizer();
        LocalizedTexts.Instance.Attach(texts);

        var fileSystem = new PhysicalFileSystem();
        var viewModel = new MainWindowViewModel(texts, new AppServices(
            new ProjectService(fileSystem, TimeProvider.System),
            fileSystem,
            new AppSettingsStore(folder.PathOf("settings/settings.json"), fileSystem),
            picker,
            new FakeFileManager(),
            new ImageLoader(),
            new FakeErrorLog(),
            TimeProvider.System));
        var window = new MainWindow { DataContext = viewModel };
        window.Show();

        // The introduction of the first start
        viewModel.ShowIntroductionCommand.Execute(null);
        await CaptureAsync(window, "00-introduction");
        viewModel.Handle(new Shortcut(ShortcutAction.Escape));
        Assert.Null(viewModel.Introduction);

        // New project
        var creating = viewModel.NewProjectCommand.ExecuteAsync(null);
        var setup = Assert.IsType<ProjectSetupViewModel>(viewModel.CurrentPage);
        picker.FolderChoices.Enqueue([camera]);
        await setup.AddSourceFoldersCommand.ExecuteAsync(null);
        picker.FolderChoices.Enqueue([folder.PathOf("Holiday 2026")]);
        await setup.ChooseTargetFolderCommand.ExecuteAsync(null);
        await CaptureAsync(window, "02-new-project");
        await setup.ConfirmCommand.ExecuteAsync(null);
        await creating;

        // Deciding
        var review = Assert.IsType<ReviewViewModel>(viewModel.CurrentPage);
        await CaptureAsync(window, "03-review-open");
        review.KeepCommand.Execute(null);
        await CaptureAsync(window, "04-review-feedback", settle: false);
        review.PreviousCommand.Execute(null);
        await CaptureAsync(window, "05-review-kept");
        review.NextCommand.Execute(null);
        review.RejectCommand.Execute(null);
        review.PreviousCommand.Execute(null);
        await CaptureAsync(window, "06-review-rejected");
        review.NextCommand.Execute(null);
        review.KeepCommand.Execute(null);
        review.NextCommand.Execute(null);
        await CaptureAsync(window, "07-review-broken");
        review.RejectCommand.Execute(null);
        review.KeepCommand.Execute(null);
        Assert.True(review.IsSummaryVisible);
        await CaptureAsync(window, "08-summary");

        // Names and assigning
        var assigning = review.ShowAssigningCommand.ExecuteAsync(null);
        var editor = review.RecipientsEditor!;
        editor.NameInput = "Nora";
        editor.SubmitCommand.Execute(null);
        editor.NameInput = "Ben";
        editor.SubmitCommand.Execute(null);
        editor.NameInput = "a/b";
        editor.SubmitCommand.Execute(null);
        await CaptureAsync(window, "09-names");
        editor.CloseCommand.Execute(null);
        await assigning;
        review.AssignByNumber(1);
        await CaptureAsync(window, "10-assign");
        review.NextCommand.Execute(null);
        review.AssignByNumber(0);
        review.NextCommand.Execute(null);
        await CaptureAsync(window, "11-assign-summary");

        // The pictures of one name, opened from the overview.
        review.ViewRecipientImagesCommand.Execute(review.RecipientChoices[0]);
        await CaptureAsync(window, "11a-name-pictures");
        review.NextCommand.Execute(null);

        // The question where pictures for "All" go; Escape cancels the finalizing.
        var finalizing = review.FinalizeCommand.ExecuteAsync(null);
        await CaptureAsync(window, "11b-finalize-all");
        viewModel.Handle(new Shortcut(ShortcutAction.Escape));
        await finalizing;

        // Dialog, shortcut overview, German
        var closing = viewModel.CloseProjectCommand.ExecuteAsync(null);
        await CaptureAsync(window, "12-dialog");
        viewModel.Handle(new Shortcut(ShortcutAction.Escape));
        await closing;
        viewModel.ShowShortcutsCommand.Execute(null);
        await CaptureAsync(window, "13-shortcuts");
        viewModel.HideShortcutsCommand.Execute(null);
        viewModel.SetLanguageCommand.Execute(viewModel.Languages.Single(language => language.Culture.Name == "de"));
        review.ShowSelectionCommand.Execute(null);
        review.PreviousCommand.Execute(null);
        await CaptureAsync(window, "14-german");
        Assert.Equal("de", texts.Language.Name);

        // Every other language, to see that its texts fit
        var german = viewModel.Languages.Single(language => language.IsCurrent);
        foreach (var language in viewModel.Languages.Where(language => language.Culture.Name is not ("en" or "de")))
        {
            viewModel.SetLanguageCommand.Execute(language);
            await CaptureAsync(window, $"14-{language.Culture.Name}");
            Assert.Equal(language.Culture.Name, texts.Language.Name);
        }

        viewModel.SetLanguageCommand.Execute(german);

        // Start page with a recent project
        await review.SaveSelectionCommand.ExecuteAsync(null);
        await viewModel.CloseProjectCommand.ExecuteAsync(null);
        Assert.IsType<StartViewModel>(viewModel.CurrentPage);
        await CaptureAsync(window, "01-start");

        texts.SetLanguage(CultureInfo.GetCultureInfo("en"));

        // Without its view model the window closes at once instead of asking about unsaved work.
        window.DataContext = null;
        window.Close();
        return true;
    }

    /// <summary>Creates a folder with a few real pictures of different shapes and one broken file.</summary>
    private static string CreatePictures(TemporaryFolder folder)
    {
        WritePicture(folder.PathOf("camera/IMG_0001.jpg"), 1600, 1067, "plasma:tomato-steelblue");
        WritePicture(folder.PathOf("camera/IMG_0002.jpg"), 1067, 1600, "plasma:gold-seagreen");
        WritePicture(folder.PathOf("camera/IMG_0003.png"), 480, 320, "plasma:orchid-navy");
        folder.CreateFile("camera/IMG_0004.jpg");
        WritePicture(folder.PathOf("camera/IMG_0005.jpg"), 1600, 900, "plasma:skyblue-sienna");
        return folder.PathOf("camera");
    }

    private static void WritePicture(string path, uint width, uint height, string pattern)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var settings = new MagickReadSettings { Width = width, Height = height };
        using var image = new MagickImage(pattern, settings);
        image.Write(path);
    }

    /// <summary>Lets the window catch up with the view models and, if asked for, saves a picture of it.</summary>
    private static async Task CaptureAsync(Window window, string name, bool settle = true)
    {
        if (settle)
        {
            // Pictures are decoded in the background and the decision flash fades after a moment.
            await Task.Delay(TimeSpan.FromMilliseconds(600));
        }

        Dispatcher.UIThread.RunJobs();
        var frame = window.CaptureRenderedFrame();
        Assert.NotNull(frame);

        if (Environment.GetEnvironmentVariable(ScreenshotFolderVariable) is { Length: > 0 } screenshotFolder)
        {
            Directory.CreateDirectory(screenshotFolder);
            frame.Save(Path.Combine(screenshotFolder, name + ".png"), new PngBitmapEncoderOptions());
        }
    }
}
