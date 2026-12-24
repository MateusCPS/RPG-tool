using System;
using System.Collections.Generic;
using System.Text;

public class DiceFormula
{
    public const int MaxDice = 100;
    public const int MaxSides = 1000;
    public const int MaxNumber = 9999;

    readonly List<DiceTerm> terms = new List<DiceTerm>();

    public IReadOnlyList<DiceTerm> Terms => terms;
    public int DiceCount { get; private set; }

    public static bool TryParse(string text, out DiceFormula formula)
    {
        var read = new DiceFormula();
        formula = read.Read(text ?? "") ? read : null;
        return formula != null;
    }

    bool Read(string text)
    {
        int at = 0;
        int sign = 1;
        while (true)
        {
            SkipSpaces(text, ref at);
            if (!TryReadTerm(text, ref at, sign, out DiceTerm term)) return false;
            terms.Add(term);
            if (!term.IsNumber) DiceCount += term.Count;

            SkipSpaces(text, ref at);
            if (at == text.Length) return DiceCount > 0 && DiceCount <= MaxDice;

            char symbol = text[at++];
            if (symbol != '+' && symbol != '-') return false;
            sign = symbol == '+' ? 1 : -1;
        }
    }

    static bool TryReadTerm(string text, ref int at, int sign, out DiceTerm term)
    {
        bool hasNumber = TryReadNumber(text, ref at, out int count);
        if (!Accept(text, ref at, 'd'))
        {
            term = DiceTerm.Number(sign, count);
            return hasNumber && count <= MaxNumber;
        }

        term = default;
        if (!hasNumber) count = 1;
        if (!TryReadNumber(text, ref at, out int sides)) return false;

        int keep = count;
        bool keepHighest = true;
        if (Accept(text, ref at, 'k'))
        {
            if (Accept(text, ref at, 'l')) keepHighest = false;
            else Accept(text, ref at, 'h');
            if (!TryReadNumber(text, ref at, out keep)) keep = 1;
        }

        term = DiceTerm.Dice(sign, count, sides, keep, keepHighest);
        return sides > 1 && sides <= MaxSides && keep > 0 && keep <= count;
    }

    static bool TryReadNumber(string text, ref int at, out int value)
    {
        int start = at;
        value = 0;
        while (at < text.Length && text[at] >= '0' && text[at] <= '9')
            value = Math.Min(value * 10 + (text[at++] - '0'), MaxNumber + 1);
        return at > start;
    }

    static bool Accept(string text, ref int at, char letter)
    {
        if (at >= text.Length || char.ToLowerInvariant(text[at]) != letter) return false;
        at++;
        return true;
    }

    static void SkipSpaces(string text, ref int at)
    {
        while (at < text.Length && text[at] == ' ') at++;
    }

    public override string ToString()
    {
        var text = new StringBuilder();
        foreach (DiceTerm term in terms)
        {
            if (text.Length > 0) text.Append(term.Sign > 0 ? " + " : " - ");
            text.Append(term.Count);
            if (term.IsNumber) continue;

            text.Append('d').Append(term.Sides);
            if (term.Keep < term.Count) text.Append(term.KeepHighest ? "kh" : "kl").Append(term.Keep);
        }
        return text.ToString();
    }
}
