using System;
using System.Collections.Generic;
using System.Text;
using KaomojiSite.Services;

namespace KaomojiSite.Tests
{
    public class SubmissionRulesTests
    {
        [Theory]
        [InlineData("  (^_^)  ", "(^_^)")]
        [InlineData("(^_^)\n   (^_^)", "(^_^) (^_^)")]
        public void NormalizeText_trims_and_collapses_whitespace(string input, string expected)
        => Assert.Equal(expected, SubmissionRules.NormalizeText(input));

        [Theory]
        [InlineData("(^_^)")]
        [InlineData("\\(^o^)/")]
        [InlineData("(>_<)")]
        [InlineData("ʕ•ᴥ•ʔ")]
        public void ValidateText_accepts_real_kaomoji(string text)
            => Assert.Null(SubmissionRules.ValidateText(text));

        [Theory]
        [InlineData("^")]                 // too short
        [InlineData("hello world")]       // plain words, no symbols
        [InlineData("(^_^)\u202E")]       // right-to-left override character
        [InlineData("(^_^)\u0007")]       // control character
        public void ValidateText_rejects_bad_input(string text)
            => Assert.NotNull(SubmissionRules.ValidateText(text));

        [Fact]
        public void ValidateText_rejects_text_that_is_too_long()
            => Assert.NotNull(SubmissionRules.ValidateText(new string('(', 101)));

        [Fact]
        public void NormalizeTags_lowercases_removes_symbols_and_dedupes()
            => Assert.Equal("cry,sad,cat", SubmissionRules.NormalizeTags(" Cry, SAD ,cry cat!!"));

        [Fact]
        public void NormalizeTags_limits_the_number_of_tags()
            => Assert.Equal("a,b,c,d,e", SubmissionRules.NormalizeTags("a,b,c,d,e,f,g"));

        [Fact]
        public void NormalizeTags_handles_empty_input()
            => Assert.Equal(string.Empty, SubmissionRules.NormalizeTags("  "));
    }
}
