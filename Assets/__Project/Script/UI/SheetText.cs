public static class SheetText
{
    static readonly string[] Sizes = { "1x1 (Médio)", "2x2 (Grande)", "3x3 (Enorme)", "4x4 (Imenso)" };
    static readonly string[] Statuses = { "Ativo", "Aposentado", "Caído" };

    public static string KindOf(SheetKind kind) => kind == SheetKind.Character ? "Personagem" : "NPC ou monstro";

    public static string SizeOf(int size) => Sizes[size - 1];

    public static string StatusOf(SheetStatus status) => Statuses[(int)status];

    public static string ListInfo(CharacterSheet sheet)
    {
        if (sheet.Status != SheetStatus.Active) return StatusOf(sheet.Status);
        return sheet.Kind == SheetKind.Character
            ? $"Vida {sheet.Hp}/{sheet.MaxHp}"
            : $"Vida {sheet.MaxHp}, {SizeOf(sheet.Size)}";
    }

    public static string RollOf(CharacterSheet sheet, SheetRoll roll) =>
        roll.Name.Length > 0 ? $"{sheet.Name} · {roll.Name}: {roll.Formula}" : $"{sheet.Name}: {roll.Formula}";

    public static string HeaderInfo(CharacterSheet sheet, bool onTable)
    {
        string info = $"{SizeOf(sheet.Size)}, anda {sheet.Speed:0.#} m";
        if (onTable) info = $"Na mesa, {info}";
        if (sheet.Status != SheetStatus.Active) info += $", {StatusOf(sheet.Status)}";
        return sheet.Adventure.Length > 0 ? $"{info}\n{sheet.Adventure}" : info;
    }
}
