public class LibrarySheet : ISheetSource
{
    readonly SheetService sheets;
    readonly string id;

    public LibrarySheet(SheetService sheets, string id)
    {
        this.sheets = sheets;
        this.id = id;
    }

    SheetEntry Entry => sheets.Find(id);

    public CharacterSheet Sheet => Entry?.Sheet;

    public void ShowPortrait(PortraitImage target) => target.Show(Sheet.Name, Entry.Portrait);

    public bool Save(CharacterSheet original, CharacterSheet edited, byte[] newPortrait) =>
        sheets.Save(Entry, edited, newPortrait ?? Entry.Portrait);
}
