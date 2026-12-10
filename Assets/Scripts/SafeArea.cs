
using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class SafeArea : MonoBehaviour
{
    private RectTransform panel;
    private Rect lastSafeArea;
    private Vector2Int lastScreenSize;

    void Awake()
    {
        panel = GetComponent<RectTransform>();
        ApplySafeArea();
    }

    void Update()
    {
        if (VisibleSafeArea() != lastSafeArea ||
            Screen.width != lastScreenSize.x ||
            Screen.height != lastScreenSize.y)
        {
            ApplySafeArea();
        }
    }

    static Rect VisibleSafeArea()
    {
        return ComfortableArea(Screen.safeArea, Screen.width, Screen.height);
    }

    public static Rect ComfortableArea(Rect reported, int width, int height)
    {
        if (width <= 0 || height <= 0) return new Rect();
        if (reported.width <= 0 || reported.height <= 0 || reported.xMin < 0 ||
            reported.yMin < 0 || reported.xMax > width || reported.yMax > height)
            reported = new Rect(0, 0, width, height);

        // Remote can report the full editor viewport instead of phone cutouts.
        // Reserve symmetric thumb/notch margins on wide landscape screens;
        // keep any larger hardware-reported safe inset on an actual device.
        float shortSide = Mathf.Min(width, height);
        float side = shortSide * (width >= height * 1.9f ? .14f : .04f);
        float vertical = shortSide * .03f;
        float left = Mathf.Max(reported.xMin, side);
        float right = Mathf.Min(reported.xMax, width - side);
        float bottom = Mathf.Max(reported.yMin, vertical);
        float top = Mathf.Min(reported.yMax, height - vertical);
        return Rect.MinMaxRect(left, bottom, right, top);
    }
    void ApplySafeArea()
    {
        if (Screen.width <= 0 || Screen.height <= 0)
            return;

        Rect safeArea = VisibleSafeArea();

        lastSafeArea = safeArea;
        lastScreenSize = new Vector2Int(
            Screen.width,
            Screen.height
        );

        Vector2 anchorMin = safeArea.position;
        Vector2 anchorMax = safeArea.position + safeArea.size;

        anchorMin.x /= Screen.width;
        anchorMin.y /= Screen.height;

        anchorMax.x /= Screen.width;
        anchorMax.y /= Screen.height;

        panel.anchorMin = anchorMin;
        panel.anchorMax = anchorMax;

        panel.offsetMin = Vector2.zero;
        panel.offsetMax = Vector2.zero;
    }
}

