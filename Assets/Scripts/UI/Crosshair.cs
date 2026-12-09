using UnityEngine;

namespace CountingStar.UI
{
    /// <summary>Shows or hides the aiming crosshair (its graphics are child UI objects).</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class Crosshair : MonoBehaviour
    {
        CanvasGroup group;

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            SetVisible(false);
        }

        public void SetVisible(bool visible) => group.alpha = visible ? 1f : 0f;
    }
}
