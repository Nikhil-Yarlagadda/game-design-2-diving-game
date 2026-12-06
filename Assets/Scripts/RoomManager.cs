using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using Yarn.Unity;
using TMPro;

public class RoomManager : MonoBehaviour
{
    public static RoomManager Instance;
    public List<Room> allRooms;
    public DialogueRunner runner;

    private TextMeshPro[] objectiveMarkers;
    public Image sprite;
    public Sprite InactiveSprite;
    public Sprite SQSprite;
    public Sprite SSprite;
    public Sprite SSSprite;
    public Sprite PLSprite;
    public Sprite MSprite;

    public TMP_Text desc;
    public TextMeshProUGUI notif;
    public GameObject ChatNotif;
    public GameObject ObjectNotif;
    public GameObject line;

    private Color normalSpriteColor = new Color(0.4275f, 0.5647f, 0.6f);  // #6D9099
    private Color activeSpriteColor = new Color(1f, 1f, 1f);  // #ffffff

    private int hoveredRoom = -1;

    private static readonly (string id, string name)[] crew =
    {
        ("Apprentice Diver", "Cole"),
        ("Medic", "Kirsten"),
        ("Mineral Processor", "Jonah"),
    };

    void Awake()
    {
        Instance = this;    }

    void Start()
    {
        if (GameState.dayFgfsCollected >= 0 && GameState.dayFgfsCollected == GameState.days - 1 &&
            !GameState.fgfsSpread)
        {
            GameState.fgfsSpread = true;
            GameState.Playtest.Milestone("Fungus spread aboard");
            runner.StartDialogue("FungusSpread");
        }

        // all rooms start grayed out / inactive
        Debug.Log("RoomManager Start - initializing " + allRooms.Count + " rooms");
        foreach (var r in allRooms)
        {
            r.SetHovered(false);
            var waiting = new List<string>();
            foreach (var (id, name) in crew)
                if (NPC.IsPresent(id, r.roomName) && !GameState.npcsTalks.Contains(id))
                    waiting.Add(name);

            if (waiting.Count > 0)
                r.ChatNotif.SetActive(true);
            if(r.roomName == "Shared Space")
            {
                if(!GameState.emailsRead.Contains("intro") ||
                    GameState.days == 5 && GameState.npcsTalks.Contains("Medic") && !GameState.draftMessage ||
                    GameState.days >= 7 && !GameState.emailsRead.Contains("medicine") ||
                    GameState.evidenceRequestDay >= 0
                    && GameState.days >= GameState.evidenceRequestDay + 2
                    && !GameState.emailsRead.Contains("photo"))
                {
                    r.ObjectNotif.SetActive(true);
                }
            }
        }

        
    }

    /*/// <summary>Creates a world-space map indicator that follows the room artwork and has no input target.</summary>
    private static TextMeshPro CreateObjectiveMarker(Room room)
    {
        var sprite = room.backgroundSprite;
        var marker = new GameObject("Pending objective", typeof(TextMeshPro)).GetComponent<TextMeshPro>();
        marker.transform.SetParent(room.transform);
        var bounds = sprite.bounds;
        marker.transform.position = bounds.center + Vector3.up * bounds.extents.y * .58f;
        marker.text = "<b>!</b>";
        marker.fontSize = 7;
        marker.color = new Color(1f, .79f, .3f);
        marker.outlineWidth = .22f;
        marker.alignment = TextAlignmentOptions.Center;
        var mesh = marker.GetComponent<MeshRenderer>();
        mesh.sortingLayerID = sprite.sortingLayerID;
        mesh.sortingOrder = sprite.sortingOrder + 1;
        return marker;
    }*/

    /*/// <summary>Refreshes map indicators after crew or terminal progress changes.</summary>
    private void LateUpdate() => RefreshObjectives();*/

   /* /// <summary>Shows a marker on each room with an available conversation or a pending terminal action.</summary>
    private void RefreshObjectives()
    {
        string jonah = PendingCrewRoom("Mineral Processor");
        string kirsten = PendingCrewRoom("Medic");
        string cole = PendingCrewRoom("Apprentice Diver");
        bool terminal = TerminalHandler.HasPendingAction;
        for (int i = 0; i < allRooms.Count; i++)
        {
            string room = allRooms[i].roomName;
            bool pending = room == jonah || room == kirsten || room == cole || (room == "Shared Space" && terminal);
            if (objectiveMarkers[i].gameObject.activeSelf != pending)
                objectiveMarkers[i].gameObject.SetActive(pending);
        }
    }*/

    /// <summary>Returns the location of an available crew conversation still required today.</summary>
    private static string PendingCrewRoom(string id) =>
        GameState.npcsTalks.Contains(id) ? null : GameState.GetAvailableCrewRoom(id);

    public void EnterRoom(Room room)
    {
        foreach (var r in allRooms)
            r.SetActiveState(r == room);
    }

    public void hover(string text)
    {
        sprite.color = activeSpriteColor;
         switch (text)
        {
            case "Sleeping Quarters":
                sprite.sprite = SQSprite;
                desc.text = "A sleeping area for the entire crew";
                hoveredRoom = 0;
                break;
            case "Storage Closet":
            case "Storage":
                sprite.sprite = SSprite;
                desc.text = "A storage area for excess equipment and collected samples";
                hoveredRoom = 1;
                break;
            case "Shared Space":
                sprite.sprite = SSSprite;
                desc.text = "A common area for eating, resting, and communicating with your cremates";
                hoveredRoom = 4;

                if(!GameState.emailsRead.Contains("intro") ||
                    GameState.days == 5 && GameState.npcsTalks.Contains("Medic") && !GameState.draftMessage ||
                    GameState.days >= 7 && !GameState.emailsRead.Contains("medicine") ||
                    GameState.evidenceRequestDay >= 0
                    && GameState.days >= GameState.evidenceRequestDay + 2
                    && !GameState.emailsRead.Contains("photo"))
                {
                    notif.text = "Something needs your attention";
                    ObjectNotif.SetActive(true);
                    line.SetActive(true);
                    return;
                }
                break;
            case "Mineral Lab":
            case "Processing Lab":
                sprite.sprite = PLSprite;
                desc.text = "A lab to process and log the collected samples";
                hoveredRoom = 3;
                break;
            case "Moonpool":
                sprite.sprite = MSprite;
                desc.text = "A pressurized chamber containing an underwater exit through the bottom of the submarine";
                hoveredRoom = 2;
                break;
            default:                             // no room hovered, or an unknown name
                sprite.sprite = InactiveSprite;
                desc.text = "Hover over a room to see it’s information";
                ChatNotif.SetActive(false);
                ObjectNotif.SetActive(false);
                line.SetActive(false);
                sprite.color = normalSpriteColor;
                break;
        }

        string room = text == "Storage" ? "Storage Closet"
            : text == "Processing Lab" ? "Mineral Lab"
            : text;
        notif.text = WaitingMessage(room);
    }

    private string WaitingMessage(string room)
    {
        var waiting = new List<string>();
        foreach (var (id, name) in crew)
            if (NPC.IsPresent(id, room) && !GameState.npcsTalks.Contains(id))
                waiting.Add(name);

        if (waiting.Count == 0) return "";

        string who = waiting.Count == 1
            ? waiting[0]
            : string.Join(", ", waiting.GetRange(0, waiting.Count - 1)) + " and " + waiting[waiting.Count - 1];

        ChatNotif.SetActive(true);
        line.SetActive(true);

        return who + (waiting.Count == 1 ? " wants" : " want") + " to talk to you";
    }
}
