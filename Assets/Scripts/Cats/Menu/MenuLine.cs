using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SixtyFun.Cats.Menu
{
    /// <summary>One line of the menu or of a panel. Focus = amber bar, amber icon and a slightly bigger line, never colour alone.</summary>
    public class MenuLine : MonoBehaviour, IPointerEnterHandler, IPointerMoveHandler
    {
        const float FocusTime = 0.1f;
        public Selectable target;
        public Image accent, icon, back;
        public Text label;
        public float grow = 0.05f;
        public Color rest = Color.white, lit = Color.white;
        float k;

        /// <summary>The menu says whether the mouse is in use: a panel that opens under a resting cursor must not steal the focus.</summary>
        public static System.Func<bool> MouseLeads;

        public bool Focused => EventSystem.current != null && target != null && EventSystem.current.currentSelectedGameObject == target.gameObject;

        public void OnPointerEnter(PointerEventData e) => Take();
        public void OnPointerMove(PointerEventData e) => Take();
        void Take() { if (!Focused && (MouseLeads == null || MouseLeads()) && target.IsInteractable()) EventSystem.current.SetSelectedGameObject(target.gameObject); }

        void OnEnable() { k = 0f; Show(); }

        void Update()
        {
            float to = Focused ? 1f : 0f;
            if (k == to) return;
            k = Mathf.MoveTowards(k, to, Time.unscaledDeltaTime / FocusTime); Show();
        }

        void Show()
        {
            transform.localScale = Vector3.one * (1f + grow * k);
            if (accent != null) accent.rectTransform.sizeDelta = new Vector2(5f * k, accent.rectTransform.sizeDelta.y);
            if (icon != null) icon.color = Color.Lerp(CatsUi.Charcoal, CatsUi.Ink(CatsUi.Brick), k);
            if (back != null) back.color = Color.Lerp(rest, lit, k);
        }
    }
}
