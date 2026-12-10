using System.Globalization;

namespace Content.Shared._NF.Bank;

public static class BankSystemExtensions
{
    public static string ToSpesoString(int amount, CultureInfo? culture = null)
    {
        culture ??= CultureInfo.CurrentCulture;
        var numberFormat = (NumberFormatInfo)culture.NumberFormat.Clone();
        numberFormat.CurrencySymbol = "$";
        numberFormat.CurrencyPositivePattern = 0;
        numberFormat.CurrencyNegativePattern = 1;
        return string.Format(numberFormat, "{0:C0}", amount);
    }
}
