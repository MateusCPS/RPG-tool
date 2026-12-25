using System;
using System.Collections.Generic;
using System.Globalization;

public static class SheetRules
{
    public const string DefaultName = "Sem nome";
    public const float DefaultSpeed = 9f;
    public const int DefaultHp = 10;

    public const int MaxNameLength = 60;
    public const int MaxLabelLength = 40;
    public const int MaxFormulaLength = 60;
    public const int MaxSectionLength = 4000;
    public const int MaxItems = 60;
    public const int MaxSections = 12;
    public const int MaxNumber = 9999;
    public const int MaxSize = 4;
    public const float MaxSpeed = 999f;

    public static CharacterSheet Clean(CharacterSheet sheet)
    {
        sheet.Kind = Enum.IsDefined(typeof(SheetKind), sheet.Kind) ? sheet.Kind : SheetKind.Character;
        sheet.Status = Enum.IsDefined(typeof(SheetStatus), sheet.Status) ? sheet.Status : SheetStatus.Active;
        sheet.SyncedToken = Cut(sheet.SyncedToken, MaxNameLength);
        sheet.Name = CleanName(sheet.Name);
        sheet.Adventure = Cut(sheet.Adventure, MaxNameLength);
        sheet.Size = Limit(sheet.Size, 1, MaxSize);
        sheet.Speed = sheet.Speed >= 0f && sheet.Speed <= MaxSpeed ? sheet.Speed : DefaultSpeed;
        sheet.MaxHp = Limit(sheet.MaxHp, 1, MaxNumber);
        sheet.Hp = Limit(sheet.Hp, 0, sheet.MaxHp);

        sheet.Resources = CleanList(sheet.Resources, MaxItems);
        foreach (SheetResource resource in sheet.Resources)
        {
            resource.Name = Cut(resource.Name, MaxLabelLength);
            resource.Max = Limit(resource.Max, 0, MaxNumber);
            resource.Current = Limit(resource.Current, 0, resource.Max > 0 ? resource.Max : MaxNumber);
        }

        sheet.Attributes = CleanList(sheet.Attributes, MaxItems);
        foreach (SheetAttribute attribute in sheet.Attributes)
        {
            attribute.Name = Cut(attribute.Name, MaxLabelLength);
            attribute.Value = Cut(attribute.Value, MaxLabelLength);
        }

        sheet.Rolls = CleanList(sheet.Rolls, MaxItems);
        foreach (SheetRoll roll in sheet.Rolls)
        {
            roll.Name = Cut(roll.Name, MaxLabelLength);
            roll.Formula = Cut(roll.Formula, MaxFormulaLength);
        }

        sheet.Sections = CleanList(sheet.Sections, MaxSections);
        foreach (SheetSection section in sheet.Sections)
        {
            section.Title = Cut(section.Title, MaxLabelLength);
            section.Text = Cut(section.Text, MaxSectionLength);
        }
        return sheet;
    }

    public static void RemoveEmpty(CharacterSheet sheet)
    {
        sheet.Resources.RemoveAll(resource => resource.Name.Length == 0 && resource.Current == 0 && resource.Max == 0);
        sheet.Attributes.RemoveAll(attribute => attribute.Name.Length == 0 && attribute.Value.Length == 0);
        sheet.Rolls.RemoveAll(roll => roll.Name.Length == 0 && roll.Formula.Length == 0);
        sheet.Sections.RemoveAll(section => section.Title.Length == 0 && section.Text.Length == 0);
    }

    public static string CleanName(string name)
    {
        string clean = Cut(name, MaxNameLength);
        return clean.Length > 0 ? clean : DefaultName;
    }

    public static bool TryReadChange(string text, int current, out int value)
    {
        string clean = (text ?? "").Trim();
        value = current;
        if (!int.TryParse(clean, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int number)) return false;

        bool relative = clean[0] == '+' || clean[0] == '-';
        value = relative ? current + Limit(number, -MaxNumber, MaxNumber) : number;
        return true;
    }

    public static int ReadNumber(string text, int fallback) =>
        int.TryParse((text ?? "").Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int number) ? number : fallback;

    public static float ReadDistance(string text, float fallback)
    {
        string clean = (text ?? "").Trim().Replace(',', '.');
        return float.TryParse(clean, NumberStyles.Float, CultureInfo.InvariantCulture, out float number) ? number : fallback;
    }

    static List<T> CleanList<T>(List<T> list, int max) where T : class
    {
        if (list == null) return new List<T>();
        list.RemoveAll(item => item == null);
        if (list.Count > max) list.RemoveRange(max, list.Count - max);
        return list;
    }

    static string Cut(string text, int max)
    {
        string clean = (text ?? "").Trim();
        return clean.Length > max ? clean.Substring(0, max).TrimEnd() : clean;
    }

    static int Limit(int value, int min, int max) => Math.Min(Math.Max(value, min), max);
}
