using System;
using System.Collections.Generic;

public class CharacterSheet
{
    public int Format = SheetSerializer.CurrentFormat;
    public string Id = Guid.NewGuid().ToString();
    public int Version;
    public DateTime UpdatedAtUtc;
    public string SyncedToken = "";
    public int SyncedVersion;
    public SheetKind Kind;
    public SheetStatus Status;
    public string Name = SheetRules.DefaultName;
    public string Adventure = "";
    public int Size = 1;
    public float Speed = SheetRules.DefaultSpeed;
    public int Hp = SheetRules.DefaultHp;
    public int MaxHp = SheetRules.DefaultHp;
    public List<SheetResource> Resources = new List<SheetResource>();
    public List<SheetAttribute> Attributes = new List<SheetAttribute>();
    public List<SheetRoll> Rolls = new List<SheetRoll>();
    public List<SheetSection> Sections = new List<SheetSection>();
}
