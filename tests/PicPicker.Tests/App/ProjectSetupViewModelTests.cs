using PicPicker.App.Localization;
using PicPicker.App.ViewModels;
using PicPicker.Core.IO;
using PicPicker.Tests.Support;

namespace PicPicker.Tests.App;

public class ProjectSetupViewModelTests
{
    [Fact]
    public async Task Only_source_folders_and_a_target_folder_are_needed_and_the_name_follows_the_target_folder()
    {
        using var folder = new TemporaryFolder();
        var picker = new FakeFolderPicker();
        var setup = new ProjectSetupViewModel(new Localizer(), new FakeShell(), picker, new PhysicalFileSystem(), _ => false);
        Assert.False(setup.CanConfirm);

        picker.FolderChoices.Enqueue([folder.CreateFolder("camera"), folder.CreateFolder("phone")]);
        await setup.AddSourceFoldersCommand.ExecuteAsync(null);
        picker.FolderChoices.Enqueue([folder.PathOf("Holiday 2026")]);
        await setup.ChooseTargetFolderCommand.ExecuteAsync(null);
        await setup.ConfirmCommand.ExecuteAsync(null);

        var result = await setup.Completion;
        Assert.Equal("Holiday 2026", result!.Name);
        Assert.Equal(2, result.SourceFolders.Count);
    }

    [Fact]
    public async Task Source_folders_can_be_reordered_and_removed_and_are_not_added_twice()
    {
        using var folder = new TemporaryFolder();
        var picker = new FakeFolderPicker();
        var setup = new ProjectSetupViewModel(new Localizer(), new FakeShell(), picker, new PhysicalFileSystem(), _ => false);
        var camera = folder.CreateFolder("camera");
        var phone = folder.CreateFolder("phone");
        var scans = folder.CreateFolder("scans");
        picker.FolderChoices.Enqueue([camera, phone, scans]);
        await setup.AddSourceFoldersCommand.ExecuteAsync(null);
        picker.FolderChoices.Enqueue([phone]);
        await setup.AddSourceFoldersCommand.ExecuteAsync(null);

        setup.MoveSourceFolderUpCommand.Execute(setup.SourceFolders[2]);
        setup.RemoveSourceFolderCommand.Execute(setup.SourceFolders[0]);

        Assert.Equal([scans, phone], setup.SourceFolders.Select(source => source.Path));
    }

    [Fact]
    public async Task A_target_folder_that_is_a_source_folder_cannot_be_confirmed()
    {
        using var folder = new TemporaryFolder();
        var picker = new FakeFolderPicker();
        var setup = new ProjectSetupViewModel(new Localizer(), new FakeShell(), picker, new PhysicalFileSystem(), _ => false);
        var camera = folder.CreateFolder("camera");
        picker.FolderChoices.Enqueue([camera]);
        await setup.AddSourceFoldersCommand.ExecuteAsync(null);
        picker.FolderChoices.Enqueue([camera]);
        await setup.ChooseTargetFolderCommand.ExecuteAsync(null);

        Assert.False(setup.CanConfirm);
        Assert.Equal("The target folder must not be one of the source folders.", setup.ErrorText);
    }

    [Fact]
    public async Task A_name_typed_by_the_user_is_not_replaced_when_the_target_folder_changes()
    {
        using var folder = new TemporaryFolder();
        var picker = new FakeFolderPicker();
        var setup = new ProjectSetupViewModel(new Localizer(), new FakeShell(), picker, new PhysicalFileSystem(), _ => false);
        setup.ProjectName = "My pictures";

        picker.FolderChoices.Enqueue([folder.PathOf("target")]);
        await setup.ChooseTargetFolderCommand.ExecuteAsync(null);

        Assert.Equal("My pictures", setup.ProjectName);
    }
}
