public class TableSheet : ISheetSource
{
    readonly TokenManager tokens;
    readonly string tokenId;

    public TableSheet(TokenManager tokens, string tokenId)
    {
        this.tokens = tokens;
        this.tokenId = tokenId;
    }

    TokenView Token => tokens.Find(tokenId);

    public bool IsFrom(TokenView token) => token.Data.id == tokenId;

    public CharacterSheet Sheet => tokens.SheetOf(Token);
    public bool IsHidden => Token.Data.hidden;
    public byte[] Portrait => tokens.PortraitOf(Token);

    public void ShowPortrait(PortraitImage target) => target.Show(Sheet.Name, Token.Image);

    public bool Save(CharacterSheet original, CharacterSheet edited, byte[] newPortrait)
    {
        tokens.ChangeSheet(Token, original, edited, newPortrait);
        return true;
    }
}
