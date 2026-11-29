using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace DivingPrototype
{
    /// <summary>Radar minimap and the SPACE-toggled arrows that point at off-screen prospected spots.</summary>
    public sealed partial class OceanHud
    {
        private UnityEngine.UI.Image[] markers;
        private RectTransform playerDirection;
        private RectTransform minimapSweep, minimapPlayer;
        private UnityEngine.UI.Image minimapDisc, minimapBorder, minimapSweepImage;
        private TMP_Text minimapNorth, submarineDistance;
        private RectTransform prospectOverlay;
        private readonly List<(OceanTarget target, RectTransform root, UnityEngine.UI.Image arrow, TMP_Text label)> prospectMarkers = new();
        private static Sprite minimapRingSprite, minimapSweepSprite;
        private const float MinimapSweepSpeed = 45f;

        private bool MinimapBuilt => markers != null;

        public static Vector2 MinimapPosition(Vector2 offset, float range, float radius)
            => Vector2.ClampMagnitude(offset / Mathf.Max(.001f, range), 1f) * radius;

        private static Sprite CreateMinimapSprite(int size, System.Func<float, float, float> alpha)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha((x + .5f) / size - .5f, (y + .5f) / size - .5f) * 255f));
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, size);
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        private static Sprite MinimapRingSprite => minimapRingSprite != null ? minimapRingSprite : (minimapRingSprite = CreateMinimapSprite(512, (u, v) =>
        {
            const float thickness = .017f;
            float radius = Mathf.Sqrt(u * u + v * v);
            float outer = Mathf.Clamp01((.5f - radius) * 512f + .5f);
            float inner = Mathf.Clamp01((radius - (.5f - thickness)) * 512f + .5f);
            return Mathf.Min(outer, inner);
        }));

        private static Sprite MinimapSweepSprite => minimapSweepSprite != null ? minimapSweepSprite : (minimapSweepSprite = CreateMinimapSprite(256, (u, v) =>
        {
            // Figma "Seafloor UI": a narrow solid wedge (about 25 degrees) with anti-aliased straight edges.
            const float wedgeRadians = 25f * Mathf.Deg2Rad;
            float radius = Mathf.Sqrt(u * u + v * v);
            float circle = Mathf.Clamp01((.5f - radius) * 256f + .5f);
            float leadEdge = Mathf.Clamp01(-u * 256f + .5f);
            float baseEdge = Mathf.Clamp01(v * 256f + .5f);
            float trail = Mathf.Atan2(-u, v);
            if (trail <= -Mathf.PI * .5f) return 0f;
            float trailEdge = Mathf.Clamp01((wedgeRadians - trail) * radius * 256f + .5f);
            return circle * leadEdge * baseEdge * trailEdge;
        }));

        private UnityEngine.UI.Image Image(string name, Sprite sprite, float size, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image)).GetComponent<UnityEngine.UI.Image>();
            image.rectTransform.SetParent(minimapRoot, false);
            image.rectTransform.sizeDelta = Vector2.one * size;
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private TMP_Text Label(string name, float size, Vector2 position)
        {
            var text = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            text.rectTransform.SetParent(minimapRoot, false);
            text.rectTransform.sizeDelta = new Vector2(180, 24);
            text.rectTransform.anchoredPosition = position;
            text.font = font;
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.outlineWidth = .15f;
            text.outlineColor = Color.black;
            return text;
        }

        private void BuildMinimap()
        {
            // Figma renders the minimap at ~210 px in the 1440 frame (about 150 px on the 1280 HUD).
            const float TargetMinimapSize = 150f;
            float mapWidth = minimapRoot.rect.width;
            if (mapWidth > 0f)
            {
                // Keep the existing top-right corner insets while scaling the map and all of its labels down.
                float rightInset = -minimapRoot.anchoredPosition.x - mapWidth * .5f;
                float topInset = -minimapRoot.anchoredPosition.y - minimapRoot.rect.height * .5f;
                minimapRoot.localScale = Vector3.one * (TargetMinimapSize / mapWidth);
                minimapRoot.anchoredPosition = new Vector2(-(rightInset + TargetMinimapSize * .5f),
                    -(topInset + TargetMinimapSize * .5f));
            }
            float diameter = minimapRoot.rect.width;
            minimapDisc = Image("Minimap Background", OceanUiTheme.Circle, diameter - 2f, OceanUiTheme.SlotFill.WithAlpha(.8f));
            minimapSweep = Image("Minimap Sweep", MinimapSweepSprite, diameter - 5f, OceanUiTheme.Cyan.WithAlpha(.5f)).rectTransform;
            minimapSweepImage = minimapSweep.GetComponent<UnityEngine.UI.Image>();
            minimapBorder = Image("Minimap Border", MinimapRingSprite, diameter, OceanUiTheme.Cyan);
            minimapNorth = Label("Minimap North", 15, new Vector2(0, diameter * .5f + 13));
            minimapNorth.text = "N";
            minimapNorth.color = OceanUiTheme.Cyan;
            submarineDistance = Label("Submarine Distance", 16, new Vector2(0, -diameter * .5f - 17));
            submarineDistance.color = OceanUiTheme.Cyan;
            LowTint(minimapDisc, OceanUiTheme.LowOxygenFill.WithAlpha(.8f));
            LowTint(minimapSweepImage, OceanUiTheme.LowOxygenShell.WithAlpha(.5f));
            LowTint(minimapBorder, OceanUiTheme.LowOxygenShell);
            LowTint(minimapNorth, OceanUiTheme.LowOxygenShell);
            LowTint(submarineDistance, OceanUiTheme.LowOxygenShell);
            AddMinimapMarkers();
            minimapPlayer = Image("Minimap Player", OceanUiTheme.Circle, 6, OceanUiTheme.White).rectTransform;
            playerDirection = Image("Minimap Facing", OceanUiTheme.Triangle, 7, OceanUiTheme.White).rectTransform;
            playerDirection.sizeDelta = new Vector2(6, 9);
        }

        private void AddMinimapMarkers()
        {
            int start = markers?.Length ?? 0;
            System.Array.Resize(ref markers, interactions.targets.Length);
            for (int i = start; i < markers.Length; i++)
            {
                var target = interactions.targets[i];
                if (target == null) continue;
                if (target.kind == OceanTarget.TargetKind.Corpse || target.kind == OceanTarget.TargetKind.AbyssEye) continue;
                bool machine = target.kind == OceanTarget.TargetKind.MiningSpot;
                bool submarine = target.kind == OceanTarget.TargetKind.Submarine;
                markers[i] = Image(target.name + (machine ? " Machine" : "") + " Minimap Marker", submarine || machine ? squareSprite : OceanUiTheme.Circle,
                    submarine ? 7 : machine ? 6 : 4, submarine ? OceanUiTheme.Cyan : machine ? new Color(1f, .65f, .2f) : OceanUiTheme.White);
                if (submarine) markers[i].rectTransform.localRotation = Quaternion.Euler(0,0,45);
                if (machine) markers[i].gameObject.SetActive(target.HasMachine);
            }
            // Keep the home marker above overlapping item dots without changing its bearing.
            foreach (var marker in markers)
                if (marker != null && marker.name.StartsWith("Submarine")) marker.transform.SetAsLastSibling();
            if (minimapPlayer != null) minimapPlayer.SetAsLastSibling();
            if (playerDirection != null) playerDirection.SetAsLastSibling();
        }

        private void UpdateMinimap()
        {
            if (minimapSweep != null)
                minimapSweep.localRotation = Quaternion.Euler(0f, 0f, -(Time.unscaledTime * MinimapSweepSpeed) % 360f);
            float radius = Mathf.Min(minimapRoot.rect.width, minimapRoot.rect.height) * .5f - 6;
            for (int i = 0; i < markers.Length; i++)
            {
                if (markers[i] == null) continue;
                var tracked = interactions.targets[i];
                bool visible = tracked != null && tracked.isActiveAndEnabled
                    && (tracked.kind != OceanTarget.TargetKind.MiningSpot || tracked.HasMachine || tracked.HasWreck);
                markers[i].gameObject.SetActive(visible);
                if (!visible) continue;
                Vector2 offset = tracked.transform.position - interactions.transform.position;
                markers[i].rectTransform.anchoredPosition = MinimapPosition(offset, minimapRange, radius);
                var color = markers[i].color;
                color.a = offset.magnitude > minimapRange ? .65f : 1f;
                markers[i].color = color;
                if (tracked.kind == OceanTarget.TargetKind.Submarine)
                    submarineDistance.text = "Submarine  " + offset.magnitude.ToString("0") + "m";
            }
            Vector2 direction = interactions.GetComponent<FlashlightController>().AimDirection;
            playerDirection.anchoredPosition = direction * 10;
            playerDirection.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg-90);
        }

        private static readonly Vector2 ProspectMarkerSize = new Vector2(116f, 84f);
        private const float ProspectArrowSize = 48f;
        private const float ProspectScreenPadding = 8f;
        private const float ProspectRadiusHeightFraction = .29f;
        private const float ProspectLabelInset = 40f;

        private void BuildProspectMarkers()
        {
            prospectOverlay = Overlay("Prospected Spots");
            // HUD elements may cover markers, but never push them away from their radial positions.
            // Stay above the full-screen low hydrox tint so it does not dim the markers.
            prospectOverlay.SetSiblingIndex(lowGasTint.transform.GetSiblingIndex() + 1);
            prospectOverlay.pivot = Vector2.one * .5f;
            prospectOverlay.offsetMin = prospectOverlay.offsetMax = Vector2.zero;
            prospectOverlay.GetComponent<UnityEngine.UI.Image>().color = Color.clear;
            foreach (var target in interactions.targets)
            {
                if (target == null || target.kind != OceanTarget.TargetKind.MiningSpot) continue;
                var root = Panel("Prospected Spot", Vector2.zero, ProspectMarkerSize);
                root.SetParent(prospectOverlay, false);
                root.anchorMin = root.anchorMax = root.pivot = Vector2.one * .5f;
                root.GetComponent<UnityEngine.UI.Image>().color = Color.clear;
                var arrow = OceanUiTheme.Node("Direction", root).gameObject.AddComponent<UnityEngine.UI.Image>();
                arrow.sprite = OceanUiTheme.Triangle;
                arrow.color = Color.white;
                arrow.raycastTarget = false;
                arrow.rectTransform.Place(Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, Vector2.one * ProspectArrowSize);
                var label = OceanUiTheme.Text("Distance", root, font, 30f, Color.white, TextAlignmentOptions.Center);
                label.rectTransform.Place(Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, new Vector2(96f, 32f));
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.outlineWidth = .16f;
                label.outlineColor = Color.black;
                prospectMarkers.Add((target, root, arrow, label));
            }
            prospectOverlay.gameObject.SetActive(false);
        }

        private void UpdateProspectMarkers()
        {
            bool show = interactions.ProspectMarkersEnabled && !PauseManager.BlocksInput && Time.timeScale > 0f
                && !interactions.LoadoutOpen && !interactions.InsideSubmarine && !interactions.IsTransitioning
                && !SceneChanger.IsTransitioning && !interactions.Incapacitated;
            prospectOverlay.gameObject.SetActive(show);
            if (!show) return;
            Vector2 half = prospectOverlay.rect.size * .5f;
            Vector2 edge = Vector2.Max(half - (ProspectMarkerSize * .5f + Vector2.one * ProspectScreenPadding), Vector2.one);
            Vector2 player = ((Vector2)interactions.oceanCamera.WorldToViewportPoint(interactions.transform.position) * 2f - Vector2.one) * half;
            float radius = prospectOverlay.rect.height * ProspectRadiusHeightFraction;
            prospectMarkers.Sort((left, right) => left.target.DisplayedTier.CompareTo(right.target.DisplayedTier));
            foreach (var marker in prospectMarkers)
            {
                var target = marker.target;
                Vector3 viewport = interactions.oceanCamera.WorldToViewportPoint(target.transform.position);
                bool offscreen = viewport.x < 0 || viewport.x > 1 || viewport.y < 0 || viewport.y > 1;
                bool visible = target.isActiveAndEnabled && target.IsProspected && offscreen;
                marker.root.gameObject.SetActive(visible);
                if (!visible) continue;
                // Ascending tier order puts the highest visible tier on top when markers overlap.
                marker.root.SetAsLastSibling();
                Vector2 direction = ((Vector2)viewport * 2f - Vector2.one) * half - player;
                Vector2 outward = direction.normalized;
                Vector2 desired = player + outward * radius;
                marker.root.anchoredPosition = new Vector2(Mathf.Clamp(desired.x, -edge.x, edge.x),
                    Mathf.Clamp(desired.y, -edge.y, edge.y));
                marker.arrow.rectTransform.anchoredPosition = Vector2.zero;
                marker.arrow.rectTransform.localRotation = Quaternion.Euler(0, 0,
                    Mathf.Atan2(outward.y, outward.x) * Mathf.Rad2Deg - 90f);
                marker.label.rectTransform.anchoredPosition = -outward * ProspectLabelInset;
                marker.label.rectTransform.sizeDelta = new Vector2(96f, 32f);
                marker.label.alignment = TextAlignmentOptions.Center;
                float distance = Vector2.Distance(interactions.transform.position, target.transform.position);
                marker.label.text = $"{distance:0}m";
                marker.arrow.color = marker.label.color = target.TierColor;
            }
        }
    }
}
