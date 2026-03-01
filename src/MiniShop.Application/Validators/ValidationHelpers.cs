using System.Text.RegularExpressions;

namespace MiniShop.Application.Validators;

public static class ValidationHelpers
{
    // Matches any HTML/XML tag — rejects <script>, <img>, <a href=...>, etc.
    private static readonly Regex HtmlTagRegex =
        new("<[^>]*>", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>Returns true when value contains no HTML tags (null/empty is considered safe).</summary>
    public static bool NotContainHtmlTags(string? value)
        => string.IsNullOrEmpty(value) || !HtmlTagRegex.IsMatch(value);
}
