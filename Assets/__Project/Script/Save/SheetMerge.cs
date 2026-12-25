using System;
using System.Collections.Generic;
using System.Linq;

public static class SheetMerge
{
    public static CharacterSheet Merge(CharacterSheet original, CharacterSheet edited, CharacterSheet current)
    {
        CharacterSheet merged = SheetSerializer.Copy(current);
        merged.Name = Pick(original.Name, edited.Name, current.Name);
        merged.Kind = Pick(original.Kind, edited.Kind, current.Kind);
        merged.Adventure = Pick(original.Adventure, edited.Adventure, current.Adventure);
        merged.Status = Pick(original.Status, edited.Status, current.Status);
        merged.Size = Pick(original.Size, edited.Size, current.Size);
        merged.Speed = Pick(original.Speed, edited.Speed, current.Speed);
        merged.MaxHp = Pick(original.MaxHp, edited.MaxHp, current.MaxHp);
        merged.Hp = current.Hp + edited.Hp - original.Hp;

        merged.Resources = MergeList(original.Resources, edited.Resources, current.Resources, item => item.Name, (before, mine, now) => new SheetResource
        {
            Name = now.Name,
            Current = now.Current + mine.Current - before.Current,
            Max = Pick(before.Max, mine.Max, now.Max)
        });
        merged.Attributes = MergeList(original.Attributes, edited.Attributes, current.Attributes, item => item.Name, (before, mine, now) => new SheetAttribute
        {
            Name = now.Name,
            Value = Pick(before.Value, mine.Value, now.Value)
        });
        merged.Rolls = MergeList(original.Rolls, edited.Rolls, current.Rolls, item => item.Name, (before, mine, now) => new SheetRoll
        {
            Name = now.Name,
            Formula = Pick(before.Formula, mine.Formula, now.Formula)
        });
        merged.Sections = MergeList(original.Sections, edited.Sections, current.Sections, item => item.Title, (before, mine, now) => new SheetSection
        {
            Title = now.Title,
            Text = Pick(before.Text, mine.Text, now.Text)
        });
        return SheetRules.Clean(merged);
    }

    static T Pick<T>(T before, T mine, T now) => EqualityComparer<T>.Default.Equals(before, mine) ? now : mine;

    static List<T> MergeList<T>(List<T> original, List<T> edited, List<T> current, Func<T, string> nameOf, Func<T, T, T, T> merge) where T : class
    {
        List<string> before = KeysOf(original, nameOf);
        List<string> mine = KeysOf(edited, nameOf);
        List<string> now = KeysOf(current, nameOf);

        var result = new List<T>();
        foreach (string key in before.SequenceEqual(mine) ? now : mine)
        {
            T first = ItemOf(original, before, key);
            T changed = ItemOf(edited, mine, key);
            T latest = ItemOf(current, now, key);
            result.Add(first != null && changed != null && latest != null ? merge(first, changed, latest) : changed ?? latest);
        }
        return result;
    }

    static List<string> KeysOf<T>(List<T> items, Func<T, string> nameOf)
    {
        var keys = new List<string>();
        foreach (T item in items)
        {
            string name = nameOf(item);
            int repeated = keys.Count(key => key.StartsWith(name + "\n", StringComparison.Ordinal));
            keys.Add($"{name}\n{repeated}");
        }
        return keys;
    }

    static T ItemOf<T>(List<T> items, List<string> keys, string key) where T : class
    {
        int index = keys.IndexOf(key);
        return index >= 0 ? items[index] : null;
    }
}
