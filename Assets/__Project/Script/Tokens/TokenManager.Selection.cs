using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public partial class TokenManager
{
    const float ClickTolerance = 0.1f;

    readonly List<TokenView> selection = new List<TokenView>();
    readonly List<TokenView> followers = new List<TokenView>();
    bool boxing;
    Vector3 boxStart;
    Vector3 boxEnd;
    Vector3 grabbedAt;
    TokenView held;
    Vector3 heldAt;

    // Avisa quando a seleção muda (o botão Apagar usa).
    public event Action SelectionChanged;
    public event Action DeletePressed;

    public IReadOnlyList<TokenView> Selection => selection;
    public TokenView Selected => selection.Count > 0 ? selection[selection.Count - 1] : null;

    public bool IsBoxing => boxing;
    public Vector3 BoxStart => boxStart;
    public Vector3 BoxEnd => boxEnd;

    bool CanSelectMany => !IsClientOnly && !(Pointer.current is Touchscreen);

    public void Select(TokenView token)
    {
        if (selection.Count <= 1 && Selected == token) return;

        foreach (TokenView view in selection) view.SetSelected(false);
        selection.Clear();
        if (token != null)
        {
            selection.Add(token);
            token.SetSelected(true);
        }
        SelectionChanged?.Invoke();
    }

    void SelectAll(List<TokenView> views)
    {
        Select(null);
        foreach (TokenView view in views)
        {
            selection.Add(view);
            view.SetSelected(true);
        }
        SelectionChanged?.Invoke();
    }

    void ToggleSelected(TokenView token)
    {
        bool added = !selection.Remove(token);
        if (added) selection.Add(token);
        token.SetSelected(added);
        SelectionChanged?.Invoke();
    }

    public void DeleteSelected()
    {
        for (int i = selection.Count - 1; i >= 0; i--) Delete(selection[i]);
    }

    public void ChangeSelectedHp(int delta)
    {
        foreach (TokenView token in selection) ChangeHp(token, delta);
    }

    public void SetSelectedHidden(bool hidden)
    {
        foreach (TokenView token in selection) SetHidden(token, hidden);
    }

    // Clicar num token seleciona e começa o arraste; clicar no vazio limpa a seleção.
    void PressOnTable(Vector3 point)
    {
        bool adding = CanSelectMany && CtrlPressed();
        if (!adding && selection.Count == 1 && CanDragLocally(Selected.Data) && Selected.IsOnFacingHandle(point))
        {
            if (CanActLocally(Selected.Data)) BeginTurn(Selected, false);
            else WarnWaiting(Selected);
            return;
        }

        TokenView found = FindTokenAt(point);
        if (adding)
        {
            if (found != null) ToggleSelected(found);
            else BeginBox(point);
            return;
        }

        bool inGroup = found != null && selection.Count > 1 && selection.Contains(found);
        if (!inGroup) Select(found);

        if (found == null)
        {
            if (CanSelectMany) BeginBox(point);
        }
        else if (CanDragLocally(found.Data)) GrabOrHold(found, point);
    }

    void GrabOrHold(TokenView token, Vector3 point)
    {
        if (CanActLocally(token.Data))
        {
            BeginDrag(token, point);
            return;
        }

        held = token;
        heldAt = point;
    }

    void UpdateHeld(Pointer device)
    {
        if (!device.press.isPressed)
        {
            held = null;
            return;
        }

        if (!pointer.HasPoint || IsClick(pointer.WorldPoint - heldAt)) return;
        WarnWaiting(held);
        held = null;
    }

    bool IsClick(Vector3 moved)
    {
        float tolerance = grid.CellSize * ClickTolerance;
        return moved.x * moved.x + moved.z * moved.z < tolerance * tolerance;
    }

    static bool CtrlPressed() => Keyboard.current != null && Keyboard.current.ctrlKey.isPressed;

    void BeginBox(Vector3 point)
    {
        boxing = true;
        boxStart = point;
        boxEnd = point;
    }

    void UpdateBox(Pointer device)
    {
        if (!TableInputEnabled || !CanSelectMany)
        {
            CancelBox();
            return;
        }

        if (pointer.HasPoint) boxEnd = pointer.WorldPoint;

        if (device.press.isPressed)
        {
            PreviewBox(tokens);
            PreviewBox(marks);
            return;
        }

        boxing = false;
        int before = selection.Count;
        SelectBoxed(tokens);
        SelectBoxed(marks);
        if (selection.Count != before) SelectionChanged?.Invoke();
    }

    void PreviewBox(List<TokenView> list)
    {
        foreach (TokenView token in list)
            token.SetSelected(token.Touches(boxStart, boxEnd) || selection.Contains(token));
    }

    void SelectBoxed(List<TokenView> list)
    {
        foreach (TokenView token in list)
        {
            if (token.Touches(boxStart, boxEnd) && !selection.Contains(token)) selection.Add(token);
            token.SetSelected(selection.Contains(token));
        }
    }

    void CancelBox()
    {
        if (!boxing) return;
        boxing = false;
        foreach (TokenView token in tokens) token.SetSelected(selection.Contains(token));
        foreach (TokenView mark in marks) mark.SetSelected(selection.Contains(mark));
    }

    void BeginFollowers(TokenView leader)
    {
        followers.Clear();
        grabbedAt = leader.transform.position;
        if (selection.Count < 2 || !selection.Contains(leader)) return;

        foreach (TokenView token in selection)
        {
            if (token == leader) continue;
            followers.Add(token);
            token.SetDragging(true);
        }
    }

    void MoveFollowers()
    {
        if (followers.Count == 0) return;

        Vector3 delta = dragged.transform.position - dragStart;
        foreach (TokenView token in followers)
        {
            token.MoveVisual(token.Data.Position + delta);
            token.PreviewFacing(TokenFacing.Toward(0f, 0f, delta.x, delta.z, token.Data.facing));
        }
    }

    void EndFollowers()
    {
        foreach (TokenView token in followers)
        {
            token.EndFacingPreview();
            token.SetDragging(false);
        }
        followers.Clear();
    }

    public Vector3 DropPosition
    {
        get
        {
            Vector3 drop = rule.Snap(dragged.transform.position, dragged.Data.size);
            return followers.Count == 0 ? drop : dragStart + KeepGroupOnTable(drop - dragStart);
        }
    }

    Vector3 KeepGroupOnTable(Vector3 delta)
    {
        delta.y = 0f;
        foreach (TokenView token in followers)
        {
            Vector3 wanted = token.Data.Position + delta;
            Vector3 allowed = rule.Snap(wanted, token.Data.size);
            delta.x += allowed.x - wanted.x;
            delta.z += allowed.z - wanted.z;
        }
        return delta;
    }

    void EndGroupDrag()
    {
        bool clicked = IsClick(dragged.transform.position - grabbedAt);

        if (!clicked)
        {
            Vector3 delta = DropPosition - dragStart;
            moveGroup++;
            lastMoved.Clear();
            PlaceToken(dragged, dragged.Data.Position + delta);
            foreach (TokenView token in followers) PlaceToken(token, token.Data.Position + delta);
        }

        TokenView pressed = dragged;
        EndFollowers();
        pressed.EndFacingPreview();
        pressed.SetDragging(false);
        dragged = null;

        if (clicked) Select(pressed);
    }

    void UndoLastGroup()
    {
        int latest = -1;
        foreach (TokenView token in lastMoved) latest = Mathf.Max(latest, LastMoveOf(token));
        if (latest < 0) return;

        int group = moveHistory[latest].Group;
        for (int i = moveHistory.Count - 1; i >= 0; i--)
            if (moveHistory[i].Group == group && LastMoveOf(moveHistory[i].Token) == i) TryUndoMove(moveHistory[i].Token, NetworkManager.ServerClientId);
    }
}
