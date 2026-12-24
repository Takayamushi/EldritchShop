using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>Shows one square for each point of health, and tints the view for a moment on each hit.</summary>
    public sealed class HealthDisplay : MonoBehaviour
    {
        private const float Spacing = 0.6f;
        private const float FlashAlpha = 0.35f;
        private const float FlashSeconds = 0.35f;

        private static readonly Vector2 ViewSize = new Vector2(40f, 20f);
        private static readonly Color FullColor = new Color(0.95f, 0.35f, 0.40f);
        private static readonly Color EmptyColor = new Color(1f, 1f, 1f, 0.15f);
        private static readonly Color FlashColor = new Color(0.8f, 0.05f, 0.1f);

        [SerializeField] private PlayerHealth health;

        private SpriteRenderer[] points;
        private SpriteRenderer flash;
        private float flashStrength;

        private void OnEnable() => health.Damaged += ShowDamage;

        private void OnDisable() => health.Damaged -= ShowDamage;

        private void Start()
        {
            points = new SpriteRenderer[health.Max];
            for (int i = 0; i < points.Length; i++)
            {
                var position = new Vector2((i - (points.Length - 1) / 2f) * Spacing, 0f);
                points[i] = PlaceholderSprite.Create("Health", transform, position, new Vector2(0.4f, 0.4f),
                    FullColor, 20);
            }

            flash = PlaceholderSprite.Create("Flash", transform, Vector2.zero, ViewSize, Color.clear, 19);
        }

        private void Update()
        {
            if (flashStrength <= 0f)
                return;

            flashStrength = Mathf.Max(0f, flashStrength - Time.deltaTime / FlashSeconds);
            Color color = FlashColor;
            color.a = FlashAlpha * flashStrength;
            flash.color = color;
        }

        private void ShowDamage()
        {
            for (int i = 0; i < points.Length; i++)
                points[i].color = i < health.Current ? FullColor : EmptyColor;
            flashStrength = 1f;
        }
    }
}
