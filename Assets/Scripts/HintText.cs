using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class HintText : MonoBehaviour
{
    public LayerMask npcLayer;
    public TextMeshProUGUI label;
    public GameObject panel;

    void Start()
    {
        
    }

    void Update()
    {
        if(InventoryButton.IsOpen) return;
        panel.SetActive(true);
        Vector2 mouseScreenPos = Mouse.current.position.ReadValue();
        Vector2 mouseWorldPos = Camera.main.ScreenToWorldPoint(mouseScreenPos);

        RaycastHit2D hit = Physics2D.Raycast(mouseWorldPos, Vector2.zero, Mathf.Infinity, npcLayer);

        label.text = hit.collider != null ? hit.collider.gameObject.name : "";

        if(label.text == "")
            panel.SetActive(false);
    }
}