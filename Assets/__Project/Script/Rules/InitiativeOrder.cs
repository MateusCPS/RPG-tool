using System.Collections.Generic;

public class InitiativeOrder
{
    public readonly struct Slot
    {
        public readonly string Id;
        public readonly int Value;

        public Slot(string id, int value)
        {
            Id = id;
            Value = value;
        }
    }

    readonly List<Slot> slots = new List<Slot>();

    public int Count => slots.Count;
    public Slot this[int index] => slots[index];
    public string TurnId { get; private set; } = "";

    public bool Contains(string id) => IndexOf(id) >= 0;

    public void Set(string id, int value)
    {
        int old = IndexOf(id);
        if (old >= 0) slots.RemoveAt(old);

        int at = 0;
        while (at < slots.Count && slots[at].Value >= value) at++;
        slots.Insert(at, new Slot(id, value));
    }

    public void SetTurn(string id)
    {
        if (Contains(id)) TurnId = id;
    }

    public bool Next()
    {
        if (Count == 0) return false;

        int turn = IndexOf(TurnId);
        bool newRound = turn == Count - 1;
        TurnId = slots[newRound ? 0 : turn + 1].Id;
        return newRound;
    }

    public void Back()
    {
        int turn = IndexOf(TurnId);
        if (turn > 0) TurnId = slots[turn - 1].Id;
    }

    public bool Remove(string id)
    {
        int index = IndexOf(id);
        if (index < 0) return false;

        bool newRound = id == TurnId && Next();
        slots.RemoveAt(index);
        if (Count > 0) return newRound;

        TurnId = "";
        return false;
    }

    public void Clear()
    {
        slots.Clear();
        TurnId = "";
    }

    int IndexOf(string id)
    {
        for (int i = 0; i < slots.Count; i++)
            if (slots[i].Id == id) return i;
        return -1;
    }
}
