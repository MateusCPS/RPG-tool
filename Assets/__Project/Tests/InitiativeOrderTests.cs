using NUnit.Framework;

public class InitiativeOrderTests
{
    static InitiativeOrder Order(params int[] values)
    {
        var order = new InitiativeOrder();
        for (int i = 0; i < values.Length; i++) order.Set(((char)('a' + i)).ToString(), values[i]);
        return order;
    }

    static string Ids(InitiativeOrder order)
    {
        string ids = "";
        for (int i = 0; i < order.Count; i++) ids += order[i].Id;
        return ids;
    }

    [Test]
    public void Set_DifferentValues_SortsHighestFirst()
    {
        Assert.AreEqual("cab", Ids(Order(12, -1, 20)));
    }

    [Test]
    public void Set_SameValue_KeepsArrivalOrder()
    {
        Assert.AreEqual("dabc", Ids(Order(10, 10, 10, 11)));
    }

    [Test]
    public void Set_AlreadyInOrder_ChangesValueWithoutDuplicating()
    {
        InitiativeOrder order = Order(12, 8);
        order.Set("b", 15);
        Assert.AreEqual("ba", Ids(order));
        Assert.AreEqual(15, order[0].Value);
    }

    [Test]
    public void Set_SameValueAgain_MovesAfterTies()
    {
        InitiativeOrder order = Order(10, 10);
        order.Set("a", 10);
        Assert.AreEqual("ba", Ids(order));
    }

    [Test]
    public void Set_DuringTurn_KeepsWhoseTurnItIs()
    {
        InitiativeOrder order = Order(12, 8);
        order.Next();
        order.Set("c", 20);
        Assert.AreEqual("a", order.TurnId);
        order.Next();
        Assert.AreEqual("b", order.TurnId);
    }

    [Test]
    public void Next_FirstTime_StartsAtTheTopWithoutNewRound()
    {
        InitiativeOrder order = Order(12, 8);
        Assert.AreEqual("", order.TurnId);
        Assert.IsFalse(order.Next());
        Assert.AreEqual("a", order.TurnId);
    }

    [Test]
    public void Next_AfterLast_GoesToTheTopAndStartsNewRound()
    {
        InitiativeOrder order = Order(12, 8);
        order.Next();
        Assert.IsFalse(order.Next());
        Assert.IsTrue(order.Next());
        Assert.AreEqual("a", order.TurnId);
    }

    [Test]
    public void Next_OnlyOne_StartsNewRoundEveryTime()
    {
        InitiativeOrder order = Order(12);
        Assert.IsFalse(order.Next());
        Assert.IsTrue(order.Next());
        Assert.AreEqual("a", order.TurnId);
    }

    [Test]
    public void Next_Empty_DoesNothing()
    {
        var order = new InitiativeOrder();
        Assert.IsFalse(order.Next());
        Assert.AreEqual("", order.TurnId);
    }

    [Test]
    public void Back_StopsAtTheTopOfTheRound()
    {
        InitiativeOrder order = Order(12, 8);
        order.Next();
        order.Next();
        order.Back();
        Assert.AreEqual("a", order.TurnId);
        order.Back();
        Assert.AreEqual("a", order.TurnId);
    }

    [Test]
    public void Remove_OnItsTurn_PassesToTheNext()
    {
        InitiativeOrder order = Order(12, 8, 5);
        order.Next();
        order.Next();
        Assert.IsFalse(order.Remove("b"));
        Assert.AreEqual("c", order.TurnId);
        Assert.AreEqual("ac", Ids(order));
    }

    [Test]
    public void Remove_LastOnItsTurn_StartsNewRound()
    {
        InitiativeOrder order = Order(12, 8);
        order.Next();
        order.Next();
        Assert.IsTrue(order.Remove("b"));
        Assert.AreEqual("a", order.TurnId);
    }

    [Test]
    public void Remove_AnotherOne_KeepsTheTurn()
    {
        InitiativeOrder order = Order(12, 8, 5);
        order.Next();
        order.Next();
        Assert.IsFalse(order.Remove("a"));
        Assert.IsFalse(order.Remove("c"));
        Assert.IsFalse(order.Remove("x"));
        Assert.AreEqual("b", order.TurnId);
        Assert.AreEqual("b", Ids(order));
    }

    [Test]
    public void Remove_TheOnlyOne_LeavesNobodyOnTurn()
    {
        InitiativeOrder order = Order(12);
        order.Next();
        Assert.IsFalse(order.Remove("a"));
        Assert.AreEqual("", order.TurnId);
        Assert.AreEqual(0, order.Count);
    }

    [Test]
    public void SetTurn_OnlyAcceptsWhoIsInTheOrder()
    {
        InitiativeOrder order = Order(12, 8);
        order.SetTurn("b");
        order.SetTurn("x");
        Assert.AreEqual("b", order.TurnId);
    }

    [Test]
    public void Clear_ForgetsOrderAndTurn()
    {
        InitiativeOrder order = Order(12);
        order.Next();
        order.Clear();
        Assert.AreEqual(0, order.Count);
        Assert.AreEqual("", order.TurnId);
    }
}
