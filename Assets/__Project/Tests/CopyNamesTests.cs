using NUnit.Framework;

public class CopyNamesTests
{
    [TestCase("Goblin", 1, "", "Goblin")]
    [TestCase("Goblin", 3, "", "Goblin 1,Goblin 2,Goblin 3")]
    [TestCase("Goblin", 1, "Goblin", "Goblin 2")]
    [TestCase("Goblin", 2, "Goblin 1,Goblin 7,Orc", "Goblin 8,Goblin 9")]
    [TestCase("Goblin", 1, "goblin 3", "Goblin 4")]
    [TestCase("Goblin", 1, "Goblin Rei,Goblins 4", "Goblin")]
    public void Next_NamesOnTheTable_ContinuesTheCount(string name, int count, string taken, string expected) =>
        Assert.AreEqual(expected, string.Join(",", CopyNames.Next(name, count, taken.Split(','))));

    [Test]
    public void Next_LongName_KeepsRoomForTheNumber()
    {
        string name = new string('a', SheetRules.MaxNameLength);
        foreach (string copy in CopyNames.Next(name, 20, new string[0]))
            Assert.AreEqual(copy, SheetRules.CleanName(copy));
    }

    [TestCase("Goblin 12", "Goblin")]
    [TestCase("Goblin", "Goblin")]
    [TestCase("Goblin chefe", "Goblin chefe")]
    [TestCase("12", "12")]
    [TestCase("Goblin -2", "Goblin -2")]
    public void WithoutNumber_LastWordNumber_IsRemoved(string name, string expected) =>
        Assert.AreEqual(expected, CopyNames.WithoutNumber(name));
}
