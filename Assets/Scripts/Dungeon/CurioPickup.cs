using EldritchShop.Shop;
using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>A curio lying in the dungeon. They all look the same, because none is identified yet.</summary>
    public sealed class CurioPickup : MonoBehaviour
    {
        public static readonly Color Color = new Color(0.55f, 0.85f, 0.95f);

        private const float Size = 0.4f;
        private const float HoverHeight = 0.08f;
        private const float HoversPerSecond = 0.6f;

        private Transform body;

        public CurioData Curio { get; private set; }

        public static CurioPickup Create(CurioData curio, Vector3 position, Transform parent)
        {
            var pickup = new GameObject("Curio").AddComponent<CurioPickup>();
            pickup.Curio = curio;
            pickup.transform.SetParent(parent, false);
            pickup.transform.position = position;
            pickup.body = PlaceholderSprite.Create("Body", pickup.transform, Vector2.zero, new Vector2(Size, Size),
                Color, 8).transform;
            pickup.body.localRotation = Quaternion.Euler(0f, 0f, 45f);
            return pickup;
        }

        private void Update() => body.localPosition =
            new Vector3(0f, HoverHeight * Mathf.Sin(Time.time * HoversPerSecond * 2f * Mathf.PI), 0f);
    }
}
