using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;

public class NPC : MonoBehaviour, IClickable
{
    public string npcId;
    public string dialogueStartNode;
    public Sprite portrait;
    [SerializeField] private DialogueRunner runner;
    [SerializeField] private Room r;
    [SerializeField] private Sprite earlyInfectionSprite, lateInfectionSprite;

    private bool conversationInProgress;
    private SpriteRenderer characterRenderer;
    private Image characterImage;
    private Sprite healthySprite;


    /// <summary>Starts this character’s dialogue in the current room.</summary>
    public async void OnClicked()
    {
        if (conversationInProgress || runner.IsDialogueRunning || !GameState.CanTalkToCrew(npcId)) return;

        bool alreadyTalked = GameState.npcsTalks.Contains(npcId);
        conversationInProgress = true;
        try
        {
            await runner.StartDialogue(dialogueStartNode + GameState.days);
            r.DialogueClicked();
            await runner.DialogueTask;
            RefreshInfectionSprite();
            r.DialogueEnded();
            if(DialogueControls.skipped)
                DialogueControls.skipped = false;
            else
                GameState.npcsTalks.Add(npcId);
        }
        finally
        {
            if (this != null) GameState.StartCrewConversationCooldown(npcId);
            conversationInProgress = false;
        }
    }

    /// <summary>Shows this NPC only in their assigned room while they are aboard.</summary>
    void Start()
    {
        /*string room = npcId switch
        {
            "Apprentice Diver" => GameState.days switch
            {
                15 or 19 => "Mineral Lab",
                17 => "Storage Closet",
                _ => "Moonpool"
            },
            "Medic" => GameState.days switch
            {
                5 or 13 or 17 => "Mineral Lab",
                3 or 7 or 11 or 19 => "Shared Space",
                _ => "Storage Closet"
            },
            "Mineral Processor" => GameState.days is 3 or 5 or 7 ? "Storage Closet" : "Mineral Lab",
            _ => SceneChanger.getScene()
        };

        gameObject.SetActive(GameState.IsCrewAboard(npcId) && SceneChanger.getScene() == room &&
            (npcId != "Apprentice Diver" || GameState.days >= 15 || GameState.HasSpokenToOtherCrew()));*/

        gameObject.SetActive(IsPresent(npcId, SceneChanger.getScene()));
        if (!gameObject.activeSelf) return;

        characterRenderer = GetComponent<SpriteRenderer>();
        characterImage = GetComponent<Image>();
        healthySprite = characterImage != null && characterImage.enabled
            ? characterImage.sprite
            : characterRenderer.sprite;
        AnchorSpriteToCanvasBottom();
        RefreshInfectionSprite();
    }

    /// <summary>Updates the room's active portrait component and restores its original artwork after treatment.</summary>
    private void RefreshInfectionSprite()
    {
        var infectionSprite = GameState.GetCrewInfectionStage(npcId) switch
        {
            GameState.CrewInfectionStage.Early => earlyInfectionSprite,
            GameState.CrewInfectionStage.Late => lateInfectionSprite,
            _ => null
        };
        if (characterImage != null && characterImage.enabled)
            characterImage.sprite = infectionSprite ?? healthySprite;
        else
            characterRenderer.sprite = infectionSprite ?? healthySprite;
    }

    /// <summary>Anchors the upright sprite's lower bound to the edge of its screen-space room canvas.</summary>
    private void AnchorSpriteToCanvasBottom()
    {
        var rect = (RectTransform)transform;
        rect.anchorMin = new Vector2(rect.anchorMin.x, 0f);
        rect.anchorMax = new Vector2(rect.anchorMax.x, 0f);
        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -characterRenderer.localBounds.min.y * rect.localScale.y);
    }

    public static string RoomFor(string npcId) => npcId switch
    {
        "Apprentice Diver" => GameState.days switch
        {
            15 or 19 => "Mineral Lab",
            17 => "Storage Closet",
            _ => "Moonpool"
        },
        "Medic" => GameState.days switch
        {
            5 or 13 or 17 => "Mineral Lab",
            3 or 7 or 11 or 19 => "Shared Space",
            _ => "Storage Closet"
        },
        "Mineral Processor" => GameState.days is 3 or 5 or 7 ? "Storage Closet" : "Mineral Lab",
        _ => SceneChanger.getScene()
    };

    public static bool IsPresent(string npcId, string room) =>
        GameState.IsCrewAboard(npcId) && RoomFor(npcId) == room &&
        (npcId != "Apprentice Diver" || GameState.days >= 15 || GameState.HasSpokenToOtherCrew());

}
