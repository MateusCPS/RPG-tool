using System;
using System.Collections.Generic;

public class TokenRecord
{
    public string Id = Guid.NewGuid().ToString();
    public string Name = "Token";
    public float X;
    public float Z;
    public int Size = 1;
    public float Speed = 9f;
    public int Hp = 10;
    public int MaxHp = 10;
    public string ImageHash = "";
    public string OwnerName = "";
    public bool Hidden;
    public float MovedThisRound;
}
