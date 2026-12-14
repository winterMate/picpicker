using ImageMagick;
using PicPicker.App.Imaging;
using PicPicker.Tests.Support;

namespace PicPicker.Tests.App;

public class ImageDecoderTests
{
    private const int Width = 60;
    private const int Height = 30;

    [Theory]
    [InlineData("picture.png")]
    [InlineData("picture.jpg")]
    [InlineData("picture.bmp")]
    [InlineData("picture.gif")]
    [InlineData("picture.webp")]
    [InlineData("picture.tif")]
    public void Supported_formats_are_decoded_in_their_size(string fileName)
    {
        using var folder = new TemporaryFolder();
        var path = WriteTestImage(folder, fileName, orientation: null);

        var decoded = ImageDecoder.Decode(path);

        Assert.NotNull(decoded);
        Assert.Equal((Width, Height), (decoded.Width, decoded.Height));
        Assert.Equal(Width * Height * DecodedImage.BytesPerPixel, decoded.Pixels.Length);
        AssertColors(decoded, left: "red", right: "blue");
    }

    [Theory]
    [InlineData("rotated.jpg")]
    [InlineData("rotated.tif")]
    public void A_picture_stored_on_its_side_is_shown_upright(string fileName)
    {
        using var folder = new TemporaryFolder();

        // Orientation 6: the stored picture must be turned 90 degrees clockwise, so its left edge becomes the top.
        var path = WriteTestImage(folder, fileName, orientation: 6);

        var decoded = ImageDecoder.Decode(path);

        Assert.NotNull(decoded);
        Assert.Equal((Height, Width), (decoded.Width, decoded.Height));
        Assert.Equal("red", ColorAt(decoded, decoded.Width / 2, decoded.Height / 4));
        Assert.Equal("blue", ColorAt(decoded, decoded.Width / 2, decoded.Height * 3 / 4));
    }

    [Fact]
    public void A_mirrored_picture_is_shown_the_right_way_round()
    {
        using var folder = new TemporaryFolder();

        // Orientation 2: mirrored horizontally.
        var path = WriteTestImage(folder, "mirrored.jpg", orientation: 2);

        var decoded = ImageDecoder.Decode(path);

        Assert.NotNull(decoded);
        AssertColors(decoded, left: "blue", right: "red");
    }

    [Fact]
    public void A_very_large_picture_is_scaled_down_keeping_its_proportions()
    {
        using var folder = new TemporaryFolder();
        var path = folder.PathOf("large.jpg");
        using (var image = new MagickImage(MagickColors.Green, 8000, 4000))
        {
            image.Write(path);
        }

        var decoded = ImageDecoder.Decode(path);

        Assert.NotNull(decoded);
        Assert.True(decoded.Width <= ImageDecoder.MaxDimension);
        Assert.Equal(2.0, (double)decoded.Width / decoded.Height, precision: 2);
    }

    [Theory]
    [InlineData("broken.jpg")]
    [InlineData("broken.png")]
    [InlineData("broken.heic")]
    public void A_file_that_is_no_picture_yields_nothing_instead_of_an_error(string fileName)
    {
        using var folder = new TemporaryFolder();
        var path = folder.CreateFile(fileName);

        Assert.Null(ImageDecoder.Decode(path));
    }

    [Fact]
    public void A_missing_file_yields_nothing_instead_of_an_error()
    {
        using var folder = new TemporaryFolder();

        Assert.Null(ImageDecoder.Decode(folder.PathOf("missing.jpg")));
    }

    /// <summary>Writes a picture whose left half is red and whose right half is blue.</summary>
    private static string WriteTestImage(TemporaryFolder folder, string fileName, int? orientation)
    {
        var path = folder.PathOf(fileName);
        using var image = new MagickImage(MagickColors.Red, Width, Height);
        using var rightHalf = new MagickImage(MagickColors.Blue, Width / 2, Height);
        image.Composite(rightHalf, Width / 2, 0);
        image.Quality = 100;

        if (orientation is not null)
        {
            // JPEG keeps the orientation in its EXIF data, TIFF in a tag of its own; setting both covers both.
            var profile = new ExifProfile();
            profile.SetValue(ExifTag.Orientation, (ushort)orientation.Value);
            image.SetProfile(profile);
            image.Orientation = (OrientationType)orientation.Value;
        }

        image.Write(path);
        return path;
    }

    private static void AssertColors(DecodedImage image, string left, string right)
    {
        Assert.Equal(left, ColorAt(image, image.Width / 4, image.Height / 2));
        Assert.Equal(right, ColorAt(image, image.Width * 3 / 4, image.Height / 2));
    }

    private static string ColorAt(DecodedImage image, int x, int y)
    {
        var offset = ((y * image.Width) + x) * DecodedImage.BytesPerPixel;
        var (blue, green, red) = (image.Pixels[offset], image.Pixels[offset + 1], image.Pixels[offset + 2]);

        return (red, green, blue) switch
        {
            ( > 180, < 90, < 90) => "red",
            ( < 90, < 90, > 180) => "blue",
            _ => $"rgb({red},{green},{blue})",
        };
    }
}
