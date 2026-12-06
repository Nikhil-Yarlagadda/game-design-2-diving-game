using System.Collections.Generic;
using System.Linq; // Required for .Select()
using DivingPrototype;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Theme = DivingPrototype.OceanUiTheme;
using UnityEngine.SceneManagement;

public class InteriorInventory : MonoBehaviour
{
    [Header("Grid")]
    public Transform gridParent;
    public InventorySlotUI slotPrefab;
    public int slotCount = 48;
    public List<ItemInfo> itemInfos;           // optional per-scene icon overrides
    public List<string> items;
    public List<string> equipment;

    [Header("Details (assign what you have)")]
    public TMP_Text detailName;
    public TMP_Text details;
    public TMP_Text detailWeight;
    public TMP_Text detailQuantity;
    public Image detailIcon;
    public GameObject detailArtParent; 
    public GameObject detailArtPlaceholder;    // shown when an item has no sprite
    public GameObject detailWeightRow;

    public Image ItemsButton;
    public Image EquipmentButton;

    private readonly List<InventorySlotUI> slots = new();
    private readonly Dictionary<string, Sprite> icons = new();
    private InventorySlotUI selectedSlot;
    private string inspectedItem;
    private int filter = 0;  

    void Awake()
    {
        Debug.Log($"InteriorInventory Awake: gridParent={(gridParent != null)} slotPrefab={(slotPrefab != null)}");
        string output = string.Join(", ", GameState.inventory.Select(kvp => $"{kvp.Key}: {kvp.Value}"));
        Debug.Log("Dictionary contents: " + output);
        foreach (var definition in ItemCatalog.All)
        {
            var sprite = Theme.ItemIcon(definition.Id);
            if (sprite != null) icons[definition.Id] = sprite;
        }
        foreach (var info in itemInfos)
        {
            var definition = ItemCatalog.Find(info.itemName);
            if (definition != null && info.sprite != null) icons[definition.Id] = info.sprite;
        }

        for (int i = 0; i < slotCount; i++)
        {
            var slot = Instantiate(slotPrefab, gridParent);
            slot.onClicked = ShowItem;
            slots.Add(slot);
            slot.artRect.transform.localScale = new Vector3(2.5f, 2.5f, 2.5f);
        }
        detailName.gameObject.SetActive(false);
    }

    void OnEnable()
    {
        ShowEmptyDetails();
        Refresh();
    }

    public void OnFilter(int f)
    {
        GameSfx.Play(GameSfx.Cue.TerminalClickOption2);
        filter = f;
        if(f == 0)
        {
            Color tempColor = ItemsButton.color;
            tempColor.a = 1f;
            ItemsButton.color = tempColor;
            tempColor.a = 0.2f;
            EquipmentButton.color = tempColor;
        }
        else if(f == 1)
        {
            Color tempColor = ItemsButton.color;
            tempColor.a = 0.2f;
            ItemsButton.color = tempColor;
            tempColor.a = 1f;
            EquipmentButton.color = tempColor;
        }
        
        OnEnable();
    }

    public void Refresh()
    {
        Debug.Log($"Refresh: slots={slots.Count}, GameState.inventory entries={GameState.inventory.Count}");
        if (selectedSlot != null) selectedSlot.SetSelected(false);
        selectedSlot = null;

        int slot = 0;
        foreach (var pair in GameState.inventory)
        {
            if (pair.Value <= 0) continue;
            if(filter == 0 && !items.Contains(pair.Key)) continue;
            if(filter == 1 && !equipment.Contains(pair.Key)) continue;

            var def = ItemCatalog.Find(pair.Key);
            string id = def != null ? def.Id : pair.Key;
            icons.TryGetValue(id, out var icon);

            int remaining = pair.Value;
            while (remaining > 0 && slot < slots.Count)
            {
                int count = remaining;
                slots[slot++].Set(id, count, icon);
                remaining -= count;
                Debug.Log($"A grid was set for the {slot} time");
            }
        }
        for (; slot < slots.Count; slot++) slots[slot].Clear();

        if (inspectedItem != null)
        {
            if (CountOf(inspectedItem) > 0) { if (detailQuantity != null) detailQuantity.text = $"Quantity: {CountOf(inspectedItem)}"; }
            else ShowEmptyDetails();
        }
    }

    private int CountOf(string id)
    {
        int total = 0;
        foreach (var pair in GameState.inventory)
            if (pair.Key == id || ItemCatalog.Find(pair.Key)?.Id == id) total += pair.Value;
        return total;
    }

    private void ShowItem(InventorySlotUI slot)
    {
        var item = ItemCatalog.Find(slot.ItemName);
        if (item == null) return;

        inspectedItem = item.Id;
        if (detailName != null){
            detailName.text = item.Name;
            detailName.gameObject.SetActive(true);
        } 
        if (details != null) details.text = item.Description;
        if (detailWeightRow != null) detailWeightRow.SetActive(true);
        if (detailWeight != null) detailWeight.text = $"{item.Weight} lbs";
        if (detailQuantity != null) detailQuantity.text = $"Quantity: {CountOf(item.Id)}";

        if (detailIcon != null)
        {
            detailArtParent.SetActive(true);
            icons.TryGetValue(item.Id, out var sprite);
            detailIcon.gameObject.SetActive(true);
            Theme.SetItemIcon(detailIcon, sprite);
            if (detailArtPlaceholder != null) detailArtPlaceholder.SetActive(sprite == null);
        }
    }

    private void ShowEmptyDetails()
    {
        inspectedItem = null;
        if (detailName != null) detailName.gameObject.SetActive(false);
        if (details != null) details.text = "Click on an item for details.";
        if (detailWeightRow != null) detailWeightRow.SetActive(false);
        if (detailQuantity != null) detailQuantity.text = "";
        if (detailIcon != null) detailIcon.gameObject.SetActive(false);
        if (detailArtPlaceholder != null) detailArtPlaceholder.SetActive(false);
        
    }

    private void OnSlotClicked(InventorySlotUI slot)
    {
        ShowItem(slot);
        if (selectedSlot != null && selectedSlot != slot) selectedSlot.SetSelected(false);
        selectedSlot = slot;
        selectedSlot.SetSelected(true);
    }

    public void Close()
    {
        GameSfx.Play(GameSfx.Cue.TerminalClickOption2);
        SceneManager.UnloadSceneAsync("InteriorInventory");
    }
}

