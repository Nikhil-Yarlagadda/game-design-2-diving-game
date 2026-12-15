using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.EventSystems;
public class TerminalHandler : MonoBehaviour, IClickable
{
    public TextMeshProUGUI description;
    public Button admin;
    [SerializeField] private GameObject environmentScreen;
    [SerializeField] private Button environmentMenuEntry, environmentBack;

    public Image notif;
    public GameObject popup;            // InboxPopup
    public TextMeshProUGUI popupText;   // PopupText
    public Button popupButton;          // the Button on InboxPopup


    private static bool HasCrewPhotoToUpload => !GameState.infectionPhoto && ItemCatalog.Count(GameState.inventory, ItemCatalog.CrewPhoto) > 0;
    private static bool HasEyePhotoToUpload => !GameState.abyssPhoto && ItemCatalog.Count(GameState.inventory, ItemCatalog.EyePhoto) > 0;

    internal static bool HasPendingAction => HasCrewPhotoToUpload || HasEyePhotoToUpload
        || ContactManager.CanRequestMedicine || ContactManager.HasUnreadMedicineReply || ContactManager.CanRequestAid
        || (GameState.infectionPhoto && (GameState.abyssPhoto ? !GameState.adminUnlocked : !GameState.passkeyHintSeen));

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (notif == null) return; // The physical terminal only handles room clicks.
        if (HasCrewPhotoToUpload)
        {
            popupButton.onClick.AddListener(ClosePopup);
            popupText.text = "Camera module connected. Uploading files on disk…\nFiles uploaded successfully. Administrator Access available.";
            popup.SetActive(true);
            GameState.infectionPhoto = true;
            GameState.Playtest.Milestone("Infected crewmate photo uploaded");
        }

        if (HasEyePhotoToUpload)
        {
            popupButton.onClick.AddListener(ClosePopup);
            popupText.text = "Camera module connected. Uploading files on disk…\nFiles uploaded successfully. Eye photograph available in Administrator Access";
            popup.SetActive(true);
            GameState.abyssPhoto = true;
            GameState.Playtest.Milestone("Eye photo uploaded");
        }

        if (admin != null && GameState.infectionPhoto && !GameState.passkeyHintSeen && !GameState.abyssPhoto)
        {
            var badge = Instantiate(notif, admin.transform, false);
            badge.name = "Unread Admin Hint";
            badge.raycastTarget = false;
            badge.gameObject.SetActive(true);
        }

        Debug.Log("Notif setting false");
        notif.gameObject.SetActive(false);
        if(!GameState.emailsRead.Contains("intro")){
            Debug.Log("Notif setting true because intro");
            notif.gameObject.SetActive(true);
        }
        if(GameState.days >= 7 && !GameState.emailsRead.Contains("medicine")){
            Debug.Log("Notif setting true because medicine");
            notif.gameObject.SetActive(true);
        }
        if(GameState.evidenceRequestDay >= 0
                    && GameState.days >= GameState.evidenceRequestDay + 2
                    && !GameState.emailsRead.Contains("photo")){
            Debug.Log("Notif setting true because photo");
            notif.gameObject.SetActive(true);
        }
    }

    /// <summary>Opens the fixed environmental reference and focuses its only control.</summary>
    public void OpenEnvironmentData()
    {
        GameSfx.Play(GameSfx.Cue.TerminalClick);
        environmentScreen.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(environmentBack.gameObject);
    }

    /// <summary>Returns from the reference screen to its terminal menu entry.</summary>
    public void CloseEnvironmentData()
    {
        GameSfx.Play(GameSfx.Cue.TerminalClick);
        environmentScreen.SetActive(false);
        EventSystem.current?.SetSelectedGameObject(environmentMenuEntry.gameObject);
    }

    public void ClosePopup()
    {
        if (popup.activeSelf) GameSfx.Play(GameSfx.Cue.TerminalClick);
        popup.SetActive(false);
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void OnClicked()
    {
        Debug.Log("Terminal hit");
        if(GameState.days > 1)
            SceneChanger.ChangeScene("Shop");
        else
            SceneChanger.ChangeScene("Contact Management");
    }  

    public void ShopClicked()
    {
        ChangeTerminalPage("Shop");
    }  

    public void ContactClicked()
    {
        ChangeTerminalPage("Contact Management");
    }

    public void AdminClicked()
    {
        ChangeTerminalPage("AdminTab");
    }

    public void LocalClicked()
    {
        ChangeTerminalPage("Local");
    }

    /// <summary>Plays the terminal click before the selected page replaces this scene.</summary>
    private static void ChangeTerminalPage(string sceneName)
    {
        GameSfx.Play(GameSfx.Cue.TerminalClick);
        SceneChanger.ChangeScene(sceneName);
    }
}
