using System.Globalization;
using System.Text;

namespace KaomojiSite.Services
{
    public static class SubmissionRules
    {
        public const int MinTextLength = 2;
        public const int MaxTextLength = 100;
        public const int MaxTags = 5;
        public const int MaxTagLength = 20;

        // Trim, collapse runs of whitespace into one space
        public static string NormalizeText(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return string.Empty;
            }

            var collapsed = string.Join(' ',
                input.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            return collapsed.Normalize(NormalizationForm.FormC);
        }

        // Takes already-normalized text. Returns an error message, or null if it's acceptable.
        public static string? ValidateText(string text)
        {
            if (text.Length < MinTextLength)
            {
                return "That looks too short to be a kaomoji.";
            }

            if (text.Length > MaxTextLength)
            {
                return $"Keep it under {MaxTextLength} characters.";
            }

            // Reject invisible or layout-changing characters (control characters,
            // zero-width and right-to-left override characters, private-use characters).
            // These can be used to scramble the page or hide content.
            foreach (var c in text)
            {
                var category = CharUnicodeInfo.GetUnicodeCategory(c);
                if (category is UnicodeCategory.Control
                    or UnicodeCategory.Format
                    or UnicodeCategory.PrivateUse)
                {
                    return "That contains characters that aren't allowed.";
                }
            }

            // Plain words like "hello" aren't kaomoji. Require a symbol or non-ASCII character.
            if (text.All(c => char.IsAsciiLetterOrDigit(c) || c == ' '))
            {
                return "A kaomoji needs some symbols, like (^_^).";
            }

            return null;
        }

        // "Cry, SAD cat!!" -> "cry,sad,cat". Letters and digits only,
        // lowercase, no duplicates, limited count and length.
        public static string NormalizeTags(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return string.Empty;
            }

            var tags = input
                .Split(new[] { ',', ' ' },
                    StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(t => new string(t.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant())
                .Where(t => t.Length > 0 && t.Length <= MaxTagLength)
                .Distinct()
                .Take(MaxTags);

            return string.Join(',', tags);
        }
    }
}
