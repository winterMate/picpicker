using PicPicker.Core.Projects;
using PicPicker.Tests.Support;

namespace PicPicker.Tests.Core;

public class ProjectSetupRulesTests
{
    [Fact]
    public void Distinct_source_folders_and_a_separate_target_folder_are_accepted()
    {
        using var folder = new TemporaryFolder();

        var errors = ProjectSetupRules.Validate([folder.PathOf("a"), folder.PathOf("b")], folder.PathOf("target"));

        Assert.Empty(errors);
    }

    [Fact]
    public void Missing_folders_are_reported()
    {
        var errors = ProjectSetupRules.Validate([], targetFolder: null);

        Assert.Equal([ProjectSetupError.NoSourceFolder, ProjectSetupError.NoTargetFolder], errors);
    }

    [Fact]
    public void A_target_folder_that_is_also_a_source_folder_is_rejected()
    {
        using var folder = new TemporaryFolder();

        var errors = ProjectSetupRules.Validate([folder.PathOf("a")], folder.PathOf("a") + Path.DirectorySeparatorChar);

        Assert.Equal([ProjectSetupError.TargetIsSourceFolder], errors);
    }

    [Fact]
    public void The_same_source_folder_twice_is_rejected()
    {
        using var folder = new TemporaryFolder();

        var errors = ProjectSetupRules.Validate([folder.PathOf("a"), folder.PathOf("a")], folder.PathOf("target"));

        Assert.Equal([ProjectSetupError.DuplicateSourceFolder], errors);
    }
}
