using System;

public readonly struct SheetStamp : IEquatable<SheetStamp>
{
    readonly DateTime updated;
    readonly int version;
    readonly int hp;

    public SheetStamp(CharacterSheet sheet)
    {
        updated = sheet.UpdatedAtUtc;
        version = sheet.Version;
        hp = sheet.Hp;
    }

    public bool Equals(SheetStamp other) => updated == other.updated && version == other.version && hp == other.hp;
}
