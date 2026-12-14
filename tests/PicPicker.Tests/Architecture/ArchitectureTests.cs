using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.Loader;
using ArchUnitNET.xUnitV3;
using PicPicker.App.Localization;
using PicPicker.App.Services;
using PicPicker.Core.IO;
using PicPicker.Core.Model;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace PicPicker.Tests.Architecture;

/// <summary>
/// The rules of the architecture described in AGENTS.md and DEVELOPMENT.md, checked against
/// the compiled assemblies, so that breaking one fails a test instead of going unnoticed.
/// </summary>
public class ArchitectureTests
{
    private const string CoreNamespaces = @"^PicPicker\.Core(\.|$)";
    private const string AppNamespaces = @"^PicPicker\.App(\.|$)";

    /// <summary>The types through which files and folders are read and written directly.</summary>
    private const string DirectFileAccess = @"^System\.IO\.(File|Directory|FileInfo|DirectoryInfo|FileStream|DriveInfo)$";

    // Of the App everything but the views is loaded: the code Avalonia generates for them from
    // XAML contains methods ArchUnitNET cannot read. They hold no logic of their own anyway.
    private static readonly ArchUnitNET.Domain.Architecture Assemblies = new ArchLoader()
        .LoadAssemblies(typeof(Project).Assembly)
        .LoadNamespacesWithinAssembly(
            typeof(AppSettings).Assembly,
            "PicPicker.App.Imaging",
            "PicPicker.App.Input",
            "PicPicker.App.Localization",
            "PicPicker.App.Services",
            "PicPicker.App.ViewModels")
        .Build();

    [Fact]
    public void Core_knows_neither_the_App_nor_a_user_interface()
    {
        Types().That().ResideInNamespaceMatching(CoreNamespaces)
            .Should().NotDependOnAnyTypesThat().ResideInNamespaceMatching(@"^(PicPicker\.App|Avalonia|CommunityToolkit|SkiaSharp|ImageMagick)(\.|$)")
            .Because("PicPicker.App depends on PicPicker.Core, never the other way round")
            .Check(Assemblies);
    }

    [Fact]
    public void In_Core_only_the_physical_file_system_touches_files()
    {
        Types().That().ResideInNamespaceMatching(CoreNamespaces)
            .And().AreNot(typeof(PhysicalFileSystem))
            .Should().NotDependOnAnyTypesThat().HaveFullNameMatching(DirectFileAccess)
            .Because("all file access goes through IFileSystem, so that tests can make it fail")
            .Check(Assemblies);
    }

    [Fact]
    public void In_the_App_files_are_touched_only_through_the_file_system_of_Core()
    {
        // The two exceptions read and write files of the application itself, not of the user:
        // the error log, which must work when nothing else does, and the languages shipped.
        Types().That().ResideInNamespaceMatching(AppNamespaces)
            .And().AreNot(typeof(FileErrorLog), typeof(Localizer))
            .Should().NotDependOnAnyTypesThat().HaveFullNameMatching(DirectFileAccess)
            .Because("view models and services reach files through IFileSystem, which tests can replace")
            .Check(Assemblies);
    }

    [Fact]
    public void View_models_know_neither_views_nor_controls()
    {
        Types().That().ResideInNamespaceMatching(@"^PicPicker\.App\.ViewModels$")
            .Should().NotDependOnAnyTypesThat().ResideInNamespaceMatching(@"^(PicPicker\.App\.Views|Avalonia\.Controls)(\.|$)")
            .Because("all behavior is in the view models, which the tests run without any view")
            .Check(Assemblies);
    }

    [Fact]
    public void What_the_view_models_build_on_does_not_know_them()
    {
        Types().That().ResideInNamespaceMatching(@"^PicPicker\.App\.(Services|Imaging|Localization)$")
            .Should().NotDependOnAnyTypesThat().ResideInNamespaceMatching(@"^PicPicker\.App\.(ViewModels|Views)$")
            .Because("services, image decoding and texts are used by the view models, not the other way round")
            .Check(Assemblies);
    }

    [Theory]
    [InlineData("Common", "IO|Model|Scanning|Recipients|Persistence|Copying|Projects")]
    [InlineData("IO", "Model|Scanning|Recipients|Persistence|Copying|Projects")]
    [InlineData("Model", "Scanning|Persistence|Copying|Projects")]
    [InlineData("Scanning", "Persistence|Copying|Projects")]
    [InlineData("Persistence", "Scanning|Copying|Projects")]
    [InlineData("Copying", "Persistence|Projects")]
    public void The_parts_of_Core_build_on_each_other_in_one_direction(string part, string partsAbove)
    {
        Types().That().ResideInNamespaceMatching($@"^PicPicker\.Core\.{part}$")
            .Should().NotDependOnAnyTypesThat().ResideInNamespaceMatching($@"^PicPicker\.Core\.({partsAbove})$")
            .Because("PicPicker.Core.Projects ties the parts together; the parts do not reach up to it or across")
            .Check(Assemblies);
    }

    [Fact]
    public void Classes_are_sealed_unless_they_are_made_to_be_derived_from()
    {
        Classes().That().ResideInNamespaceMatching(@"^PicPicker\.(Core|App)(\.|$)")
            .And().AreNotAbstract()
            .Should().BeSealed()
            .Because("a class that is not designed for inheritance should not allow it")
            .Check(Assemblies);
    }
}
