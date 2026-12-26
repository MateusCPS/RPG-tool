public static class TokenSheet
{
    public static CharacterSheet FromToken(TokenData data)
    {
        var sheet = new CharacterSheet { Kind = string.IsNullOrEmpty(data.ownerId) ? SheetKind.Creature : SheetKind.Character };
        ReadToken(data, sheet);
        return SheetRules.Clean(sheet);
    }

    public static CharacterSheet Read(TokenData data)
    {
        if (data.sheet != null) ReadToken(data, data.sheet);
        return data.sheet;
    }

    public static void Write(TokenData data, CharacterSheet sheet)
    {
        data.sheet = sheet;
        data.displayName = sheet.Name;
        data.size = sheet.Size;
        data.speed = sheet.Speed;
        data.hp = sheet.Hp;
        data.maxHp = sheet.MaxHp;
    }

    static void ReadToken(TokenData data, CharacterSheet sheet)
    {
        sheet.Name = data.displayName;
        sheet.Size = data.size;
        sheet.Speed = data.speed;
        sheet.Hp = data.hp;
        sheet.MaxHp = data.maxHp;
    }
}
