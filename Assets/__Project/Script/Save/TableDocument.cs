using System;
using System.Collections.Generic;

public class TableDocument
{
    public int Format = TableSerializer.CurrentFormat;
    public string Id = Guid.NewGuid().ToString();
    public int Version;
    public DateTime UpdatedAtUtc;
    public string Name = "Mesa sem Nome";
    public int MovementMode;
    public bool GridVisible = true;
    public bool CombatActive;
    public int Round;
    public List<InitiativeRecord> Initiative = new List<InitiativeRecord>();
    public string TurnId = "";
    public string ActiveMapId = "";
    public List<MapRecord> Maps = new List<MapRecord>(); 
}
