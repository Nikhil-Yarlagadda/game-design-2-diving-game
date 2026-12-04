using UnityEngine;
using TMPro;
using System.Collections;

public class StartDayManager : MonoBehaviour
{
    public TextMeshProUGUI description;
    public TextMeshProUGUI day;
    public float holdTime = 2f;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    IEnumerator Start()
    {
        if(GameState.days < 10)
            day.text = "DAY 0" + GameState.days;
        else
            day.text = "DAY " + GameState.days;

        if(GameState.days % 2 == 1)
            description.text = "ASSIGNMENT: INTERNAL OPERATIONS\nRemain aboard the vessel. Review communications and prepare equipment";
        else
            description.text = "ASSIGNMENT: SEAFLOOR EXCAVATION\nDeploy to the seafloor. Collect minerals to fulfill contract requirements";

        yield return new WaitForSecondsRealtime(holdTime);

        if(GameState.days == 1)
            SceneChanger.ChangeScene("Contact Management");
        else if(GameState.days % 2 == 1)
            SceneChanger.ChangeScene("Interior");
        else
            SceneChanger.ChangeScene("Ocean Interactables");
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
