using TMPro;
using UnityEngine;

namespace RiseToGlory.Game
{
    /// <summary>
    /// Fades (and optionally slides) a UI element in. Uses unscaled time, never blocks raycasts, so the element can be
    /// clicked or keyed the moment it exists. Only slide elements that are not positioned by a layout group.
    /// </summary>
    public class SlideIn : MonoBehaviour
    {
        public float delay;
        public float duration = 0.22f;
        public Vector2 offset = new Vector2(0, -14);

        CanvasGroup group;
        RectTransform rt;
        Vector2 home;
        float t;

        void Start()
        {
            if (!TryGetComponent(out group)) group = gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = true;
            group.interactable = true;
            rt = transform as RectTransform;
            if (rt != null) home = rt.anchoredPosition;
            Apply(0);
        }

        void Update()
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01((t - delay) / duration);
            Apply(k);
            if (k >= 1) Destroy(this);
        }

        void Apply(float k)
        {
            float e = 1 - Mathf.Pow(1 - k, 3);   // ease out
            if (group != null) group.alpha = e;
            if (rt != null && offset != Vector2.zero) rt.anchoredPosition = home + offset * (1 - e);
        }

        void OnDestroy()
        {
            if (group != null) group.alpha = 1;
            if (rt != null && offset != Vector2.zero) rt.anchoredPosition = home;
        }
    }

    /// <summary>Counts a number up (or down) on a label, e.g. a rating that just rose.</summary>
    public class CountUp : MonoBehaviour
    {
        public TextMeshProUGUI label;
        public int from, to;
        public string format = "{0}";
        public float duration = 0.6f;
        public float delay = 0.25f;
        float t;

        void Start() => Show(from);

        void Update()
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01((t - delay) / duration);
            float e = 1 - Mathf.Pow(1 - k, 2);
            Show(Mathf.RoundToInt(Mathf.Lerp(from, to, e)));
            if (k >= 1) Destroy(this);
        }

        void Show(int v) { if (label != null) label.text = string.Format(format, v); }
    }

    public static class Motion
    {
        /// <summary>Slide the screen in and fade its sections in one after another.</summary>
        public static void EnterScreen(Transform screenRoot, int firstNewChild, float step = 0.04f)
        {
            if (screenRoot == null || screenRoot.childCount <= firstNewChild) return;
            var page = screenRoot.GetChild(firstNewChild);
            page.gameObject.AddComponent<SlideIn>();           // the page itself isn't laid out, so it can slide
            Stagger(page, step);
        }

        /// <summary>Fade each child in, <paramref name="step"/> seconds apart (fade only: children may be laid out).</summary>
        public static void Stagger(Transform container, float step = 0.04f)
        {
            for (int i = 0; i < container.childCount; i++)
            {
                var s = container.GetChild(i).gameObject.AddComponent<SlideIn>();
                s.delay = i * step;
                s.offset = Vector2.zero;
                s.duration = 0.18f;
            }
        }
    }
}
