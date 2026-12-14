using PicPicker.Core.Scanning;

namespace PicPicker.Tests.Core;

public class NaturalStringComparerTests
{
    [Fact]
    public void Numbers_are_ordered_by_value_not_by_digits()
    {
        string[] names = ["image10.jpg", "image2.jpg", "image1.jpg"];

        var sorted = names.Order(NaturalStringComparer.Instance);

        Assert.Equal(["image1.jpg", "image2.jpg", "image10.jpg"], sorted);
    }

    [Fact]
    public void Case_is_ignored()
    {
        string[] names = ["b.jpg", "A.jpg", "C.jpg"];

        var sorted = names.Order(NaturalStringComparer.Instance);

        Assert.Equal(["A.jpg", "b.jpg", "C.jpg"], sorted);
    }

    [Fact]
    public void Names_differing_only_in_leading_zeros_keep_a_stable_order()
    {
        var comparer = NaturalStringComparer.Instance;

        Assert.NotEqual(0, comparer.Compare("img01.jpg", "img1.jpg"));
        Assert.Equal(-comparer.Compare("img01.jpg", "img1.jpg"), comparer.Compare("img1.jpg", "img01.jpg"));
    }
}
