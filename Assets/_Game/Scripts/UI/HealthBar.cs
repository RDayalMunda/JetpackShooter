using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// Floats above a fighter's head for a few seconds after they were hurt. It is part of the
    /// world, so walls hide it.
    /// </summary>
    public class HealthBar : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] Fighter fighter;
        [SerializeField] GameObject bar;
        [Tooltip("Stretched along its width. Its parent sits at the left end of the bar.")]
        [SerializeField] Transform fillPivot;
        [SerializeField] Renderer fill;
        [SerializeField] float showSeconds = 3f;
        [SerializeField] Color healthyColor = new Color(0.35f, 0.9f, 0.4f);
        [SerializeField] Color hurtColor = new Color(1f, 0.25f, 0.2f);
        [Tooltip("Beyond this distance it grows, to stay readable.")]
        [SerializeField] float normalDistance = 8f;
        [SerializeField] float maxGrowth = 3f;

        Health health;
        MaterialPropertyBlock block;
        Camera view;
        float shownFor;

        void Awake()
        {
            health = fighter.GetComponent<Health>();
            block = new MaterialPropertyBlock();
            bar.SetActive(false);
        }

        void OnEnable() => health.Damaged += OnDamaged;
        void OnDisable() => health.Damaged -= OnDamaged;

        void OnDamaged(DamageInfo damage) => shownFor = showSeconds;

        void LateUpdate()
        {
            shownFor = fighter.IsInPlay ? shownFor - Time.deltaTime : 0f;
            bool show = shownFor > 0f && !fighter.IsUnseen;
            if (bar.activeSelf != show) bar.SetActive(show);
            if (!show) return;

            if (view == null) view = Camera.main;
            if (view == null) return;
            float distance = Vector3.Distance(view.transform.position, transform.position);
            bar.transform.rotation = view.transform.rotation;
            bar.transform.localScale = Vector3.one * Mathf.Clamp(distance / normalDistance, 1f, maxGrowth);

            float fraction = health.Current / health.Max;
            fillPivot.localScale = new Vector3(fraction, 1f, 1f);
            block.SetColor(BaseColor, Color.Lerp(hurtColor, healthyColor, fraction));
            fill.SetPropertyBlock(block);
        }
    }
}
