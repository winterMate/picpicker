using Avalonia.Controls;
using PicPicker.App.Views;
using PicPicker.Tests.Support;

namespace PicPicker.Tests.App;

public class MacMenuBarTests
{
    [Fact]
    public async Task The_application_menu_starts_with_the_languages_and_marks_the_one_shown()
    {
        await HeadlessApp.Session.Dispatch(
            async () =>
            {
                await using var harness = new WindowHarness();
                var standardEntry = new NativeMenuItem("Quit");
                var menuBar = new MacMenuBar(harness.Window, [standardEntry]);
                Assert.Equal(2, menuBar.ApplicationMenu.Items.Count);
                Assert.Same(standardEntry, menuBar.ApplicationMenu.Items[1]);
                var languages = SubmenuOf(menuBar.ApplicationMenu.Items[0]);
                var other = harness.Window.Languages.First(language => !language.IsCurrent);

                Assert.Equal(harness.Window.Languages.Select(language => language.Name), languages.Select(item => item.Header));
                Assert.NotEqual(other.Name, Assert.Single(languages, item => item.IsChecked).Header);

                harness.Window.SetLanguageCommand.Execute(other);
                menuBar.Update();

                Assert.Equal(other.Name, Assert.Single(SubmenuOf(menuBar.ApplicationMenu.Items[0]), item => item.IsChecked).Header);
                return true;
            },
            TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task The_project_menu_follows_the_open_project_and_help_shows_the_version()
    {
        await HeadlessApp.Session.Dispatch(
            async () =>
            {
                await using var harness = new WindowHarness();
                var menuBar = new MacMenuBar(harness.Window, []);
                Assert.Equal(2, menuBar.WindowMenu.Items.Count);
                var project = SubmenuOf(menuBar.WindowMenu.Items[0]);
                var help = SubmenuOf(menuBar.WindowMenu.Items[1]);
                var (recentProjects, closeProject) = (project[2], project[^1]);

                Assert.False(recentProjects.IsEnabled);
                Assert.False(closeProject.IsEnabled);
                Assert.Equal(harness.Window.VersionText, help[^1].Header);
                Assert.False(help[^1].IsEnabled);

                await harness.CreateProjectAsync("selection", harness.CreatePictures("camera", "a.jpg"));
                menuBar.Update();

                Assert.True(closeProject.IsEnabled);
                Assert.Equal("selection", Assert.Single(SubmenuOf(recentProjects)).Header);
                return true;
            },
            TestContext.Current.CancellationToken);
    }

    /// <summary>The entries of a submenu that can be chosen, without the separators.</summary>
    private static List<NativeMenuItem> SubmenuOf(NativeMenuItemBase item)
    {
        return Assert.IsType<NativeMenuItem>(item).Menu!.Items.OfType<NativeMenuItem>().ToList();
    }
}
