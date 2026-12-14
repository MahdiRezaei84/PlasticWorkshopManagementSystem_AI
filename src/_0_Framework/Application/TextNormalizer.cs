using System.Text;

namespace _0_Framework.Application
{
    public static class TextNormalizer
    {
        private const char ArabicYeh = 'ي';
        private const char ArabicAlefMaksura = 'ى';
        private const char ArabicKaf = 'ك';
        private const char PersianYeh = 'ی';
        private const char PersianKeheh = 'ک';
        private const char PersianZero = '۰';
        private const char ArabicZero = '٠';

        public static string Normalize(string text)
        {
            if (text == null)
                return null;

            return text
                .Replace(ArabicYeh, PersianYeh)
                .Replace(ArabicAlefMaksura, PersianYeh)
                .Replace(ArabicKaf, PersianKeheh)
                .Trim();
        }

        // Persian (۰-۹) and Arabic (٠-٩) digits become 0-9, e.g. for phone numbers typed on a Persian keyboard.
        public static string ToLatinDigits(string text)
        {
            if (text == null)
                return null;

            var builder = new StringBuilder(text.Length);

            foreach (var character in text)
            {
                if (character >= PersianZero && character <= PersianZero + 9)
                    builder.Append((char)('0' + (character - PersianZero)));
                else if (character >= ArabicZero && character <= ArabicZero + 9)
                    builder.Append((char)('0' + (character - ArabicZero)));
                else
                    builder.Append(character);
            }

            return builder.ToString();
        }
    }
}
