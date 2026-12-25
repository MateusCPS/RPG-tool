using TMPro;
using UnityEngine;

public class SheetOfferBar : MonoBehaviour
{
    [SerializeField] SheetSync sync;
    [SerializeField] TokenManager tokens;
    [SerializeField] SheetPanel sheetPanel;
    [SerializeField] GameObject bar;
    [SerializeField] TMP_Text text;
    [SerializeField] TMP_Text acceptLabel;

    SheetOffer offer;

    void OnEnable()
    {
        sync.Changed += Refresh;
        tokens.TokenListChanged += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        sync.Changed -= Refresh;
        tokens.TokenListChanged -= Refresh;
    }

    void Refresh()
    {
        offer = sync.Offers.Count > 0 ? sync.Offers[0] : null;
        bar.SetActive(offer != null);
        if (offer == null) return;

        bool isUpdate = sync.IsUpdate(offer);
        string more = sync.Offers.Count > 1 ? $" (e mais {sync.Offers.Count - 1})" : "";
        text.SetText($"{offer.PlayerName} quer {(isUpdate ? "atualizar" : "trazer")} {offer.Sheet.Name}{more}");
        acceptLabel.SetText(isUpdate ? "Atualizar" : "Colocar na mesa");
    }

    public void OpenSheet() => sheetPanel.Open(new OfferedSheet(sync, offer));

    public void Accept() => sync.Accept(offer);

    public void Refuse() => sync.Refuse(offer);
}
