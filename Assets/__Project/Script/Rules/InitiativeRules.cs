using System;
using System.Globalization;

public static class InitiativeRules
{
    public const int MaxValue = 999;
    const string DefaultRoll = "1d20";

    public static bool TryRead(string text, out int value, out DiceFormula formula)
    {
        string clean = (text ?? "").Trim();
        formula = null;
        if (int.TryParse(clean, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value))
            return value == Limit(value);

        return DiceFormula.TryParse(clean.Length > 0 ? clean : DefaultRoll, out formula);
    }

    public static int Limit(int value) => Math.Min(Math.Max(value, -MaxValue), MaxValue);
}
