public class PlayerNameRules
{
    public static string Key(string name) => (name ?? "").Trim().ToUpperInvariant();
}
