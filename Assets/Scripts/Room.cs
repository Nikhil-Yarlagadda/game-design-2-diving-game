using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;
using System.Collections.Generic;
using TMPro;

public class Room : MonoBehaviour, IClickable
{
    public string roomName;
    public List<GameObject> roomContents;
    public Image sprite;
    public Sprite ActiveSprite;
    public Sprite InactiveSprite;
    public TMP_Text text;
    public GameObject ChatNotif;
    public GameObject ObjectNotif;
    public Transform cameraTarget;

    private Color normalTextColor = new Color(0.643f, 0.867f, 0.859f);  // #A4DDDB
    private Color activeTextColor = new Color(0.016f, 0.157f, 0.145f);  // #042825

    public GameObject DialoguePanel;
    public GameObject RegularPanel;

    

    public void OnClicked()
    {
        Debug.Log("Room clicked: " + roomName);
        SceneChanger.ChangeScene(roomName);
        //RoomManager.Instance.EnterRoom(this);

        //Transform target = cameraTarget != null ? cameraTarget : transform;
        //CameraController.Instance.MoveToRoom(target);
    }

    public void SetActiveState(bool isActive)
    {
        Debug.Log(roomName + " SetActiveState: " + isActive);

        if (roomContents != null)
            foreach (var c in roomContents)
                c.SetActive(isActive);
    }

    public void SetHovered(bool hovered)
    {
        sprite.sprite = hovered ? ActiveSprite : InactiveSprite;
        text.color = hovered ? activeTextColor : normalTextColor;
        RoomManager.Instance.hover(hovered ? text.text : "inactive");
        SetActiveState(hovered);
    }

    public void DialogueClicked()
    {
        RegularPanel.SetActive(false);
        DialoguePanel.SetActive(true);
    }

    public void DialogueEnded()
    {
        RegularPanel.SetActive(true);
        DialoguePanel.SetActive(false);
    }
}
