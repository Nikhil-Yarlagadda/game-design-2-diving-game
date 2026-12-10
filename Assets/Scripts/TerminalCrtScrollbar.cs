using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Keeps a terminal scrollbar handle aligned with the curved display while dragging.</summary>
public sealed class TerminalCrtScrollbar : Scrollbar
{
    /// <inheritdoc/>
    public override void OnDrag(PointerEventData eventData)
    {
        // Press and drag start use the press raycast's already mapped screen position.
        using var mapping = new TerminalCrtCamera.PointerMapping(eventData, eventData.pressEventCamera);
        base.OnDrag(eventData);
    }
}
