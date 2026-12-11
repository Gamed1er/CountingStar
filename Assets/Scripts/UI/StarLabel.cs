using TMPro;
using UnityEngine;

namespace CountingStar.UI
{
    /// <summary>
    /// Text box shown beside a point in the sky: a title with an optional small subtitle.
    /// Call <see cref="Show"/> every frame while it should be visible, and <see cref="Hide"/> otherwise;
    /// it pops in, follows the direction, and fades out where it was.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class StarLabel : MonoBehaviour
    {
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text subtitle;
        [Tooltip("Offset from the star, in reference-resolution pixels.")]
        [SerializeField] Vector2 offset = new(44f, 0f);
        [SerializeField] float fadeSpeed = 8f;
        [SerializeField, Range(0f, 1f)] float popStartScale = 0.85f;

        CanvasGroup group;
        Canvas canvas;
        Camera viewCamera;
        Vector3 direction;
        bool visible;

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            canvas = GetComponentInParent<Canvas>();
            group.blocksRaycasts = false;
            group.interactable = false;
            group.alpha = 0f;
        }

        /// <param name="worldDirection">Direction from the camera to the star.</param>
        public void Show(string titleText, string subtitleText, Camera camera, Vector3 worldDirection)
        {
            if (!visible || title.text != titleText)
            {
                title.text = titleText;
                subtitle.text = subtitleText;
                subtitle.gameObject.SetActive(!string.IsNullOrEmpty(subtitleText));
                group.alpha = 0f; // pop in again for a different star
            }
            visible = true;
            viewCamera = camera;
            direction = worldDirection;
        }

        public void Hide() => visible = false;

        void LateUpdate()
        {
            group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, fadeSpeed * Time.deltaTime);
            if (group.alpha <= 0f) return;

            Vector3 screen = viewCamera.WorldToScreenPoint(viewCamera.transform.position + direction * 100f);
            if (screen.z <= 0f) { group.alpha = 0f; return; } // turned away while fading out
            transform.position = new Vector3(screen.x, screen.y) + (Vector3)(offset * canvas.scaleFactor);
            transform.localScale = Vector3.one * Mathf.Lerp(popStartScale, 1f, group.alpha);
        }
    }
}
