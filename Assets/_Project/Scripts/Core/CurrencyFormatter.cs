using System;

namespace DoNumberi.Core
{
    /// <summary>
    /// Formats rupee amounts using Indian lakh/crore grouping (e.g. ₹1,00,000).
    /// </summary>
    public static class CurrencyFormatter
    {
        public static string FormatINR(long amount, bool includeSymbol = true)
        {
            string prefix = includeSymbol ? "₹ " : string.Empty;
            if (amount < 0)
            {
                return "-" + prefix + FormatIndianDigits(-amount);
            }
            return prefix + FormatIndianDigits(amount);
        }

        public static string FormatCompactINR(long amount)
        {
            long abs = Math.Abs(amount);
            string sign = amount < 0 ? "-" : string.Empty;
            if (abs >= 10000000L) return $"{sign}₹ {abs / 10000000.0:0.##} Cr";
            if (abs >= 100000L) return $"{sign}₹ {abs / 100000.0:0.##} L";
            return FormatINR(amount);
        }

        private static string FormatIndianDigits(long value)
        {
            string s = value.ToString();
            if (s.Length <= 3) return s;

            string lastThree = s.Substring(s.Length - 3);
            string rest = s.Substring(0, s.Length - 3);
            string grouped = string.Empty;

            while (rest.Length > 2)
            {
                grouped = "," + rest.Substring(rest.Length - 2) + grouped;
                rest = rest.Substring(0, rest.Length - 2);
            }

            return rest + grouped + "," + lastThree;
        }
    }
}
