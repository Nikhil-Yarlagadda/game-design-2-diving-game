using UnityEngine;
using TMPro;

public class CreditText : MonoBehaviour
{
    private TextMeshProUGUI label;
    public int v = 0;

    void Awake()
    {
        label = GetComponent<TextMeshProUGUI>();
    }

    void Update()
    {
        if(v < 1)
            label.text = "Credits: " + GameState.credits;
        else
            label.text = "C " + GameState.credits;
    }
    public void OnClicked()
    {
        Debug.Log("Clicked credit text");
        GameState.credits += 10;
        GameState.Playtest.CreditBonus(10, GameState.credits);
    }
}
