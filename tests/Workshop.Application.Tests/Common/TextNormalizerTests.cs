using _0_Framework.Application;

namespace Workshop.Application.Tests.Common
{
    public class TextNormalizerTests
    {
        [Fact]
        public void Normalize_ArabicYehAndKaf_BecomePersian()
        {
            // "علي كريمي" with Arabic Yeh (U+064A) and Kaf (U+0643)
            var result = TextNormalizer.Normalize("\u0639\u0644\u064A \u0643\u0631\u064A\u0645\u064A");

            Assert.Equal("\u0639\u0644\u06CC \u06A9\u0631\u06CC\u0645\u06CC", result);
        }

        [Fact]
        public void Normalize_ArabicAlefMaksura_BecomesPersianYeh()
        {
            Assert.Equal("\u0645\u0648\u0633\u06CC", TextNormalizer.Normalize("\u0645\u0648\u0633\u0649"));
        }

        [Fact]
        public void Normalize_TrimsSurroundingWhiteSpace()
        {
            Assert.Equal("\u06A9\u0627\u0644\u0627", TextNormalizer.Normalize("  \u0643\u0627\u0644\u0627 \t"));
        }

        [Fact]
        public void Normalize_PersianText_IsUnchanged()
        {
            const string persian = "\u06A9\u0627\u0631\u06AF\u0627\u0647";

            Assert.Equal(persian, TextNormalizer.Normalize(persian));
        }

        [Fact]
        public void Normalize_Null_ReturnsNull()
        {
            Assert.Null(TextNormalizer.Normalize(null));
        }
    }
}
