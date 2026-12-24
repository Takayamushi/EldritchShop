using EldritchShop.Shop;
using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>Shows one mark for each curio found this night.</summary>
    public sealed class FoundCuriosDisplay : MonoBehaviour
    {
        private const float Spacing = 0.6f;
        private const float Size = 0.3f;
        private const float PopSize = 0.7f;
        private const float PopSeconds = 0.3f;

        [SerializeField] private DungeonRun run;

        private Transform newest;
        private int count;
        private float popProgress = 1f;

        private void OnEnable() => run.CurioFound += AddMark;

        private void OnDisable() => run.CurioFound -= AddMark;

        private void Update()
        {
            if (popProgress >= 1f)
                return;

            popProgress = Mathf.Min(1f, popProgress + Time.deltaTime / PopSeconds);
            SetSize(newest, Mathf.Lerp(PopSize, Size, popProgress));
        }

        private void AddMark(CurioData curio)
        {
            if (newest != null)
                SetSize(newest, Size);

            newest = PlaceholderSprite.Create("Found Curio", transform, new Vector2(count * Spacing, 0f),
                new Vector2(PopSize, PopSize), CurioPickup.Color, 20).transform;
            newest.localRotation = Quaternion.Euler(0f, 0f, 45f);
            popProgress = 0f;
            count++;
        }

        private static void SetSize(Transform mark, float size) => mark.localScale = new Vector3(size, size, 1f);
    }
}
