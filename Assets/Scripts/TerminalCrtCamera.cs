using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Opts a terminal camera into the CRT pass and supplies its display mapping to the UI.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class TerminalCrtCamera : MonoBehaviour
{
    private static readonly int Curvature = Shader.PropertyToID("_Curvature");

    [SerializeField] private Material material;

    public Material Material => material;

    /// <summary>Maps a displayed position to its source position, even outside the visible glass.</summary>
    private bool MapScreenPoint(Rect viewport, Vector2 screenPoint, out Vector2 sourcePoint)
    {
        Vector2 relative = screenPoint - viewport.min;
        Vector2 point = new Vector2(relative.x / viewport.width, relative.y / viewport.height) * 2f - Vector2.one;
        // Match the shader's stable warp. Glitch bands and color offsets never affect input.
        float curvature = Mathf.Clamp(material.GetFloat(Curvature), 0f, 0.08f);
        Vector2 warped = new(
            point.x * (1f + curvature * (0.25f + point.y * point.y)),
            point.y * (1f + curvature * (0.25f + point.x * point.x)));
        sourcePoint = viewport.min + Vector2.Scale(viewport.size, (warped + Vector2.one) * 0.5f);
        return Mathf.Abs(warped.x) <= 1f && Mathf.Abs(warped.y) <= 1f && viewport.Contains(screenPoint);
    }

    /// <summary>Temporarily maps the pointer for one terminal handler and restores it for other UI.</summary>
    internal readonly struct PointerMapping : IDisposable
    {
        private readonly PointerEventData pointer;
        private readonly Vector2 originalPosition;

        public bool IsOnGlass { get; }

        /// <summary>Maps through an active CRT camera, or leaves normal pointer handling in effect.</summary>
        public PointerMapping(PointerEventData pointer, Camera camera)
        {
            this.pointer = pointer;
            originalPosition = pointer.position;
            IsOnGlass = true;
            if (camera != null && camera.TryGetComponent(out TerminalCrtCamera crt) &&
                crt.isActiveAndEnabled && crt.Material != null)
            {
                IsOnGlass = crt.MapScreenPoint(camera.pixelRect, originalPosition, out Vector2 sourcePoint);
                pointer.position = sourcePoint;
            }
        }

        /// <summary>Restores the original screen position before input processing continues.</summary>
        public void Dispose() => pointer.position = originalPosition;
    }
}
