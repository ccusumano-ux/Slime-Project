using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class MenuPointer : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Texture2D hand;
    static MenuPointer hovered;
    Button button;
    bool fallback;
    public static bool Pointing => hovered && hovered.button.IsInteractable();

    void Awake() => button = GetComponent<Button>();
    public void OnPointerEnter(PointerEventData e)
    {
        hovered = this;
        if (!button.IsInteractable() || GetComponentInParent<Canvas>().GetComponentInChildren<SlimeCursor>()) return;
        fallback = true;
        Cursor.SetCursor(hand, new Vector2(8, 2), CursorMode.Auto);
    }
    public void OnPointerExit(PointerEventData e) => ResetPointer();
    void OnDisable() => ResetPointer();
    void ResetPointer()
    {
        if (hovered == this) hovered = null;
        if (fallback) Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        fallback = false;
    }
}
