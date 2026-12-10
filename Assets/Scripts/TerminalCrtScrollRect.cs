using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Keeps terminal content dragging aligned with the curved display.</summary>
public sealed class TerminalCrtScrollRect : ScrollRect
{
    /// <inheritdoc/>
    public override void OnBeginDrag(PointerEventData eventData)
    {
        using var mapping = new TerminalCrtCamera.PointerMapping(eventData, eventData.pressEventCamera);
        base.OnBeginDrag(eventData);
    }

    /// <inheritdoc/>
    public override void OnDrag(PointerEventData eventData)
    {
        using var mapping = new TerminalCrtCamera.PointerMapping(eventData, eventData.pressEventCamera);
        base.OnDrag(eventData);
    }
}
