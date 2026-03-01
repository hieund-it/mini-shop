using MiniShop.Application.Validators;
using Xunit;

namespace MiniShop.Tests.Validators;

public class ValidationHelpersTests
{
    [Theory]
    [InlineData("Normal text", true)]
    [InlineData("John Doe", true)]
    [InlineData("Product v2.0", true)]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("<script>alert('xss')</script>", false)]
    [InlineData("<img onerror=alert(1)>", false)]
    [InlineData("Name with <b>bold</b>", false)]
    [InlineData("<a href='http://evil.com'>click</a>", false)]
    [InlineData("<SCRIPT>alert(1)</SCRIPT>", false)]
    public void NotContainHtmlTags_ReturnsExpected(string? input, bool expected)
    {
        Assert.Equal(expected, ValidationHelpers.NotContainHtmlTags(input));
    }
}
