using System;

public class DiceRoll
{
    readonly ushort[] values;
    readonly bool[] kept;

    public DiceFormula Formula { get; }
    public int Total { get; }

    public DiceRoll(DiceFormula formula, ushort[] values)
    {
        Formula = formula;
        this.values = values;
        kept = new bool[values.Length];

        int first = 0;
        foreach (DiceTerm term in formula.Terms)
        {
            if (term.IsNumber)
            {
                Total += term.Sign * term.Count;
                continue;
            }

            MarkKept(term, first);
            for (int die = first; die < first + term.Count; die++)
                if (kept[die]) Total += term.Sign * values[die];
            first += term.Count;
        }
    }

    public int ValueAt(int die) => values[die];
    public bool IsKept(int die) => kept[die];

    public static ushort[] Throw(DiceFormula formula, Func<int, int> rollDie)
    {
        var values = new ushort[formula.DiceCount];
        int die = 0;
        foreach (DiceTerm term in formula.Terms)
        {
            if (term.IsNumber) continue;
            for (int i = 0; i < term.Count; i++) values[die++] = (ushort)rollDie(term.Sides);
        }
        return values;
    }

    void MarkKept(DiceTerm term, int first)
    {
        for (int marked = 0; marked < term.Keep; marked++)
        {
            int best = -1;
            for (int die = first; die < first + term.Count; die++)
                if (!kept[die] && (best < 0 || Beats(values[die], values[best], term.KeepHighest))) best = die;
            kept[best] = true;
        }
    }

    static bool Beats(int value, int other, bool highest) => highest ? value > other : value < other;
}
