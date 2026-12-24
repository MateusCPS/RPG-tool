using System;
using System.Collections.Generic;
using NUnit.Framework;

public class DiceRollTests
{
    static DiceRoll Roll(string text, params ushort[] values)
    {
        Assert.IsTrue(DiceFormula.TryParse(text, out DiceFormula formula));
        return new DiceRoll(formula, values);
    }

    [Test]
    public void Total_DieWithBonus_AddsBoth()
    {
        Assert.AreEqual(19, Roll("1d20+5", 14).Total);
    }

    [Test]
    public void Total_MinusNumber_CanBeNegative()
    {
        Assert.AreEqual(-3, Roll("1d4-5", 2).Total);
    }

    [Test]
    public void Total_MinusDice_SubtractsThem()
    {
        Assert.AreEqual(7, Roll("10-1d4", 3).Total);
    }

    [Test]
    public void Total_KeepHighest_IgnoresTheSmallest()
    {
        DiceRoll roll = Roll("4d6kh3", 5, 1, 6, 4);
        Assert.AreEqual(15, roll.Total);
        Assert.IsFalse(roll.IsKept(1));
        Assert.IsTrue(roll.IsKept(0));
    }

    [Test]
    public void Total_KeepLowest_IgnoresTheHighest()
    {
        DiceRoll roll = Roll("2d20kl1", 18, 7);
        Assert.AreEqual(7, roll.Total);
        Assert.IsFalse(roll.IsKept(0));
    }

    [Test]
    public void IsKept_TiedDice_KeepsExactlyTheAskedCount()
    {
        DiceRoll roll = Roll("3d6kh2", 4, 4, 4);
        Assert.AreEqual(8, roll.Total);
        Assert.IsTrue(roll.IsKept(0));
        Assert.IsTrue(roll.IsKept(1));
        Assert.IsFalse(roll.IsKept(2));
    }

    [Test]
    public void Total_SeveralGroups_EachKeepsItsOwn()
    {
        Assert.AreEqual(20 + 3 + 2, Roll("2d20kh1 + 2d4kl1 + 2", 9, 20, 4, 3).Total);
    }

    [Test]
    public void Throw_Formula_RollsEachDieWithItsSides()
    {
        DiceFormula.TryParse("2d6 + 1d20 + 3", out DiceFormula formula);
        var asked = new List<int>();
        ushort[] values = DiceRoll.Throw(formula, sides => { asked.Add(sides); return sides; });

        CollectionAssert.AreEqual(new[] { 6, 6, 20 }, asked);
        CollectionAssert.AreEqual(new ushort[] { 6, 6, 20 }, values);
    }

    [Test]
    public void Throw_ManyDice_StaysInRangeAndHitsEveryFace()
    {
        DiceFormula.TryParse("100d6", out DiceFormula formula);
        var random = new Random(7);
        var faces = new HashSet<int>();
        for (int i = 0; i < 20; i++)
            foreach (ushort value in DiceRoll.Throw(formula, sides => random.Next(1, sides + 1)))
            {
                Assert.IsTrue(value >= 1 && value <= 6);
                faces.Add(value);
            }
        Assert.AreEqual(6, faces.Count);
    }
}
