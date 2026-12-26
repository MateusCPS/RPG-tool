using System;
using System.Collections.Generic;
using System.Globalization;

public static class CopyNames
{
    const int RoomForNumber = 5;

    public static List<string> Next(string name, int count, IEnumerable<string> taken)
    {
        int last = 0;
        foreach (string other in taken) last = Math.Max(last, NumberIn(other, name));

        var names = new List<string>();
        if (last == 0 && count == 1)
        {
            names.Add(name);
            return names;
        }

        string start = name.Length > SheetRules.MaxNameLength - RoomForNumber
            ? name.Substring(0, SheetRules.MaxNameLength - RoomForNumber).TrimEnd()
            : name;
        for (int i = 1; i <= count; i++) names.Add($"{start} {last + i}");
        return names;
    }

    public static string WithoutNumber(string name)
    {
        int space = name.LastIndexOf(' ');
        return space > 0 && IsNumber(name.Substring(space + 1), out _) ? name.Substring(0, space).TrimEnd() : name;
    }

    static int NumberIn(string other, string name)
    {
        if (string.Equals(other, name, StringComparison.OrdinalIgnoreCase)) return 1;
        if (!other.StartsWith(name + " ", StringComparison.OrdinalIgnoreCase)) return 0;
        return IsNumber(other.Substring(name.Length + 1), out int number) ? number : 0;
    }

    static bool IsNumber(string text, out int number) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number);
}
