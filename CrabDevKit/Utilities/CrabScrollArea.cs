using UnityEngine;
using UnityEngine.UI;

namespace CrabDevKit.Utilities;

internal static class CrabScrollArea
{
    /// <summary>The game places a list beside its scrollbar with a layout group, which also moves the list back to the top whenever anything in it changes.</summary>
    public static void KeepPosition(Transform scrollArea)
    {
        HorizontalLayoutGroup layout = scrollArea.GetComponent<HorizontalLayoutGroup>();
        if (layout == null || !layout.enabled)
            return;

        layout.enabled = false;
        ScrollRect scroll = scrollArea.GetComponent<ScrollRect>();
        RectTransform scrollBar = scroll.verticalScrollbar.GetComponent<RectTransform>();
        float scrollBarWidth = scrollBar.GetComponent<LayoutElement>().preferredWidth;

        scrollBar.anchorMin = Vector2.right;
        scrollBar.anchorMax = Vector2.one;
        scrollBar.offsetMin = new(-scrollBarWidth, 0f);
        scrollBar.offsetMax = Vector2.zero;

        float height = scroll.content.sizeDelta.y;
        scroll.content.anchorMin = Vector2.up;
        scroll.content.anchorMax = Vector2.one;
        scroll.content.offsetMin = new(0f, -height);
        scroll.content.offsetMax = new(-scrollBarWidth, 0f);
    }
}