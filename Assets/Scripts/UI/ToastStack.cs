using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace CountingStar.UI
{
    /// <summary>
    /// Short messages that slide in, stay for a moment and fade out. The newest is at the bottom
    /// and pushes older ones up. Copies <see cref="template"/>, an inactive child anchored where
    /// the bottom message should sit.
    /// </summary>
    public class ToastStack : MonoBehaviour
    {
        [SerializeField] RectTransform template;
        [SerializeField] int maxItems = 5;
        [SerializeField] float holdSeconds = 3f;
        [SerializeField] float fadeInSeconds = 0.25f;
        [SerializeField] float fadeOutSeconds = 0.6f;
        [Tooltip("Where a message starts, relative to its resting place.")]
        [SerializeField] Vector2 slideFrom = new(80f, 0f);
        [SerializeField] float spacing = 10f;
        [Tooltip("How fast older messages move up to make room (higher = snappier).")]
        [SerializeField] float stackSharpness = 14f;

        class Item
        {
            public RectTransform Rect;
            public CanvasGroup Group;
            public float Age, StackY;
        }

        readonly List<Item> items = new(); // newest first

        void Awake() => template.gameObject.SetActive(false);

        public void Show(string message)
        {
            RectTransform rect = Instantiate(template, template.parent);
            rect.GetComponentInChildren<TMP_Text>(true).text = message;
            var group = rect.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            rect.gameObject.SetActive(true);
            items.Insert(0, new Item { Rect = rect, Group = group });
            while (items.Count > maxItems) RemoveAt(items.Count - 1);
        }

        void Update()
        {
            float lifetime = fadeInSeconds + holdSeconds + fadeOutSeconds;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                items[i].Age += Time.deltaTime;
                if (items[i].Age >= lifetime) RemoveAt(i);
            }

            float y = 0f;
            foreach (Item item in items)
            {
                float fadeIn = Mathf.SmoothStep(0f, 1f, item.Age / fadeInSeconds);
                float fadeOut = Mathf.Clamp01((lifetime - item.Age) / fadeOutSeconds);
                item.Group.alpha = fadeIn * fadeOut;
                item.StackY = Mathf.Lerp(item.StackY, y, 1f - Mathf.Exp(-stackSharpness * Time.deltaTime));
                item.Rect.anchoredPosition = template.anchoredPosition + new Vector2(0f, item.StackY) + slideFrom * (1f - fadeIn);
                y += item.Rect.rect.height + spacing;
            }
        }

        void RemoveAt(int index)
        {
            Destroy(items[index].Rect.gameObject);
            items.RemoveAt(index);
        }
    }
}
