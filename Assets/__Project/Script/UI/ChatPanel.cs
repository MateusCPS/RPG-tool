using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ChatPanel : MonoBehaviour
{
    const string ClosedKey = "chat.closed";

    [SerializeField] ChatSync chat;
    [SerializeField] SessionService session;
    [SerializeField] GameObject panel;

    [Header("Conversa")]
    [SerializeField] ScrollRect scroll;
    [SerializeField] ChatLine lineTemplate;
    [SerializeField] GameObject emptyHint;
    [SerializeField] float endTolerance = 30f;

    [Header("Escrever e rolar")]
    [SerializeField] TMP_InputField field;
    [SerializeField] Image secretImage;
    [SerializeField] TMP_Text secretLabel;
    [SerializeField] Color secretOff = new Color32(46, 46, 54, 255);
    [SerializeField] Color secretOn = new Color32(52, 104, 190, 255);

    readonly Queue<ChatLine> lines = new Queue<ChatLine>();
    bool inRoom;
    bool secret;
    bool followNext;
    bool scrollToEnd;

    void OnEnable()
    {
        chat.Added += OnAdded;
        chat.Cleared += OnCleared;
        session.Changed += OnSessionChanged;
        field.onSubmit.AddListener(OnFieldSubmit);
    }

    void OnDisable()
    {
        chat.Added -= OnAdded;
        chat.Cleared -= OnCleared;
        session.Changed -= OnSessionChanged;
        field.onSubmit.RemoveListener(OnFieldSubmit);
    }

    void Start()
    {
        panel.SetActive(false);
        ShowSecret();
        OnSessionChanged();
    }

    void LateUpdate()
    {
        if (!scrollToEnd || !panel.activeInHierarchy) return;
        scrollToEnd = false;
        LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
        scroll.verticalNormalizedPosition = 0f;
    }

    void OnSessionChanged()
    {
        bool nowInRoom = session.State == SessionService.SessionState.InSession;
        if (nowInRoom == inRoom) return;
        inRoom = nowInRoom;
        Show(inRoom && PlayerPrefs.GetInt(ClosedKey, 0) == 0);
    }

    public void TogglePanel()
    {
        bool open = !panel.activeSelf;
        if (inRoom)
        {
            PlayerPrefs.SetInt(ClosedKey, open ? 0 : 1);
            PlayerPrefs.Save();
        }
        Show(open);
    }

    void Show(bool open)
    {
        panel.SetActive(open);
        if (open) scrollToEnd = true;
    }

    public void RollDie(int sides)
    {
        Send("1d" + sides);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    public void ToggleSecret()
    {
        secret = !secret;
        ShowSecret();
    }

    void ShowSecret()
    {
        secretLabel.SetText(secret ? "Rolagem secreta: Sim" : "Rolagem secreta: Não");
        secretImage.color = secret ? secretOn : secretOff;
    }

    public void Roll(string text, bool alwaysSecret)
    {
        if (!panel.activeSelf) Show(true);
        Send(text, alwaysSecret);
    }

    void OnFieldSubmit(string _) => SendField();

    public void SendField()
    {
        string text = field.text;
        field.text = "";
        field.ActivateInputField();
        if (!string.IsNullOrWhiteSpace(text)) Send(text);
    }

    void Send(string text, bool alwaysSecret = false)
    {
        followNext = true;
        chat.Send(text, secret || alwaysSecret);
    }

    void OnAdded(ChatEntry entry)
    {
        if (followNext || IsAtEnd()) scrollToEnd = true;
        followNext = false;

        ChatLine line = lines.Count < chat.MaxEntries ? Instantiate(lineTemplate, scroll.content) : lines.Dequeue();
        line.transform.SetAsLastSibling();
        line.gameObject.SetActive(true);
        line.Show(entry);
        lines.Enqueue(line);
        emptyHint.SetActive(false);
    }

    void OnCleared()
    {
        foreach (ChatLine line in lines) Destroy(line.gameObject);
        lines.Clear();
        emptyHint.SetActive(true);
    }

    bool IsAtEnd()
    {
        float below = scroll.content.rect.height - scroll.viewport.rect.height - scroll.content.anchoredPosition.y;
        return below <= endTolerance;
    }
}
