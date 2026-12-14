using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using PicPicker.Core.Model;
using PicPicker.Core.Persistence;
using PicPicker.Tests.Support;

namespace PicPicker.Tests.Core;

public partial class ProjectSchemaTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_file_of_an_empty_project_is_valid()
    {
        await using var fixture = new ProjectFixture();

        await fixture.CreateAsync();

        AssertValid(File.ReadAllText(fixture.ProjectFilePath));
    }

    [Fact]
    public async Task The_file_of_a_project_with_decisions_assignments_and_copies_is_valid()
    {
        await using var fixture = new ProjectFixture();
        fixture.Folder.CreateFile("camera/day 1/ä ö ü.jpg");
        fixture.Folder.CreateFile("camera/b.jpg");
        fixture.Folder.CreateFile("phone/c.jpg");
        var project = await fixture.CreateAsync();
        var recipient = project.Project.AddRecipient("Nora", "cat");
        project.Project.SetDecision(ProjectFixture.Key("day 1/ä ö ü.jpg"), Decision.Keep);
        project.Project.ToggleAssignment(ProjectFixture.Key("day 1/ä ö ü.jpg"), recipient.Id);
        project.Project.SetDecision(ProjectFixture.Key("b.jpg"), Decision.Reject);
        project.Project.SetDecision(ProjectFixture.Key("c.jpg", "s2"), Decision.Keep);
        project.Project.ToggleAssignment(ProjectFixture.Key("c.jpg", "s2"), Recipient.AllId);
        project.Project.SetLastPosition(ProjectFixture.Key("b.jpg"));
        project.Project.SetSourceFolders([fixture.Camera]);
        await project.SaveSelectionAsync(progress: null, Cancellation);
        await project.FinalizeAsync(progress: null, Cancellation);
        await project.FlushAsync();

        AssertValid(File.ReadAllText(fixture.ProjectFilePath));
    }

    [Fact]
    public void The_examples_inside_the_schema_are_valid()
    {
        using var schema = JsonDocument.Parse(ProjectSchema.Text);

        var examples = schema.RootElement.GetProperty("examples").EnumerateArray().ToList();

        Assert.NotEmpty(examples);
        Assert.All(examples, example => AssertValid(example.GetRawText()));
    }

    [Fact]
    public void The_example_in_the_specification_is_valid()
    {
        var specification = File.ReadAllText(RepositoryFiles.PathOf("SPEC.md"));

        var example = JsonBlock().Matches(specification).Select(match => match.Groups[1].Value).Single(block => block.Contains("picpicker-project", StringComparison.Ordinal));

        AssertValid(example);
    }

    [Fact]
    public void The_schema_file_in_the_repository_is_the_one_built_into_the_application()
    {
        var schemaFile = File.ReadAllText(RepositoryFiles.PathOf("schema", "picpicker-project.schema.json"));

        Assert.Equal(schemaFile, ProjectSchema.Text);
    }

    [Fact]
    public void Every_property_in_the_schema_has_a_title_and_a_description()
    {
        using var schema = JsonDocument.Parse(ProjectSchema.Text);

        var undocumented = PropertiesOf(schema.RootElement, "#")
            .Where(property => !property.Schema.TryGetProperty("title", out _) || !property.Schema.TryGetProperty("description", out _))
            .Select(property => property.Location);

        Assert.Empty(undocumented);
    }

    [Fact]
    public void Properties_unknown_to_the_schema_are_accepted_and_ignored()
    {
        var document = ValidDocument();
        document["futureFeature"] = new JsonObject { ["enabled"] = true };
        document["images"]![0]!["rating"] = 5;

        AssertValid(document.ToJsonString());
    }

    [Theory]
    [MemberData(nameof(SchemaViolations))]
    public void A_file_that_violates_the_schema_is_rejected(string description, string location, string? replacement)
    {
        var document = ValidDocument();
        Replace(document, location, replacement);

        var result = ProjectSerializer.Deserialize(document.ToJsonString());

        Assert.False(result.IsSuccess, description);
        Assert.Equal(ProjectLoadErrorKind.SchemaViolation, result.Error!.Kind);
        Assert.NotNull(result.Error.Location);
    }

    public static TheoryData<string, string, string?> SchemaViolations() => new()
    {
        { "unknown decision", "/images/0/decision", "\"maybe\"" },
        { "all folder with a path separator", "/allFolder", "\"../all\"" },
        { "assignment that is no list", "/images/0/assignedTo", "\"n1\"" },
        { "empty assignment list", "/images/0/assignedTo", "[]" },
        { "recipient listed twice", "/images/0/assignedTo", "[\"n1\", \"n1\"]" },
        { "final copy that leaves the target folder", "/images/0/finalCopies", "[\"../a.jpg\"]" },
        { "missing sources", "/sources", null },
        { "missing name", "/name", null },
        { "empty name", "/name", "\"\"" },
        { "sources not a list", "/sources", "\"/photos\"" },
        { "image without path", "/images/0/path", null },
        { "image path leaves the source folder", "/images/0/path", "\"../secret.jpg\"" },
        { "image path with a parent segment in the middle", "/images/0/path", "\"a/../../b.jpg\"" },
        { "absolute image path", "/images/0/path", "\"/etc/passwd\"" },
        { "image path with backslashes", "/images/0/path", "\"day1\\\\a.jpg\"" },
        { "copy path leaves the target folder", "/images/0/savedCopy", "\"../a.jpg\"" },
        { "timestamp that is no timestamp", "/createdAt", "\"yesterday\"" },
        { "recipient with the reserved id", "/names/0/id", "\"all\"" },
        { "recipient name with a path separator", "/names/0/name", "\"a/b\"" },
        { "removed flag that is no boolean", "/sources/0/removed", "\"yes\"" },
    };

    [Theory]
    [InlineData("/sources/1/id", "\"s1\"", "duplicate source id")]
    [InlineData("/names/1/id", "\"n1\"", "duplicate recipient id")]
    [InlineData("/images/0/source", "\"s9\"", "image refers to an unknown source")]
    [InlineData("/images/0/assignedTo", "[\"n1\", \"n9\"]", "image refers to an unknown recipient")]
    [InlineData("/images/0/assignedTo", "[\"all\", \"n1\"]", "\"all\" combined with a recipient")]
    [InlineData("/images/1/path", "\"day1/a.jpg\"", "image listed twice")]
    [InlineData("/lastPosition/source", "\"s9\"", "last position refers to an unknown source")]
    public void A_file_that_contradicts_itself_is_rejected(string location, string replacement, string description)
    {
        var document = ValidDocument();
        Replace(document, location, replacement);

        var result = ProjectSerializer.Deserialize(document.ToJsonString());

        Assert.False(result.IsSuccess, description);
        Assert.Equal(ProjectLoadErrorKind.InconsistentData, result.Error!.Kind);
    }

    [Fact]
    public void A_file_of_a_newer_format_version_is_reported_as_such()
    {
        var document = ValidDocument();
        document["version"] = 3;

        var result = ProjectSerializer.Deserialize(document.ToJsonString());

        Assert.Equal(ProjectLoadErrorKind.UnsupportedVersion, result.Error!.Kind);
    }

    [Fact]
    public void A_file_of_format_version_1_with_single_assignments_is_upgraded_when_read()
    {
        var document = ValidDocument();
        document["version"] = 1;
        Replace(document, "/images/0/assignedTo", "\"n1\"");
        Replace(document, "/images/0/finalCopies", null);
        Replace(document, "/images/0/finalCopy", "\"Nora/a.jpg\"");

        var result = ProjectSerializer.Deserialize(document.ToJsonString());

        Assert.True(result.IsSuccess, result.Error?.Detail);
        var state = result.Value!.StateOf(new ImageKey("s1", "day1/a.jpg"));
        Assert.Equal(StringSet.Of("n1"), state.AssignedTo);
        Assert.Equal(StringSet.Of("Nora/a.jpg"), state.FinalCopies);
        Assert.Contains("\"version\": 2", ProjectSerializer.Serialize(result.Value), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{ not json", ProjectLoadErrorKind.InvalidJson)]
    [InlineData("[]", ProjectLoadErrorKind.NotAProjectFile)]
    [InlineData("{ \"format\": \"something-else\" }", ProjectLoadErrorKind.NotAProjectFile)]
    public void Content_that_is_no_project_file_is_rejected(string content, ProjectLoadErrorKind expected)
    {
        Assert.Equal(expected, ProjectSerializer.Deserialize(content).Error!.Kind);
    }

    [Fact]
    public async Task A_rejected_project_file_is_left_unchanged()
    {
        await using var fixture = new ProjectFixture();
        var content = "{ \"format\": \"picpicker-project\", \"version\": 1, \"name\": \"Broken\" }";
        Directory.CreateDirectory(fixture.Target);
        await File.WriteAllTextAsync(fixture.ProjectFilePath, content, Cancellation);

        var opened = await fixture.Service.OpenAsync(fixture.ProjectFilePath, TestContext.Current.CancellationToken);

        Assert.Equal(ProjectLoadErrorKind.SchemaViolation, opened.Error!.Kind);
        Assert.Equal(content, await File.ReadAllTextAsync(fixture.ProjectFilePath, Cancellation));
    }

    [Fact]
    public async Task A_missing_project_file_is_reported()
    {
        await using var fixture = new ProjectFixture();

        var opened = await fixture.Service.OpenAsync(fixture.ProjectFilePath, TestContext.Current.CancellationToken);

        Assert.Equal(ProjectLoadErrorKind.FileNotFound, opened.Error!.Kind);
    }

    [GeneratedRegex("```json\\s*(.*?)```", RegexOptions.Singleline)]
    private static partial Regex JsonBlock();

    private static void AssertValid(string json)
    {
        var result = ProjectSerializer.Deserialize(json);

        Assert.True(result.IsSuccess, $"{result.Error?.Kind} at {result.Error?.Location}: {result.Error?.Detail}");
    }

    /// <summary>A small valid project file that the tests break in one place each.</summary>
    private static JsonObject ValidDocument()
    {
        const string Json = """
            {
              "format": "picpicker-project",
              "version": 2,
              "name": "Valid",
              "createdAt": "2026-12-13T10:15:00Z",
              "modifiedAt": "2026-12-13T11:02:41Z",
              "sources": [ { "id": "s1", "path": "/photos/camera" }, { "id": "s2", "path": "/photos/phone" } ],
              "names": [ { "id": "n1", "name": "Nora", "icon": "cat" }, { "id": "n2", "name": "Ben", "icon": "rocket" } ],
              "images": [
                { "source": "s1", "path": "day1/a.jpg", "decision": "keep", "assignedTo": ["n1", "n2"], "savedCopy": "a.jpg", "finalCopies": ["Nora/a.jpg", "Ben/a.jpg"] },
                { "source": "s1", "path": "day1/b.jpg", "decision": "reject" }
              ],
              "lastPosition": { "source": "s1", "path": "day1/b.jpg" }
            }
            """;

        return JsonNode.Parse(Json)!.AsObject();
    }

    /// <summary>Replaces the value at a JSON location, or removes it if the replacement is null.</summary>
    private static void Replace(JsonNode document, string location, string? replacement)
    {
        var segments = location.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var parent = document;
        foreach (var segment in segments[..^1])
        {
            parent = int.TryParse(segment, out var index) ? parent![index] : parent![segment];
        }

        var last = segments[^1];
        if (replacement is null)
        {
            parent!.AsObject().Remove(last);
        }
        else
        {
            parent![last] = JsonNode.Parse(replacement);
        }
    }

    /// <summary>Lists every property definition in the schema, including those in "$defs".</summary>
    private static IEnumerable<(string Location, JsonElement Schema)> PropertiesOf(JsonElement schema, string location)
    {
        foreach (var keyword in new[] { "properties", "$defs" })
        {
            if (!schema.TryGetProperty(keyword, out var members))
            {
                continue;
            }

            foreach (var member in members.EnumerateObject())
            {
                var memberLocation = $"{location}/{keyword}/{member.Name}";
                yield return (memberLocation, member.Value);

                foreach (var nested in PropertiesOf(member.Value, memberLocation))
                {
                    yield return nested;
                }
            }
        }
    }
}
