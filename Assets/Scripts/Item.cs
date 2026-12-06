using UnityEngine;
using Theme = DivingPrototype.OceanUiTheme;
using TMPro;
using UnityEngine.UI;

public class Item : MonoBehaviour
{
    public string title;
    public int remaining;
    public int price;
    public TextMeshProUGUI stock;
    public TextMeshProUGUI cost;
    public Button button;
    public enum Category { Equipment, Consumable, Tool }
    public Category category;

    private void Start()
    {
        if (!Available) gameObject.SetActive(false);

        price = ItemCatalog.Find(title).Price;
        remaining = ItemCatalog.RemainingStock(ItemCatalog.Find(title), Shop.cart);
    }
    
    void Update()
    {
        remaining = ItemCatalog.RemainingStock(ItemCatalog.Find(title), Shop.cart);

        stock.text = "in stock: " + remaining;
        cost.text = "C " + price;

        button.interactable = remaining > 0;
    }

    public void onClicked()
    {
        Shop.itemClicked(title);
    }

    // true unless something else says this item shouldn't exist yet
    public bool Available
    {
        get { return !(ItemCatalog.Find(title)?.Id == ItemCatalog.Medicine && GameState.days < 7); }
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
}
