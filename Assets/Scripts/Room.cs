using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;
using System.Collections.Generic;

public class Room : MonoBehaviour, IClickable
{
    public string roomName;
    public List<GameObject> roomContents;
    public SpriteRenderer backgroundSprite;
    public Transform cameraTarget; // NEW — drag the CameraTarget child here, or leave empty to use this room's own position

    public Color inactiveColor = Color.gray;
    public Color activeColor = Color.white;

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
        backgroundSprite.color = hovered ? activeColor : inactiveColor;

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
