public static class SheetLink
{
    public static bool IsFollowing(CharacterSheet local, CharacterSheet table, string tokenId) =>
        IsUntouched(local, tokenId) && IsSameVersion(local, table);

    public static bool CanFollow(CharacterSheet local, CharacterSheet table, string tokenId) =>
        IsSameVersion(local, table) || (IsUntouched(local, tokenId) && table.Version >= local.Version);

    public static CharacterSheet Follow(CharacterSheet table, string tokenId)
    {
        CharacterSheet copy = SheetSerializer.Copy(table);
        copy.SyncedToken = tokenId;
        copy.SyncedVersion = copy.Version;
        return copy;
    }

    public static CharacterSheet Unlinked(CharacterSheet sheet)
    {
        CharacterSheet copy = SheetSerializer.Copy(sheet);
        copy.SyncedToken = "";
        copy.SyncedVersion = 0;
        return copy;
    }

    static bool IsUntouched(CharacterSheet local, string tokenId) =>
        local.SyncedToken == tokenId && local.SyncedVersion == local.Version;

    static bool IsSameVersion(CharacterSheet local, CharacterSheet table) =>
        local.Version == table.Version && local.UpdatedAtUtc == table.UpdatedAtUtc;
}
