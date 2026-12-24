using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ChatLine : MonoBehaviour
{
    [SerializeField] TMP_Text headText;
    [SerializeField] TMP_Text bodyText;
    [SerializeField] TMP_Text totalText;
    [SerializeField] Image background;
    [SerializeField] Color messageColor = new Color32(0, 0, 0, 0);
    [SerializeField] Color rollColor = new Color32(46, 46, 54, 255);
    [SerializeField] Color secretColor = new Color32(62, 46, 84, 255);

    static readonly StringBuilder builder = new StringBuilder();

    public void Show(ChatEntry entry)
    {
        bool isRoll = TryReadRoll(entry, out DiceRoll roll);

        builder.Clear();
        builder.Append(entry.Author);
        if (entry.Label.Length > 0) builder.Append(" · ").Append(entry.Label);
        if (entry.Secret) builder.Append(" · só você vê");
        headText.SetText(builder);

        bodyText.richText = isRoll;
        if (isRoll) bodyText.SetText(Describe(roll));
        else bodyText.SetText(entry.Text);

        totalText.gameObject.SetActive(isRoll);
        if (isRoll) totalText.SetText(roll.Total.ToString());

        background.color = entry.Secret ? secretColor : isRoll ? rollColor : messageColor;
    }

    static bool TryReadRoll(ChatEntry entry, out DiceRoll roll)
    {
        roll = null;
        if (!entry.IsRoll || !DiceFormula.TryParse(entry.Text, out DiceFormula formula)) return false;
        if (formula.DiceCount != entry.Dice.Length) return false;

        roll = new DiceRoll(formula, entry.Dice);
        return true;
    }

    static string Describe(DiceRoll roll)
    {
        builder.Clear();
        builder.Append(roll.Formula).Append("  <color=#AAAAB4>");

        int die = 0;
        bool first = true;
        foreach (DiceTerm term in roll.Formula.Terms)
        {
            if (!first) builder.Append(term.Sign > 0 ? " + " : " - ");
            first = false;

            if (term.IsNumber)
            {
                builder.Append(term.Count);
                continue;
            }

            builder.Append('[');
            for (int i = 0; i < term.Count; i++, die++)
            {
                if (i > 0) builder.Append(", ");
                if (roll.IsKept(die)) builder.Append(roll.ValueAt(die));
                else builder.Append("<s>").Append(roll.ValueAt(die)).Append("</s>");
            }
            builder.Append(']');
        }
        return builder.Append("</color>").ToString();
    }
}
