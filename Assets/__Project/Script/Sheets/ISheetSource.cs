public interface ISheetSource
{
    CharacterSheet Sheet { get; }
    void ShowPortrait(PortraitImage target);
    bool Save(CharacterSheet original, CharacterSheet edited, byte[] newPortrait);
}
