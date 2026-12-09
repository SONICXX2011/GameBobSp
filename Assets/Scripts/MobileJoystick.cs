using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Virtual joystick (bottom-left). Reads drags via IPointer handlers.
/// Static Value is consumed by PlayerController (x = strafe, y = forward, up = +1).
/// JumpQueued is set by the on-screen jump button and consumed by PlayerController.
/// </summary>
public class MobileJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public static Vector2 Value;
    public static bool JumpQueued;

    public RectTransform knob;
    public float radius = 42f;

    RectTransform baseRect;

    void Start()
    {
        baseRect = GetComponent<RectTransform>();
    }

    public void OnPointerDown(PointerEventData eventData) { Handle(eventData); }
    public void OnDrag(PointerEventData eventData) { Handle(eventData); }

    void Handle(PointerEventData eventData)
    {
        if (baseRect == null) baseRect = GetComponent<RectTransform>();
        Vector2 local;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(baseRect, eventData.position, eventData.pressEventCamera, out local))
        {
            if (local.magnitude > radius) local = local.normalized * radius;
            if (knob != null) knob.anchoredPosition = local;
            Value = new Vector2(local.x / radius, local.y / radius);
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        Value = Vector2.zero;
        if (knob != null) knob.anchoredPosition = Vector2.zero;
    }
}
