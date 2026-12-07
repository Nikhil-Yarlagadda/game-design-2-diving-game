using UnityEngine;
using TMPro;

public class ResultsText : MonoBehaviour
{
    public TextMeshProUGUI description;
    public TextMeshProUGUI day;
    public TextMeshProUGUI samplesCollected;
    public TextMeshProUGUI sampleCredits;
    public TextMeshProUGUI expenses;
    public TextMeshProUGUI previousCredits;
    public TextMeshProUGUI total;
    private int Expense => Mathf.Clamp(CreditsBeforeExpenses - GameState.MinimumCredits, 0,
        GameState.excursionIncapacitated ? 100 : 50);
    private int SampleCredits => GameState.tellurium * 10;
    private int CreditsBeforeExpenses => GameState.credits + SampleCredits;
    private int TotalCredits => CreditsBeforeExpenses - Expense;

    void Awake()
    {
        if(GameState.days < 10)
            day.text = "DAY 0" + GameState.days;
        else
            day.text = "DAY " + GameState.days;

        if(GameState.days % 2 == 1)
            description.text = "INTERNAL OPERATIONS";
        else
            description.text = "SEAFLOOR EXCAVATION";
        RefreshTotals();
    }

    internal void RefreshTotals()
    {
        samplesCollected.text = GameState.interiorDayResults
            ? $"Cole Collected {GameState.tellurium} Tellurium Samples today"
            : $"{GameState.tellurium} Tellurium Samples Collected";

        sampleCredits.text = $"+{SampleCredits} Credits";
        expenses.text = $"{-Expense} Credits";
        previousCredits.text = $"{GameState.credits} Credits";
        total.text = $"{TotalCredits} Credits";
    }

    /// <summary>Settles the displayed results and advances to the next day or the ending.</summary>
    public void onLeave()
    {
        bool interiorDay = GameState.interiorDayResults;
        bool contractComplete = GameState.days >= GameState.LastDay;
        string next = contractComplete ? SaveManager.EndingScene : SaveManager.StartDayScene;
        if (SceneChanger.ChangeSceneWithFade(next, () =>
        {
            int expense = Expense;
            GameState.credits = TotalCredits;
            GameState.Playtest.Settle(interiorDay, GameState.tellurium, SampleCredits, expense, GameState.credits);
            GameState.tellurium = 0;
            GameState.oreLost = 0;
            GameState.excursionIncapacitated = false;
            GameState.interiorDayResults = false;
            if (interiorDay) GameState.npcsTalks.Clear();
            if (contractComplete)
            {
                SaveManager.SaveEnding();
                return;
            }

            GameState.days++;
            GameState.Playtest.StartDay(GameState.days, GameState.credits);
            SaveManager.CaptureAndSaveDayStart(next);
#if UNITY_EDITOR
            GameStateDebugger.CaptureDayStart(next);
#endif
        })) GameSfx.Play(GameSfx.Cue.TerminalClickOption2);
    }
}
