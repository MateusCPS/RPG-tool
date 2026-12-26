
public static class PermissionRules
{
    public static bool CanMoveToken(TableRole role, string requesterId, string ownerId) =>
        role == TableRole.Master || (role == TableRole.Player && Owns(requesterId, ownerId));
    public static bool CanChangeHp(TableRole role, string requesterId, string ownerId) =>
        role == TableRole.Master || (role == TableRole.Player && Owns(requesterId, ownerId));
    
    public static bool CanManageTokens(TableRole role) => role == TableRole.Master;
    public static bool CanChangeTable(TableRole role) => role == TableRole.Master;
    public static bool CanSeeHiddenTokens(TableRole role) => role == TableRole.Master;
    public static bool CanRollDice(TableRole role) => role != TableRole.Spectator;
    public static bool CanRollInSecret(TableRole role) => role == TableRole.Master;

    public static bool CanSeeToken(TableRole role, bool hidden) =>
        !hidden || CanSeeHiddenTokens(role);

    public static bool CanSeeInitiative(TableRole role, bool hidden, bool hasOwner, bool seen) =>
        role == TableRole.Master || (CanSeeToken(role, hidden) && (hasOwner || seen));

    public static bool CanUseSheet(TableRole role, string requesterId, string ownerId, bool hidden, bool isCharacter) =>
        role == TableRole.Master ||
        (role == TableRole.Player && isCharacter && CanSeeToken(role, hidden) && Owns(requesterId, ownerId));

    static bool Owns(string requesterId, string ownerId) =>
        !string.IsNullOrEmpty(ownerId) && requesterId == ownerId;
}
