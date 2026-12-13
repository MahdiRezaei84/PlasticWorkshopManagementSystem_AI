using System.Globalization;
using System.Text;

namespace Workshop.Web.Services
{
    // Shows numbers with thousands separators and Persian digits (PRD §11.8), e.g. 12500 → ۱۲٬۵۰۰.
    public static class PersianNumber
    {
        private const char PersianZero = '۰';
        private const char PersianThousandsSeparator = '٬';

        public static string Format(long value)
        {
            var latin = value.ToString("N0", CultureInfo.InvariantCulture);
            var result = new StringBuilder(latin.Length);

            foreach (var character in latin)
            {
                if (char.IsAsciiDigit(character))
                    result.Append((char)(PersianZero + (character - '0')));
                else if (character == ',')
                    result.Append(PersianThousandsSeparator);
                else
                    result.Append(character);
            }

            return result.ToString();
        }
    }
}
