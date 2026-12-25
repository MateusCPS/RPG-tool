public interface ISheetSource
{
    CharacterSheet Sheet { get; }
    bool CanUse { get; }
    bool CanChangeToken { get; }
    void ShowPortrait(PortraitImage target);
    bool Save(CharacterSheet original, CharacterSheet edited, byte[] newPortrait);
}
