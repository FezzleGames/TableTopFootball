using System;
using UnityEngine;
using UnityEngine.EventSystems;

// Lets a menu row (or one of its arrows) react to the mouse:
// pointing at it selects it, clicking uses it
public class MenuRowHandler : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    public Action onHover;

    // true for the right mouse button
    public Action<bool> onClick;

    public void OnPointerEnter(PointerEventData eventData)
    {
        onHover?.Invoke();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Middle)
            return;

        onClick?.Invoke(eventData.button == PointerEventData.InputButton.Right);
    }
}
