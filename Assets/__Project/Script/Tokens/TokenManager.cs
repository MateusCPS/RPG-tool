using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;


public partial class TokenManager : MonoBehaviour, INetworkPrefabInstanceHandler
{
    [SerializeField] TablePointer pointer;
    [SerializeField] TableGrid grid;
    [SerializeField] TokenView tokenPrefab;
    [SerializeField] MapBoard map;
    [SerializeField] NetworkManager network;

    [Header("Tokens de teste")]
    [SerializeField] Texture2D[] testImages;
    [SerializeField] float dragSendInterval = 0.05f;
    [SerializeField] ImageService images;
    [SerializeField] PlayerRoster roster;
    [SerializeField] SessionService session;
    [SerializeField] TokenVisibility visibility;

    readonly List<TokenView> tokens = new List<TokenView>();
    SceneInPlay away;
    IMovementRule rule;
    TokenView dragged;
    Vector3 grabOffset;
    Vector3 dragStart;
    Vector3 lastSentDrag;
    float nextDragSend;
    TokenView turning;
    bool turningWithRight;
    float turnFacing;
    bool combatActive;
    int round;

    struct MoveRecord
    {
        public TokenView Token;
        public Vector3 From;
        public float Distance;
        public string MoverId;
        public float FromFacing;
        public int Group;
    }

    readonly List<MoveRecord> moveHistory = new List<MoveRecord>();
    readonly List<TokenView> lastMoved = new List<TokenView>();
    int moveGroup;
    public bool CombatActive => combatActive;
    public int Round => round;
    public bool IsDragging => dragged != null;
    public bool TableInputEnabled { get; set; } = true;
    public TokenView Dragged => dragged;
    public Vector3 DragStart => dragStart;
    public IMovementRule Rule => rule;
    public IReadOnlyList<TokenView> Tokens => tokens;
    public SceneInPlay Away => away;

    bool IsClientOnly => network.IsListening && !network.IsServer;

    public event Action ModeChanged;
    public event Action PermissionsChanged;
    public event Action CombatChanged;
    public event Action<TokenView> TokenChanged;
    public event Action TokenListChanged;
    public event Action<TokenView, MoveRejection> MoveRejected;
    public bool CanManageTokens => !IsClientOnly;

    static readonly Plane TablePlane = new Plane(Vector3.up, Vector3.zero);

    public enum MovementMode { Grip = 0, Free = 1 }
    public MovementMode Mode => mode; 

    [Header("Modo de movimento")]
    [SerializeField] MovementMode mode = MovementMode.Grip;

    void OnEnable()
    {
        if (map != null) map.MapChanged += OnMapChanged;
        network.OnServerStarted += OnServerStarted;
        network.OnClientStarted += OnClientStarted;
        network.OnClientStopped += OnClientStopped;
        roster.OwnerReturned += OnOwnerReturned;
    }

    void OnDisable()
    {
        if (map != null) map.MapChanged -= OnMapChanged;
        network.OnServerStarted -= OnServerStarted;
        network.OnClientStarted -= OnClientStarted;
        network.OnClientStopped -= OnClientStopped;
        roster.OwnerReturned -= OnOwnerReturned;
    }

    // Com um mapa novo, reaplica a regra para encaixar e prender os tokens na grade nova.
    void OnMapChanged()
    {
        if (rule != null) SetMode(mode);
    }

    IEnumerator Start()
    {
        network.PrefabHandler.AddHandler(tokenPrefab.gameObject, this);
        SetMode(mode);

        yield return null;

        for (int i = 0; i < testImages.Length; i++)
        {
            var data = new TokenData { displayName = testImages[i].name };
            data.Position = grid.CellToWorldCenter(new Vector2Int(2 + i * 2, 2));
            Spawn(data, testImages[i]);
        }
    }

    void OnDestroy()
    {
        if (network != null) network.PrefabHandler.RemoveHandler(tokenPrefab.gameObject);
    }

    // ownsTexture = true quando a imagem foi carregada só para este token
    // (assim o token libera a memória ao ser apagado). As imagens de teste são da Unity: false.
    public TokenView Spawn(TokenData data, Texture2D image, bool ownsTexture = false, byte[] imageBytes = null)
    {
        if (IsClientOnly) return null;

        if(imageBytes!= null) data.imageHash = images.Register(imageBytes);
        data.Position = rule.Snap(data.Position, data.size);
        TokenView view = Instantiate(tokenPrefab, transform);
        view.Init(data, image, grid.CellSize, ownsTexture);
        tokens.Add(view);
        TokenListChanged?.Invoke();
        if (network.IsServer) SpawnOnNetwork(view);
        return view;
    }

    // Cria o token no ponto da mesa que está no centro da tela, e já seleciona.
    public TokenView SpawnAtScreenCenter(TokenData data, Texture2D image, bool ownsTexture, byte[] imageBytes = null)
    {
        if (IsClientOnly) return null;
        
        Camera cam = Camera.main;
        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (TablePlane.Raycast(ray, out float distance))
            data.Position = ray.GetPoint(distance);

        TokenView view = Spawn(data, image, ownsTexture, imageBytes);
        Select(view);
        return view;
    }

    public void Delete(TokenView token)
    {
        if (token == null || token.IsMark || token == dragged || followers.Contains(token) || IsClientOnly) return; // não apaga o token que está sendo arrastado

        if (token.Network.IsSpawned)
        {
            token.Network.NetworkObject.Despawn();
            return;
        }

        Forget(token);
        Destroy(token.gameObject);
    }

    public void ClearAll()
    {
        if (IsClientOnly) return;
        dragged = null;
        followers.Clear();
        CancelBox();
        for (int i = tokens.Count - 1; i >= 0; i--) Delete(tokens[i]);
    }

    public void SendGroupAway(SceneVision vision)
    {
        if (IsClientOnly || away != null) return;

        CancelLocalActions();
        away = new SceneInPlay(new GridArea(grid), vision);
        away.Rule = CreateRule(away.Area);
        foreach (TokenView token in tokens)
        {
            token.SetShown(false);
            away.Tokens.Add(token);
        }
        tokens.Clear();
        TokenListChanged?.Invoke();
    }

    public void BringGroupBack()
    {
        if (away == null) return;

        ClearMarks();
        foreach (TokenView token in away.Tokens)
        {
            token.SetShown(true);
            tokens.Add(token);
        }
        away = null;
        TokenListChanged?.Invoke();
    }

    public void ClearAway()
    {
        if (IsClientOnly || away == null) return;
        ClearMarks();
        for (int i = away.Tokens.Count - 1; i >= 0; i--) Delete(away.Tokens[i]);
        away = null;
        TokenListChanged?.Invoke();
    }

    void CancelLocalActions()
    {
        CancelBox();
        EndFollowers();
        if (dragged != null)
        {
            dragged.EndFacingPreview();
            dragged.SetDragging(false);
            dragged = null;
        }
        if (turning != null)
        {
            turning.EndFacingPreview();
            turning = null;
        }
        lastMoved.Clear();
        Select(null);
    }

    IMovementRule RuleOf(TokenView token) => away != null && away.Tokens.Contains(token) ? away.Rule : rule;

    IMovementRule CreateRule(IGridArea area)
    {
        if (mode == MovementMode.Grip) return new GridMovementRule(area);
        return new FreeMovementRule(area);
    }

    List<TokenView> AllTokens()
    {
        var all = new List<TokenView>(tokens);
        if (away != null) all.AddRange(away.Tokens);
        return all;
    }

    public void SetMode(MovementMode newMode)
    {
        mode = newMode;
        rule = CreateRule(grid);
        if (away != null) away.Rule = CreateRule(away.Area);

        foreach (TokenView token in AllTokens())
        {
            if (!IsClientOnly) token.Data.Position = RuleOf(token).Snap(token.Data.Position, token.Data.size);
            token.Refresh();
            if (network.IsServer && token.Network.IsSpawned)
                token.Network.Publish(TokenState.From(token.Data));
        }
        SnapMarks();
        TokenListChanged?.Invoke();
        ModeChanged?.Invoke();
    }

    public void SetCombat(bool active)
    {
        if (IsClientOnly) return;
        combatActive = active;
        round = active ? 1 : 0;
        ResetMovement();
        CombatChanged?.Invoke();
    }

    public void NewRound()
    {
        if (IsClientOnly || !combatActive) return;
        round++;
        ResetMovement();
        CombatChanged?.Invoke();
    }

    public void ApplyCombat(bool active, int newRound)
    {
        if (combatActive == active && round == newRound) return;
        combatActive = active;
        round = newRound;
        CombatChanged?.Invoke();
    }

    void ResetMovement()
    {
        moveHistory.Clear();
        foreach (TokenView token in AllTokens())
        {
            token.Data.movedThisRound = 0f;
            if (network.IsServer && token.Network.IsSpawned)
                token.Network.Publish(TokenState.From(token.Data));
        }
    }

    void AddMovement(TokenView token, Vector3 from, float distance, string moverId)
    {
        if (!combatActive || distance <= 0f) return;
        token.Data.movedThisRound += distance;
        moveHistory.Add(new MoveRecord { Token = token, From = from, Distance = distance, MoverId = moverId, FromFacing = token.Data.facing, Group = moveGroup });
    }

    bool CanTravel(ulong clientId, TokenData data, float distance) =>
        CombatRules.CanMove(combatActive, RoleOf(clientId), data.movedThisRound, distance, data.speed);

    public void ChangeHp(TokenView token, int delta)
    {
        if (token == null || token.IsMark || delta == 0) return;

        if (IsClientOnly)
        {
            token.Network.RequestHpChange(delta);
            return;
        }

        ApplyHpChange(token, delta);
    }

    public void SetOwner(TokenView token, string ownerId)
    {
        if (token == null || token.IsMark || !CanManageTokens) return;

        token.Data.ownerId = ownerId ?? "";
        if (token.Network.IsSpawned) token.Network.Publish(TokenState.From(token.Data));
        TokenChanged?.Invoke(token);
    }

    void OnOwnerReturned(string previousId, string newId)
    {
        foreach (TokenView token in AllTokens())
            if (token.Data.ownerId == previousId)
                SetOwner(token, newId);
        
        for (int i = 0; i < moveHistory.Count; i++)
        {
            MoveRecord record = moveHistory[i];
            if (record.MoverId == previousId)
            {
                record.MoverId = newId;
                moveHistory[i] = record;
            }
        }
    }

    public void SetHidden(TokenView token, bool hidden)
    {
        if (token == null || token.IsMark || !CanManageTokens || token.Data.hidden == hidden) return;

        token.Data.hidden = hidden;
        token.Refresh();
        TokenChanged?.Invoke(token);
    }

    public void SetVision(TokenView token, float near, float angle, float range)
    {
        if (token == null || token.IsMark || !CanManageTokens) return;

        near = TokenVision.ClampDistance(near);
        angle = TokenVision.ClampAngle(angle);
        range = TokenVision.ClampDistance(range);

        TokenData data = token.Data;
        if (data.visionNear == near && data.visionAngle == angle && data.visionRange == range) return;

        data.visionNear = near;
        data.visionAngle = angle;
        data.visionRange = range;
        if (token.Network.IsSpawned) token.Network.Publish(TokenState.From(data));
        TokenChanged?.Invoke(token);
    }

    void ApplyHpChange(TokenView token, int delta)
    {
        TokenData data = token.Data;
        data.hp = Mathf.Clamp(data.hp + delta, 0, data.maxHp);
        token.Refresh();
        if (token.Network.IsSpawned) token.Network.Publish(TokenState.From(data));
        TokenChanged?.Invoke(token);
    }

    void OnHpChangeRequested(NetworkToken net, int delta, ulong sender)
    {
        if(!CanChangeHp(sender, net.View.Data)) return;
        ApplyHpChange(net.View, delta);
    }

    void OnDragPreviewRequested(NetworkToken net, Vector3 point, ulong sender)
    {
        if (!CanMove(sender, net.View.Data)) return;
        net.RelayDragPreview(point);
    }

    void OnValidate()
    {
        if (Application.isPlaying && tokens != null)
            SetMode(mode);
    }


    public bool IsTokenAt(Vector3 worldPoint) => FindTokenAt(worldPoint) != null;

    TokenView FindTokenAt(Vector3 worldPoint)
    {
        for (int i = marks.Count - 1; i >= 0; i--)
            if (marks[i].Contains(worldPoint)) return marks[i];
        for (int i = tokens.Count - 1; i >= 0; i--)
            if (tokens[i].Contains(worldPoint)) return tokens[i];
        return null;
    }

    void LateUpdate()
    {
        HandleDeleteKey();
        HandleUndoKey();

        Pointer device = Pointer.current;
        if (device == null || rule == null) return;

        if (turning != null)
        {
            UpdateTurn(device);
            return;
        }

        // O clique na mesa (fora da interface) seleciona o token embaixo, ou limpa a seleção.
        if (TableInputEnabled && device.press.wasPressedThisFrame && pointer.HasPoint && !IsPointerOverUI())
            PressOnTable(pointer.WorldPoint);

        if (TableInputEnabled && dragged == null && turning == null && !boxing && RightPressedThisFrame() && pointer.HasPoint && !IsPointerOverUI())
            RightPressOnTable(pointer.WorldPoint);

        if (boxing)
        {
            UpdateBox(device);
            return;
        }

        if (dragged == null) return;

        if (device.press.isPressed)
        {
            if (pointer.HasPoint)
            {
                dragged.MoveVisual(pointer.WorldPoint + grabOffset);
                Vector3 now = dragged.transform.position;
                dragged.PreviewFacing(TokenFacing.Toward(dragStart.x, dragStart.z, now.x, now.z, dragged.Data.facing));
                MoveFollowers();
                SendDragPreview();
            }
        }
        else
        {
            EndDrag();
        }
    }

    // O clique é em cima de um botão ou painel?
    static bool IsPointerOverUI() =>
        EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

    void RightPressOnTable(Vector3 point)
    {
        TokenView found = FindTokenAt(point);
        if (found == null || !CanDragLocally(found.Data)) return;
        Select(found);
        BeginTurn(found, true);
    }

    static bool RightPressedThisFrame() => Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;

    void BeginTurn(TokenView token, bool withRight)
    {
        turning = token;
        turningWithRight = withRight;
        turnFacing = token.Data.facing;
    }

    void UpdateTurn(Pointer device)
    {
        bool held = turningWithRight ? Mouse.current != null && Mouse.current.rightButton.isPressed : device.press.isPressed;
        if (!held)
        {
            EndTurn();
            return;
        }
        if (!pointer.HasPoint) return;

        Vector3 center = turning.Data.Position;
        Vector3 point = pointer.WorldPoint;
        turnFacing = TokenFacing.Toward(center.x, center.z, point.x, point.z, turnFacing);
        turning.PreviewFacing(turnFacing);
    }

    void EndTurn()
    {
        TokenView token = turning;
        turning = null;
        bool changed = token.Data.facing != turnFacing;
        token.Data.facing = turnFacing;
        token.EndFacingPreview();
        if (!changed) return;

        if (IsClientOnly)
        {
            token.Network.RequestFace(turnFacing);
            return;
        }

        if (OnNetwork(token)) token.Network.Publish(TokenState.From(token.Data));
        TokenChanged?.Invoke(token);
    }

    void OnFaceRequested(NetworkToken net, float degrees, ulong sender)
    {
        if (!CanMove(sender, net.View.Data))
        {
            net.RejectMove(sender, MoveRejection.NotAllowed);
            return;
        }

        TokenView view = net.View;
        view.Data.facing = TokenFacing.Normalize(degrees);
        view.Refresh();
        net.Publish(TokenState.From(view.Data));
        TokenChanged?.Invoke(view);
    }

    // A tecla Delete apaga o token selecionado.
    void HandleDeleteKey()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.deleteKey.wasPressedThisFrame || IsTyping()) return;
        DeletePressed?.Invoke();
    }

    void HandleUndoKey()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.zKey.wasPressedThisFrame || !keyboard.ctrlKey.isPressed || IsTyping()) return;
        if (!TableInputEnabled) return;
        UndoLastMove();
    }

    static bool IsTyping()
    {
        GameObject focused = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        return focused != null && focused.GetComponent<TMP_InputField>() != null;
    }

    void BeginDrag(TokenView token, Vector3 point)
    {
        dragged = token;
        dragStart = dragged.Data.Position;
        grabOffset = dragged.transform.position - point;
        grabOffset.y = 0f;
        dragged.SetDragging(true);
        BeginFollowers(token);
    }

    void EndDrag()
    {
        if (followers.Count > 0)
        {
            EndGroupDrag();
            return;
        }

        lastMoved.Clear();
        Vector3 dropped = dragged.transform.position;
        Vector3 snapped = rule.Snap(dropped, dragged.Data.size);

        if (IsClientOnly)
        {
            dragged.Data.facing = TokenFacing.Toward(dragStart.x, dragStart.z, snapped.x, snapped.z, dragged.Data.facing);
            dragged.Data.Position = snapped;
            dragged.Network.RequestMove(snapped);
            lastMoved.Add(dragged);
        }
        else
        {
            moveGroup++;
            PlaceToken(dragged, snapped);
        }

        dragged.EndFacingPreview();
        dragged.SetDragging(false);
        dragged = null;
    }

    void PlaceToken(TokenView token, Vector3 position)
    {
        Vector3 from = token.Data.Position;
        if (!token.IsMark) AddMovement(token, from, rule.MeasureDistance(from, position), session.PlayerId);
        token.Data.facing = TokenFacing.Toward(from.x, from.z, position.x, position.z, token.Data.facing);
        token.Data.Position = position;
        if (OnNetwork(token)) token.Network.Publish(TokenState.From(token.Data));
        TokenChanged?.Invoke(token);
        lastMoved.Add(token);
    }

    void SendDragPreview()
    {
        if (!OnNetwork(dragged) || Time.time < nextDragSend) return;
        Vector3 position = dragged.transform.position;
        if ((position - lastSentDrag).sqrMagnitude < 0.0001f) return;

        nextDragSend = Time.time + dragSendInterval;
        lastSentDrag = position;
        dragged.Network.SendDragPreview(position);
        foreach (TokenView token in followers)
            if (OnNetwork(token)) token.Network.SendDragPreview(token.transform.position);
    }

    void Forget(TokenView token)
    {
        if (!tokens.Remove(token)) away?.Tokens.Remove(token);
        TokenListChanged?.Invoke();
        token.Network.MoveRequested -= OnMoveRequested;
        token.Network.HpChangeRequested -= OnHpChangeRequested;
        token.Network.DragPreviewRequested -= OnDragPreviewRequested;
        token.Network.StateChanged -= OnTokenState;
        token.Network.UndoMoveRequested -= OnUndoMoveRequested;
        token.Network.MoveRejected -= OnMoveRejected;
        token.Network.FaceRequested -= OnFaceRequested;
        LetGo(token);
    }

    void LetGo(TokenView token)
    {
        if (selection.Remove(token)) SelectionChanged?.Invoke();
        if (turning == token) turning = null;
        if (dragged == token)
        {
            dragged = null;
            EndFollowers();
        }
        followers.Remove(token);
        lastMoved.Remove(token);
        for (int i = moveHistory.Count - 1; i >= 0; i--)
            if (moveHistory[i].Token == token) moveHistory.RemoveAt(i);
    }

    void OnServerStarted()
    {
        foreach (TokenView view in AllTokens()) SpawnOnNetwork(view);
    }

    void OnClientStarted()
    {
        PermissionsChanged?.Invoke();
        if (network.IsServer) return;

        foreach (TokenView view in AllTokens())
        {
            Forget(view);
            Destroy(view.gameObject);
        }
        ClearMarks();
        away = null;
    }

    void OnClientStopped(bool wasHost) => PermissionsChanged?.Invoke();

    void SpawnOnNetwork(TokenView view)
    {
        view.Network.MoveRequested += OnMoveRequested;
        view.Network.HpChangeRequested += OnHpChangeRequested;
        view.Network.DragPreviewRequested += OnDragPreviewRequested;
        view.Network.UndoMoveRequested += OnUndoMoveRequested;
        view.Network.FaceRequested += OnFaceRequested;
        view.Network.Publish(TokenState.From(view.Data));
        view.Network.NetworkObject.CheckObjectVisibility = clientId => visibility.CanSee(view, clientId);
        if (!view.Network.IsSpawned) view.Network.NetworkObject.Spawn();
    }

    static TableRole RoleOf(ulong clientId) =>
        clientId == NetworkManager.ServerClientId ? TableRole.Master : TableRole.Player;
    
    string PlayerIdOf(ulong clientId) =>
        roster.TryGetPlayerId(clientId, out string playerId) ? playerId : "";
    
    bool CanMove(ulong clientId, TokenData data) =>
        PermissionRules.CanSeeToken(RoleOf(clientId), data.hidden) &&
        PermissionRules.CanMoveToken(RoleOf(clientId), PlayerIdOf(clientId), data.ownerId);

    bool CanChangeHp(ulong clientId, TokenData data) =>
        PermissionRules.CanSeeToken(RoleOf(clientId), data.hidden) &&
        PermissionRules.CanChangeHp(RoleOf(clientId), PlayerIdOf(clientId), data.ownerId);

    bool CanDragLocally(TokenData data) =>
        !IsClientOnly || PermissionRules.CanMoveToken(TableRole.Player, session.PlayerId, data.ownerId);

    public bool CanEditHpLocally(TokenData data) =>
        !IsClientOnly || PermissionRules.CanChangeHp(TableRole.Player, session.PlayerId, data.ownerId);
    void OnMoveRequested(NetworkToken net, Vector3 target, ulong sender)
    {
        TokenView view = net.View;
        IMovementRule sceneRule = RuleOf(view);
        Vector3 snapped = sceneRule.Snap(target, view.Data.size);
        float distance = sceneRule.MeasureDistance(view.Data.Position, snapped);

        if (!CanMove(sender, view.Data))
        {
            net.RejectMove(sender, MoveRejection.NotAllowed);
            return;
        }

        if (!CanTravel(sender, view.Data, distance))
        {
            net.RejectMove(sender, MoveRejection.NoMovementLeft);
            return;
        }

        moveGroup++;
        AddMovement(view, view.Data.Position, distance, PlayerIdOf(sender));
        view.Data.facing = TokenFacing.Toward(view.Data.x, view.Data.z, snapped.x, snapped.z, view.Data.facing);
        view.Data.Position = snapped;
        view.EndRemoteDrag();
        net.Publish(TokenState.From(view.Data));
        TokenChanged?.Invoke(view);
    }

    void OnMoveRejected(NetworkToken net, MoveRejection reason) => MoveRejected?.Invoke(net.View, reason);

    public void UndoLastMove()
    {
        if (lastMoved.Count == 0 || dragged != null || !combatActive) return;

        if (IsClientOnly)
        {
            lastMoved[0].Network.RequestUndoMove();
            return;
        }

        UndoLastGroup();
    }

    void OnUndoMoveRequested(NetworkToken net, ulong sender) => TryUndoMove(net.View, sender);

    void TryUndoMove(TokenView token, ulong clientId)
    {
        int index = LastMoveOf(token);
        if (index < 0 || !CanMove(clientId, token.Data)) return;

        MoveRecord record = moveHistory[index];
        if (!CombatRules.CanUndoMove(RoleOf(clientId), record.MoverId == PlayerIdOf(clientId))) return;

        moveHistory.RemoveAt(index);
        token.Data.Position = record.From;
        token.Data.facing = record.FromFacing;
        token.Data.movedThisRound = Mathf.Max(0f, token.Data.movedThisRound - record.Distance);
        token.Refresh();
        if (token.Network.IsSpawned) token.Network.Publish(TokenState.From(token.Data));
        TokenChanged?.Invoke(token);
    }

    int LastMoveOf(TokenView token)
    {
        for (int i = moveHistory.Count - 1; i >= 0; i--)
            if (moveHistory[i].Token == token) return i;
        return -1;
    }

    void OnTokenState(NetworkToken net)
    {
        TokenView view = net.View;

        if (view.Data == null)
        {
            var data = new TokenData();
            net.State.ApplyTo(data);
            view.Init(data, null, grid.CellSize);
            tokens.Add(view);
            TokenListChanged?.Invoke();
            RequestImage(view);
            return;
        }

        string previousHash = view.Data.imageHash;
        net.State.ApplyTo(view.Data);
        if (view.Data.imageHash != previousHash) RequestImage(view);
        view.EndRemoteDrag();
        TokenChanged?.Invoke(view);
    }

    void RequestImage(TokenView view)
    {
        string hash = view.Data.imageHash;
        if (string.IsNullOrEmpty(hash)) return;

        images.Get(hash, texture =>
        {
            if (view == null || texture == null || view.Data.imageHash != hash) return;
            view.SetImage(texture);
        });
    }

    NetworkObject INetworkPrefabInstanceHandler.Instantiate(ulong ownerClientId, Vector3 position, Quaternion rotation)
    {
        TokenView view = Instantiate(tokenPrefab, transform);
        view.Network.StateChanged += OnTokenState;
        view.Network.MoveRejected += OnMoveRejected;
        return view.Network.NetworkObject;
    }

    void INetworkPrefabInstanceHandler.Destroy(NetworkObject networkObject)
    {
        TokenView view = networkObject.GetComponent<TokenView>();

        if (network.IsServer && network.ShutdownInProgress)
        {
            KeepAfterShutdown(view);
            return;
        }

        Forget(view);
        Destroy(networkObject.gameObject);
    }

    void KeepAfterShutdown(TokenView view)
    {
        view.Network.MoveRequested -= OnMoveRequested;
        view.Network.HpChangeRequested -= OnHpChangeRequested;
        view.Network.DragPreviewRequested -= OnDragPreviewRequested;
        view.Network.UndoMoveRequested -= OnUndoMoveRequested;
        view.Network.FaceRequested -= OnFaceRequested;
        view.EndRemoteDrag();
    }
}
