using DivingPrototype;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Theme = DivingPrototype.OceanUiTheme;

/// <summary>Builds scene-owned story pages on a 1440 by 1024 design surface.</summary>
internal static class StoryScreens
{
    /// <summary>Fits the page to the display and intercepts world clicks until dismissal.</summary>
    private static RectTransform Page(string name, bool black = false)
    {
        var host = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = host.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        var scaler = host.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1440, 1024);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var background = host.AddComponent<Image>();
        if (black) background.color = Color.black;
        else background.sprite = TitleScreenUI.GetBackdropGradient();
        host.AddComponent<EventTrigger>();
        return (RectTransform)host.transform;
    }

    /// <summary>Places a single heading between cyan rules.</summary>
    private static void Banner(RectTransform page, string title, bool compact)
    {
        var box = Theme.Box("Banner", page, Theme.Navy.WithAlpha(.9f), null, 10);
        box.rectTransform.Place(Vector2.one * .5f, Vector2.one * .5f,
            new Vector2(0, compact ? 436 : 383), compact ? new Vector2(640, 112) : new Vector2(940, 150));
        Theme.HorizontalRules(box.rectTransform, Theme.Cyan, 3);
        Theme.Text("Heading", box.transform, Theme.Font(null), compact ? 64 : 78, Color.white,
            TextAlignmentOptions.Center, title).rectTransform.Fill();
    }

    /// <summary>Anchors the page action to the lower right edge of the screen.</summary>
    private static void ActionButton(RectTransform page, string caption, float width, UnityEngine.Events.UnityAction action)
    {
        var button = Theme.Button(caption, page, Theme.Font(null), 48, Theme.ButtonStyle.Outline, action, 10);
        ((RectTransform)button.transform).Place(Vector2.right, Vector2.right, new Vector2(-30, 40), new Vector2(width, 88));
        button.image.color = Theme.Cyan.WithAlpha(.14f);
        Theme.HoverPalette(button, button.image.color, Theme.Cyan, Theme.Cyan,
            Theme.Cyan.WithAlpha(.8f), Color.white, Theme.Navy);
    }

    /// <summary>Shows the authored ending and advances to the shared credits page.</summary>
    internal static void ShowEnding(bool recovered, string story)
    {
        var page = Page("Ending Screen");
        Banner(page, recovered ? "CONTRACT COMPLETED" : "CONSUMED BY THE DEEP", false);
        var body = Theme.Text("Story", page, Theme.Font(null), 40, Theme.Cyan, TextAlignmentOptions.TopLeft, story);
        body.rectTransform.Place(Vector2.one * .5f, new Vector2(.5f, 1), new Vector2(0, 260), new Vector2(1180, 615));
        body.fontSizeMax = 40;
        body.fontSizeMin = 28;
        body.enableAutoSizing = true;
        ActionButton(page, "CREDITS", 466, () =>
        {
            Object.Destroy(page.gameObject);
            ShowCredits(true);
        });
    }

    /// <summary>Returns to the current menu or leaves a completed game through the save manager.</summary>
    internal static void ShowCredits(bool afterEnding)
    {
        var page = Page("Credits Screen");
        Banner(page, "CREDITS", true);
        var font = Theme.Font(null);
        var center = Vector2.one * .5f;
        Theme.Text("Thanks", page, font, 48, Theme.Cyan, TextAlignmentOptions.Center, "Thanks for playing!")
            .rectTransform.Place(center, center, new Vector2(0, 345), new Vector2(720, 64));
        var frame = Theme.Box("Team", page, Color.clear, Theme.Cyan, 10, 5);
        frame.rectTransform.Place(center, center, new Vector2(0, -78), new Vector2(682, 758));
        var team = new[]
        {
            ("Producer", "Hengyu Mei"),
            ("Designer, Writing", "Penelope Krasteva"),
            ("Submarine gameplay engineer", "Nikhil Yarlagadda"),
            ("Diving gameplay engineer", "Zhenning Yang"),
            ("Art", "Livi Marth"),
            ("UI/UX, Audio, Music", "Adeline Chuala")
        };
        for (int i = 0; i < team.Length; i++)
        {
            var (role, name) = team[i];
            Theme.Text("Role", frame.transform, font, 48, Theme.Cyan, TextAlignmentOptions.Center, role)
                .rectTransform.Place(center, center, new Vector2(0, 330 - i * 120), new Vector2(660, 60));
            Theme.Text("Name", frame.transform, font, 36, Theme.Cyan, TextAlignmentOptions.Center, name)
                .rectTransform.Place(center, center, new Vector2(0, 270 - i * 120), new Vector2(660, 50));
        }
        ActionButton(page, "EXIT", 290, () =>
        {
            if (afterEnding) SaveManager.ReturnToTitleMenu();
            else Object.Destroy(page.gameObject);
        });
    }

    /// <summary>Holds the sample distribution cutscene over the interior until Continue.</summary>
    internal static void ShowFungus()
    {
        var page = Page("Fungus Cutscene", true);
        var center = Vector2.one * .5f;
        var frame = Theme.Box("Sample", page, Color.black, Theme.Cyan, 20, 3);
        frame.rectTransform.Place(center, center, new Vector2(0, 257), new Vector2(322, 252));
        var icon = Theme.Node("Fungus", frame.transform).Fill(10, 10, 10, 10).gameObject.AddComponent<Image>();
        icon.sprite = Theme.ItemIcon(ItemCatalog.Fungus);
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        const string story = "You break the Full-Grown\nFungus Sample into five pieces\nand place one in each room of\nthe submarine.";
        Theme.Text("Story", page, Theme.Font(null), 64, Theme.Cyan, TextAlignmentOptions.Center, story)
            .rectTransform.Place(center, center, new Vector2(0, -78), new Vector2(980, 330));
        ActionButton(page, "CONTINUE", 266, () => Object.Destroy(page.gameObject));
    }
}
