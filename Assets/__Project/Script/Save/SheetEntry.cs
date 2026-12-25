public class SheetEntry
{
    public string Id;
    public CharacterSheet Sheet;
    public byte[] Portrait;
    public bool FromBackup;
    public string Problem;

    public bool CanOpen => Problem == null;
}
