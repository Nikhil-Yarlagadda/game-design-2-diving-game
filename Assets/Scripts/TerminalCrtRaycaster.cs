using System.Collections.Generic;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Tests terminal controls at the source coordinates displayed under the pointer.</summary>
public sealed class TerminalCrtRaycaster : GraphicRaycaster
{
    /// <inheritdoc/>
    public override void Raycast(PointerEventData eventData, List<RaycastResult> resultAppendList)
    {
        using var mapping = new TerminalCrtCamera.PointerMapping(eventData, eventCamera);
        if (mapping.IsOnGlass)
            base.Raycast(eventData, resultAppendList);
    }
}
