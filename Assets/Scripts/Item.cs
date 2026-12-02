using TMPro;
using UnityEngine;
using Theme = DivingPrototype.OceanUiTheme;

public class Item : MonoBehaviour
{
    public string title;

    private void Start()
    {
        if (ItemCatalog.Find(title)?.Id == ItemCatalog.Medicine && GameState.days < 7)
            gameObject.SetActive(false);
        BuildIcon();
    }

    /// <summary>Adds the shared item art to the left of the shop row's caption.</summary>
    private void BuildIcon()
    {
        var sprite = Theme.ItemIcon(title);
        if (sprite == null) return;
        var label = GetComponentInChildren<TMP_Text>(true);
        var icon = Theme.CreateItemIcon((RectTransform)transform, title).rectTransform;
        icon.anchorMin = icon.anchorMax = new Vector2(0f, .5f);
        icon.pivot = new Vector2(0f, .5f);
        icon.anchoredPosition = new Vector2(5f, 0f);
        icon.sizeDelta = new Vector2(28f, 28f);
        icon.SetAsFirstSibling();
        if (label == null) return;
        label.rectTransform.offsetMin = new Vector2(36f, 0f);
        label.rectTransform.offsetMax = new Vector2(-4f, 0f);
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.enableAutoSizing = true;
        label.fontSizeMin = 9f;
        label.fontSizeMax = 16f;
    }

    public void onClicked() => Shop.itemClicked(title);
}
