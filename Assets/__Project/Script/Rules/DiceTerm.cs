public readonly struct DiceTerm
{
    public readonly int Sign;
    public readonly int Count;
    public readonly int Sides;
    public readonly int Keep;
    public readonly bool KeepHighest;

    DiceTerm(int sign, int count, int sides, int keep, bool keepHighest)
    {
        Sign = sign;
        Count = count;
        Sides = sides;
        Keep = keep;
        KeepHighest = keepHighest;
    }

    public bool IsNumber => Sides == 0;

    public static DiceTerm Number(int sign, int value) => new DiceTerm(sign, value, 0, 0, true);

    public static DiceTerm Dice(int sign, int count, int sides, int keep, bool keepHighest) =>
        new DiceTerm(sign, count, sides, keep, keepHighest);
}
