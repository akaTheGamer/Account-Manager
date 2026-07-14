namespace AccountManager.Tests;

public sealed class ThemeContrastTests
{
    [Theory]
    [InlineData("#18212F", "#F5F7FB")]
    [InlineData("#18212F", "#FFFFFF")]
    [InlineData("#18212F", "#EEF2F7")]
    [InlineData("#667085", "#FFFFFF")]
    [InlineData("#F2F4F7", "#11151D")]
    [InlineData("#F2F4F7", "#1A202B")]
    [InlineData("#F2F4F7", "#242C39")]
    [InlineData("#A8B1C0", "#1A202B")]
    [InlineData("#FFFFFF", "#356AE6")]
    public void TextAndSurfaceColorsMeetNormalTextContrast(string foreground, string background)
    {
        Assert.True(ContrastRatio(foreground, background) >= 4.5,
            $"{foreground} on {background} does not meet the WCAG AA 4.5:1 contrast threshold.");
    }

    private static double ContrastRatio(string first, string second)
    {
        var a = Luminance(first);
        var b = Luminance(second);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static double Luminance(string hex)
    {
        var channels = new[] { hex[1..3], hex[3..5], hex[5..7] }
            .Select(value => Convert.ToInt32(value, 16) / 255d)
            .Select(value => value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4))
            .ToArray();
        return 0.2126 * channels[0] + 0.7152 * channels[1] + 0.0722 * channels[2];
    }
}
