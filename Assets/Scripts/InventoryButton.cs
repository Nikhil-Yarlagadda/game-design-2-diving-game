using UnityEngine;
using UnityEngine.SceneManagement;

public class InventoryButton : MonoBehaviour
{
    private static bool loading = false;
    internal static bool IsLoading => loading;

    public static bool IsOpen
    {
        get { return loading || SceneManager.GetSceneByName("InteriorInventory").isLoaded; }
    }

    public void Open()
    {
        if (IsOpen) return;

        GameSfx.Play(GameSfx.Cue.TerminalClickOption2);
        loading = true;
        AsyncOperation op = SceneManager.LoadSceneAsync("InteriorInventory", LoadSceneMode.Additive);
        op.completed += _ => loading = false;
    }
}
