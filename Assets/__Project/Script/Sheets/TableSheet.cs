public class TableSheet : ISheetSource
{
    const int PortraitSize = 512;

    readonly SheetSync sync;
    readonly SheetService sheets;
    readonly TokenManager tokens;

    public TableSheet(SheetSync sync, SheetService sheets, TokenManager tokens, string tokenId)
    {
        this.sync = sync;
        this.sheets = sheets;
        this.tokens = tokens;
        TokenId = tokenId;
    }

    public string TokenId { get; }

    TokenView Token => tokens.Find(TokenId);

    public CharacterSheet Sheet => sync.SheetOf(TokenId);
    public bool CanUse => true;
    public bool CanChangeToken => tokens.CanManageTokens;
    public bool IsFrom(TokenView token) => token.Data.id == TokenId;
    public bool IsHidden => Token != null && Token.Data.hidden;

    public void ShowPortrait(PortraitImage target)
    {
        TokenView token = Token;
        if (token != null && token.Image != null) target.Show(Sheet.Name, token.Image);
        else target.Show(Sheet.Name, sheets.Find(Sheet.Id)?.Portrait);
    }

    public byte[] CopyPortrait()
    {
        TokenView token = Token;
        if (token == null) return null;
        return tokens.PortraitOf(token) ?? (token.Image != null ? ImageLoader.EncodePng(token.Image, PortraitSize) : null);
    }

    public bool Save(CharacterSheet original, CharacterSheet edited, byte[] newPortrait) =>
        sync.Save(TokenId, original, edited, newPortrait);
}
