using System.Globalization;
using System.Text;

namespace Workshop.Web.Services
{
    // Shows numbers with thousands separators and Persian digits (PRD §11.8), e.g. 12500 → ۱۲٬۵۰۰.
    public static class PersianNumber
    {
        private const char PersianZero = '۰';
        private const char PersianThousandsSeparator = '٬';
        private const char PersianDecimalSeparator = '٫';
        private const string WholeNumberFormat = "N0";
        private const string DecimalFormat = "#,0.##";

        public static string Format(long value)
        {
            return ToPersian(value.ToString(WholeNumberFormat, CultureInfo.InvariantCulture));
        }

        // A number that may have up to two decimals, e.g. a waste percent: 4.5 → ۴٫۵, 5 → ۵.
        public static string FormatDecimal(decimal value)
        {
            return ToPersian(value.ToString(DecimalFormat, CultureInfo.InvariantCulture));
        }

        private static string ToPersian(string latin)
        {
            var result = new StringBuilder(latin.Length);

            foreach (var character in latin)
            {
                if (char.IsAsciiDigit(character))
                    result.Append((char)(PersianZero + (character - '0')));
                else if (character == ',')
                    result.Append(PersianThousandsSeparator);
                else if (character == '.')
                    result.Append(PersianDecimalSeparator);
                else
                    result.Append(character);
            }

            return result.ToString();
        }
    }
}
