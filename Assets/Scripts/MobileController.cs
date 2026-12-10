using UnityEngine;
using UnityEngine.EventSystems;

public class MobileController : MonoBehaviour,
    IPointerDownHandler,
    IPointerUpHandler,
    IDragHandler,
    IInitializePotentialDragHandler
{
    public enum ControlType
    {
        Joystick,
        Jump,
        Shoot
    }

    [Header("References")]
    public PlayerMovement player;
    public ControlType controlType;

    [Header("Joystick")]
    public RectTransform handle;
    public float movementRange = 60f;

    private RectTransform rectTransform;
    private bool isPressed;
    private int activePointerId;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();

        if (player == null)
            player = FindAnyObjectByType<PlayerMovement>();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (isPressed || player == null || Time.timeScale == 0f)
            return;

        isPressed = true;
        activePointerId = eventData.pointerId;


        switch (controlType)
        {
            case ControlType.Joystick:
                UpdateJoystick(eventData);
                break;

            case ControlType.Jump:
                player.MobileJump();
                break;

            case ControlType.Shoot:
                player.MobileShoot();
                break;
        }
    }

    public void OnInitializePotentialDrag(PointerEventData eventData)
    {
        eventData.useDragThreshold = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isPressed || eventData.pointerId != activePointerId || player == null)
            return;

        if (controlType == ControlType.Joystick)
            UpdateJoystick(eventData);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (isPressed && eventData.pointerId == activePointerId) ResetControl();
    }

    void OnDisable()
    {
        ResetControl();
    }

    void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus) ResetControl();
    }

    public void ResetControl()
    {
        isPressed = false;

        if (controlType != ControlType.Joystick)
            return;

        if (player != null)
            player.SetMobileMove(0f);

        if (handle != null)
            handle.anchoredPosition = Vector2.zero;
    }

    public static float HorizontalInput(float localX, Rect rect, float travel)
    {
        float radius = Mathf.Max(1f, Mathf.Min(travel, rect.width * .5f));
        float value = Mathf.Clamp((localX - rect.center.x) / radius, -1f, 1f);
        const float deadZone = .08f;
        return Mathf.Abs(value) <= deadZone ? 0f
            : Mathf.Sign(value) * (Mathf.Abs(value) - deadZone) / (1f - deadZone);
    }
    void UpdateJoystick(PointerEventData eventData)
    {
        if (rectTransform == null || player == null)
            return;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rectTransform,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 localPoint))
            return;

        // Local coordinates are relative to the pivot, which is bottom-left
        // in the saved scenes. Subtract the actual rect centre for equal travel.
        float horizontal = HorizontalInput(localPoint.x, rectTransform.rect, movementRange);
        player.SetMobileMove(horizontal);

        if (handle != null)
        {
            handle.anchoredPosition = new Vector2(
                horizontal * movementRange,
                0f
            );
        }
    }
}
