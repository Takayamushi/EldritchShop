using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>
    /// Hurts on contact and moves by its pattern. Placeholder art: it bounces on the beat, and its eyes look
    /// to where it goes next, or are half shut when it is about to rest.
    /// </summary>
    public sealed class Enemy : MonoBehaviour
    {
        private const float BodySize = 0.75f;
        private const float BounceSeconds = 0.2f;
        private const float VanishSeconds = 0.35f;

        private static readonly Color RouteColor = new Color(0.75f, 0.35f, 0.85f);
        private static readonly Color FollowColor = new Color(0.95f, 0.5f, 0.25f);
        private static readonly Color PupilColor = new Color(0.1f, 0.05f, 0.15f);

        private readonly Transform[] eyes = new Transform[2];
        private readonly Transform[] pupils = new Transform[2];
        private DungeonMap map;
        private Transform body;
        private SpriteRenderer burst;
        private Vector3 slideFrom;
        private Vector3 slideTo;
        private float slideSeconds;
        private float slideProgress = 1f;
        private float bounceProgress = 1f;
        private float vanishProgress;
        private bool isVanishing;

        /// <summary>The tile the enemy is on. It changes at once, while the sprite slides to it.</summary>
        public Vector2Int Cell { get; private set; }

        /// <summary>Where it is whenever the player enters the room.</summary>
        public Vector2Int StartCell { get; private set; }

        /// <summary>How many turns it has taken since the player entered the room.</summary>
        public int Turn { get; private set; }

        public EnemyPattern Pattern { get; private set; }

        public static Enemy Create(DungeonMap map, Vector2Int cell, EnemyPattern pattern, Transform parent)
        {
            bool isFollowing = pattern is FollowPattern;
            var enemy = new GameObject(isFollowing ? "Following Enemy" : "Route Enemy").AddComponent<Enemy>();
            enemy.map = map;
            enemy.Pattern = pattern;
            enemy.StartCell = cell;
            enemy.transform.SetParent(parent, false);
            enemy.Draw(isFollowing);
            enemy.StartOver();
            return enemy;
        }

        /// <summary>Puts the enemy back where it starts, because the player entered the room.</summary>
        public void StartOver()
        {
            Cell = StartCell;
            Turn = 0;
            slideProgress = 1f;
            transform.position = map.CellToWorld(Cell);
        }

        /// <param name="seconds">How long the sprite takes to get to the next tile.</param>
        public void TakeTurn(Vector2Int playerCell, float seconds)
        {
            Cell = Pattern.Next(Cell, playerCell, Turn);
            Turn++;
            slideFrom = transform.position;
            slideTo = map.CellToWorld(Cell);
            slideSeconds = seconds;
            slideProgress = 0f;
        }

        public void Bounce() => bounceProgress = 0f;

        /// <summary>Shows where the enemy goes next if the player stays on a cell.</summary>
        public void LookAhead(Vector2Int playerCell)
        {
            Vector2Int direction = Pattern.Next(Cell, playerCell, Turn) - Cell;
            bool isResting = direction == Vector2Int.zero;
            for (int i = 0; i < eyes.Length; i++)
            {
                eyes[i].localScale = new Vector3(0.28f, isResting ? 0.1f : 0.28f, 1f);
                pupils[i].localPosition = 0.22f * (Vector2)direction;
            }
        }

        /// <summary>Bursts and is gone. The map has already forgotten the enemy.</summary>
        public void Vanish()
        {
            isVanishing = true;
            burst.enabled = true;
            Destroy(gameObject, VanishSeconds);
        }

        private void Update()
        {
            if (slideProgress < 1f)
            {
                slideProgress = slideSeconds > 0f ? Mathf.Min(1f, slideProgress + Time.deltaTime / slideSeconds) : 1f;
                transform.position = Vector3.Lerp(slideFrom, slideTo, Mathf.SmoothStep(0f, 1f, slideProgress));
            }

            if (isVanishing)
            {
                vanishProgress = Mathf.Min(1f, vanishProgress + Time.deltaTime / VanishSeconds);
                body.localScale = BodySize * (1f - vanishProgress) * Vector3.one;
                body.localRotation = Quaternion.Euler(0f, 0f, 180f * vanishProgress);
                burst.transform.localScale = Mathf.Lerp(0.6f, 2f, vanishProgress) * Vector3.one;
                burst.color = new Color(1f, 1f, 1f, 0.7f * (1f - vanishProgress));
            }
            else if (bounceProgress < 1f)
            {
                bounceProgress = Mathf.Min(1f, bounceProgress + Time.deltaTime / BounceSeconds);
                float arc = Mathf.Sin(bounceProgress * Mathf.PI);
                body.localScale = new Vector3(BodySize * (1f + 0.15f * arc), BodySize * (1f - 0.15f * arc), 1f);
            }
        }

        private void Draw(bool isFollowing)
        {
            SpriteRenderer shape = PlaceholderSprite.Create("Body", transform, Vector2.zero,
                new Vector2(BodySize, BodySize), isFollowing ? FollowColor : RouteColor, 9);
            if (isFollowing)
                shape.sprite = PlaceholderSprite.Circle;
            body = shape.transform;

            for (int i = 0; i < eyes.Length; i++)
            {
                SpriteRenderer eye = PlaceholderSprite.Create("Eye", body, new Vector2(i == 0 ? -0.2f : 0.2f, 0.08f),
                    new Vector2(0.28f, 0.28f), Color.white, 10);
                eye.sprite = PlaceholderSprite.Circle;
                eyes[i] = eye.transform;

                SpriteRenderer pupil = PlaceholderSprite.Create("Pupil", eye.transform, Vector2.zero,
                    new Vector2(0.55f, 0.55f), PupilColor, 11);
                pupil.sprite = PlaceholderSprite.Circle;
                pupils[i] = pupil.transform;
            }

            burst = PlaceholderSprite.Create("Burst", transform, Vector2.zero, Vector2.one, Color.clear, 8);
            burst.sprite = PlaceholderSprite.Glow;
            burst.enabled = false;
        }
    }
}
