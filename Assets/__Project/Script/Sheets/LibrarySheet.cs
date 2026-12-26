public class LibrarySheet : ISheetSource
{
    readonly SheetService sheets;

    public LibrarySheet(SheetService sheets, string id)
    {
        this.sheets = sheets;
        Id = id;
    }

    public string Id { get; }

    SheetEntry Entry => sheets.Find(Id);

    public CharacterSheet Sheet => Entry?.Sheet;
    public bool CanUse => true;
    public bool CanChangeToken => true;

    public void ShowPortrait(PortraitImage target) => target.Show(Sheet.Name, Entry.Portrait);

    public bool Save(CharacterSheet original, CharacterSheet edited, byte[] newPortrait) =>
        sheets.Save(Entry, edited, newPortrait ?? Entry.Portrait);
}
