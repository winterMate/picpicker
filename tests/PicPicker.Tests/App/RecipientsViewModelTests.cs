using PicPicker.App.Localization;
using PicPicker.App.ViewModels;
using PicPicker.Core.Model;
using PicPicker.Tests.Support;

namespace PicPicker.Tests.App;

public class RecipientsViewModelTests
{
    [Fact]
    public void A_name_can_be_added_renamed_and_given_another_icon()
    {
        var (project, editor, _) = CreateEditor();

        editor.NameInput = "  Nora ";
        editor.SubmitCommand.Execute(null);
        editor.EditCommand.Execute(editor.Recipients[0]);
        editor.NameInput = "Mama";
        editor.SelectedIcon = editor.IconChoices.Single(choice => choice.Icon == "heart");
        editor.SubmitCommand.Execute(null);

        var recipient = Assert.Single(project.Snapshot.Recipients);
        Assert.Equal(("Mama", "heart"), (recipient.Name, recipient.Icon));
        Assert.False(editor.IsEditing);
    }

    [Theory]
    [InlineData("", "Enter a name.")]
    [InlineData("a/b", "The name must not contain any of these characters: / \\ : * ? \" < > |")]
    [InlineData("All", "This name is reserved for “All”.")]
    [InlineData("alle", "This name is reserved for “All”.")]
    [InlineData("Todos", "This name is reserved for “All”.")]
    [InlineData("tous", "This name is reserved for “All”.")]
    [InlineData("TUTTI", "This name is reserved for “All”.")]
    [InlineData("alla", "This name is reserved for “All”.")]
    [InlineData("nora", "An album with this name already exists.")]
    public void A_name_that_breaks_a_rule_is_refused_with_an_explanation(string name, string expectedError)
    {
        var (project, editor, _) = CreateEditor();
        project.AddRecipient("Nora", "cat");

        editor.NameInput = name;
        editor.SubmitCommand.Execute(null);

        Assert.Equal(expectedError, editor.ErrorText);
        Assert.Single(project.Snapshot.Recipients);
    }

    [Fact]
    public async Task Deleting_a_name_asks_first_and_removes_its_assignments()
    {
        var (project, editor, shell) = CreateEditor();
        var recipient = project.AddRecipient("Nora", "cat");
        var key = new ImageKey("s1", "a.jpg");
        project.ToggleAssignment(key, recipient.Id);

        shell.ConfirmAnswer = false;
        await editor.DeleteCommand.ExecuteAsync(editor.Recipients[0]);
        Assert.Single(project.Snapshot.Recipients);

        shell.ConfirmAnswer = true;
        await editor.DeleteCommand.ExecuteAsync(editor.Recipients[0]);

        Assert.Empty(project.Snapshot.Recipients);
        Assert.True(project.Snapshot.StateOf(key).AssignedTo.IsEmpty);
    }

    [Fact]
    public void A_new_name_is_offered_an_icon_nobody_has_yet()
    {
        var (project, firstEditor, shell) = CreateEditor();
        project.AddRecipient("Nora", firstEditor.IconChoices[0].Icon);
        var editor = new RecipientsViewModel(project, new Localizer(), shell);

        editor.NameInput = "Ben";
        editor.SubmitCommand.Execute(null);

        Assert.Equal(2, project.Snapshot.Recipients.Select(recipient => recipient.Icon).Distinct().Count());
    }

    private static (Project Project, RecipientsViewModel Editor, FakeShell Shell) CreateEditor()
    {
        var project = new Project(Project.CreateNew("Test", [], FixedClock.Default), FixedClock.Default);
        var shell = new FakeShell();
        return (project, new RecipientsViewModel(project, new Localizer(), shell), shell);
    }
}
