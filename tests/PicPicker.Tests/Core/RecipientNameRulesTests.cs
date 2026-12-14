using PicPicker.Core.Recipients;

namespace PicPicker.Tests.Core;

public class RecipientNameRulesTests
{
    private static readonly string[] OtherNames = ["Nora"];
    private static readonly string[] ReservedForAll = ["Alle", "All", "all"];

    [Theory]
    [InlineData("Ben")]
    [InlineData("Anna-Lena")]
    [InlineData("Oma & Opa")]
    public void Ordinary_names_are_allowed(string name)
    {
        Assert.Null(RecipientNameRules.Validate(name, OtherNames, ReservedForAll));
    }

    [Theory]
    [InlineData("", RecipientNameError.Empty)]
    [InlineData("a/b", RecipientNameError.InvalidCharacter)]
    [InlineData("a\\b", RecipientNameError.InvalidCharacter)]
    [InlineData("what?", RecipientNameError.InvalidCharacter)]
    [InlineData(".hidden", RecipientNameError.InvalidStartOrEnd)]
    [InlineData("dot.", RecipientNameError.InvalidStartOrEnd)]
    [InlineData(" space", RecipientNameError.InvalidStartOrEnd)]
    [InlineData("con", RecipientNameError.ReservedDeviceName)]
    [InlineData("LPT1.txt", RecipientNameError.ReservedDeviceName)]
    [InlineData("alle", RecipientNameError.ReservedForAll)]
    [InlineData("ALL", RecipientNameError.ReservedForAll)]
    [InlineData("nora", RecipientNameError.Duplicate)]
    public void Names_that_break_a_rule_are_rejected(string name, RecipientNameError expected)
    {
        Assert.Equal(expected, RecipientNameRules.Validate(name, OtherNames, ReservedForAll));
    }

    [Fact]
    public void Names_longer_than_the_limit_are_rejected()
    {
        var name = new string('x', RecipientNameRules.MaxLength + 1);

        Assert.Equal(RecipientNameError.TooLong, RecipientNameRules.Validate(name, OtherNames, ReservedForAll));
    }
}
