using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Yarn.Unity;

public class DialogueControls : MonoBehaviour
{
    [SerializeField] private DialogueRunner runner;
    [SerializeField] private LinePresenter linePresenter;
    //[SerializeField] private OptionsPresenter optionsPresenter;
    [SerializeField] private TMP_Text lineText;       // the Line Presenter's line text
    [SerializeField] private float autoDelay = 1.5f;

    //[SerializeField] private Button skipButton;

    [SerializeField] private Image autoButtonImage;
    [SerializeField] private TMP_Text autoButtonText;
    [SerializeField] private Sprite normalSprite;      // button_small
    [SerializeField] private Sprite activeSprite;      // button_small_active
    [SerializeField] private Color normalTextColor = new Color(0.643f, 0.867f, 0.859f);  // #A4DDDB
    [SerializeField] private Color activeTextColor = new Color(0.016f, 0.157f, 0.145f);  // #042825

    private static bool autoOn;   // survives scene reloads
    public static bool skipped = false; 
    private float finishedSince = -1f;
    private string lastText;

    void Start() => ApplyAuto();

    // Skip button
    public async void ExitDialogue()
    {
        if (!runner.IsDialogueRunning /*|| OptionsShowing()*/) return;
        skipped = true;
        await runner.Stop();
    }

    // Auto button
    public void ToggleAuto()
    {
        autoOn = !autoOn;
        finishedSince = -1f;
        ApplyAuto();
    }

    void ApplyAuto()
    {
        linePresenter.autoAdvance = false;   // we handle auto ourselves

        if (autoButtonImage != null)
            autoButtonImage.sprite = autoOn ? activeSprite : normalSprite;
        if (autoButtonText != null)
            autoButtonText.color = autoOn ? activeTextColor : normalTextColor;
    }

    /*bool OptionsShowing()
    {
        return optionsPresenter.GetComponentsInChildren<Selectable>(false).Length > 0;
    }*/

    void Update()
    {
       /* if (skipButton != null)
            skipButton.interactable = !OptionsShowing();*/

        if (!autoOn || !runner.IsDialogueRunning) { finishedSince = -1f; return; }

        if (lineText.text != lastText) { lastText = lineText.text; finishedSince = -1f; }

        bool finished = lineText.maxVisibleCharacters >= lineText.text.Length;
        if (!finished) { finishedSince = -1f; return; }

        if (finishedSince < 0f) finishedSince = Time.unscaledTime;

        if (Time.unscaledTime - finishedSince >= autoDelay)
        {
            finishedSince = -1f;
            runner.RequestNextLine();
        }
    }
}