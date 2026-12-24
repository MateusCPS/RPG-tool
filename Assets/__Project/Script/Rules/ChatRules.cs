public static class ChatRules
{
    public const int MaxLength = 300;

    public static string Clean(string text)
    {
        string clean = (text ?? "").Replace('\r', ' ').Replace('\n', ' ').Trim();
        return clean.Length > MaxLength ? clean.Substring(0, MaxLength) : clean;
    }

    public static bool TryReadRoll(string text, out string label, out DiceFormula formula)
    {
        int colon = text.LastIndexOf(':');
        label = colon < 0 ? "" : text.Substring(0, colon).Trim();
        return DiceFormula.TryParse(text.Substring(colon + 1), out formula);
    }
}
