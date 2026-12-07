using UnityEngine;
using UnityEngine.SceneManagement;
using DivingPrototype;

/// <summary>Frames the title screen's scene-owned copy of the ocean scenery.</summary>
[RequireComponent(typeof(Camera))]
internal sealed class TitleOceanBackdrop : MonoBehaviour
{
    [SerializeField] private GameObject scenery;
    [SerializeField] private Material terrainMaterial;
    [SerializeField, Tooltip("The entire camera view stays inside this rectangle, clear of the Abyss.")]
    private Rect viewingArea;

    private const float DriftRadius = 1.1f;
    private const float DriftSpeed = .18f;
    private const float PreferredHalfHeight = 11f;

    private Camera view;
    private GameObject ocean;
    private Material lighting;
    private Vector2 framing, noiseOffset;
    private float startTime;

    /// <summary>Loads presentation-only scenery and chooses a random frame without advancing gameplay randomness.</summary>
    private void Awake()
    {
        view = GetComponent<Camera>();
        ocean = Instantiate(scenery);
        SceneManager.MoveGameObjectToScene(ocean, gameObject.scene);
        lighting = new Material(terrainMaterial) { name = "Title Ocean Lighting" };
        lighting.SetFloat("_AmbientBrightness", .05f);
        lighting.SetFloat("_BeamIntensity", 0f);
        lighting.SetFloat("_SpillIntensity", 0f);
        lighting.SetFloat("_PlayerHaloStrength", 0f);

        var properties = new MaterialPropertyBlock();
        foreach (var renderer in ocean.GetComponentsInChildren<SpriteRenderer>())
        {
            renderer.sharedMaterial = lighting;
            if (!renderer.TryGetComponent<OceanTerrainSprite>(out var terrain)) continue;
            terrain.WriteProperties(renderer, properties);
            renderer.SetPropertyBlock(properties);
        }

        var random = new System.Random();
        framing = new Vector2((float)random.NextDouble(), (float)random.NextDouble());
        noiseOffset = new Vector2(random.Next(10, 1000), random.Next(10, 1000));
        startTime = Time.unscaledTime;
        UpdateFrame();
    }

    /// <summary>Moves the camera smoothly while keeping the full viewport inside the safe rectangle at any aspect ratio.</summary>
    private void UpdateFrame()
    {
        float aspect = view.aspect;
        var halfArea = viewingArea.size * .5f - Vector2.one * DriftRadius;
        view.orthographicSize = Mathf.Min(PreferredHalfHeight, halfArea.y, halfArea.x / aspect);
        var margins = new Vector2(view.orthographicSize * aspect, view.orthographicSize) + Vector2.one * DriftRadius;
        var min = viewingArea.min + margins;
        var max = viewingArea.max - margins;

        float elapsed = Time.unscaledTime - startTime;
        float offset = elapsed * DriftSpeed;
        float x = Mathf.Clamp01(Mathf.PerlinNoise(noiseOffset.x + offset, noiseOffset.y));
        float y = Mathf.Clamp01(Mathf.PerlinNoise(noiseOffset.x, noiseOffset.y + offset));
        var drift = new Vector2(x * 2f - 1f, y * 2f - 1f) * DriftRadius;
        var center = new Vector2(Mathf.Lerp(min.x, max.x, framing.x), Mathf.Lerp(min.y, max.y, framing.y)) + drift;
        transform.position = new Vector3(center.x, center.y, transform.position.z);
        lighting.SetFloat("_OceanTime", elapsed);
    }

    /// <summary>Updates the camera after changes to its viewport and to the backdrop animation.</summary>
    private void LateUpdate() => UpdateFrame();

    /// <summary>Releases the scene's scenery and its material instance.</summary>
    private void OnDestroy()
    {
        if (ocean != null) Destroy(ocean);
        if (lighting != null) Destroy(lighting);
    }
}
