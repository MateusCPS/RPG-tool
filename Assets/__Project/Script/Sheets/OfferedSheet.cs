public class OfferedSheet : ISheetSource
{
    readonly SheetSync sync;
    readonly SheetOffer offer;

    public OfferedSheet(SheetSync sync, SheetOffer offer)
    {
        this.sync = sync;
        this.offer = offer;
    }

    public CharacterSheet Sheet
    {
        get
        {
            foreach (SheetOffer waiting in sync.Offers)
                if (waiting == offer) return offer.Sheet;
            return null;
        }
    }

    public bool CanUse => false;
    public bool CanChangeToken => false;

    public void ShowPortrait(PortraitImage target) => target.Show(offer.Sheet.Name, offer.Portrait);

    public bool Save(CharacterSheet original, CharacterSheet edited, byte[] newPortrait) => false;
}
