namespace _0_Framework.Application
{
    public static class TextNormalizer
    {
        private const char ArabicYeh = 'ي';
        private const char ArabicAlefMaksura = 'ى';
        private const char ArabicKaf = 'ك';
        private const char PersianYeh = 'ی';
        private const char PersianKeheh = 'ک';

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
    }
}
