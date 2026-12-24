using UnityEngine;

namespace EldritchShop.Shop
{
    /// <summary>A placeholder clock on the counter. Its face dims while time stands still.</summary>
    public sealed class ShopClock : MonoBehaviour
    {
        private const float HourHandLength = 0.36f;
        private const float MinuteHandLength = 0.56f;

        private static readonly Color CaseColor = new Color(0.36f, 0.2f, 0.12f);
        private static readonly Color FootColor = new Color(0.3f, 0.17f, 0.1f);
        private static readonly Color FaceColor = new Color(0.97f, 0.93f, 0.82f);
        private static readonly Color StoppedFaceColor = new Color(0.72f, 0.68f, 0.6f);
        private static readonly Color MarkColor = new Color(0.3f, 0.2f, 0.15f);
        private static readonly Color HandColor = new Color(0.2f, 0.13f, 0.1f);

        private SpriteRenderer face;
        private Transform hourHand;
        private Transform minuteHand;

        public bool IsStopped { get; private set; }

        /// <summary>The hour that the hands point at, from 0 up to 12.</summary>
        public float ShownHour => Mathf.Repeat(-hourHand.localEulerAngles.z / 30f, 12f);

        public void Draw(int sortingOrder)
        {
            PlaceholderSprite.CreateQuad("Foot", transform, new[]
            {
                new Vector2(-0.72f, -1f), new Vector2(-0.55f, -0.75f), new Vector2(0.55f, -0.75f), new Vector2(0.72f, -1f)
            }, FootColor, sortingOrder);
            DrawCircle("Case", 1.75f, CaseColor, sortingOrder + 1);
            face = DrawCircle("Face", 1.5f, FaceColor, sortingOrder + 2);
            for (int i = 0; i < 12; i++)
                DrawPointer("Mark", 0.6f, 0.68f, 0.035f, MarkColor, sortingOrder + 3).localRotation = Turn(i / 12f);
            hourHand = DrawPointer("Hour hand", 0f, HourHandLength, 0.08f, HandColor, sortingOrder + 4);
            minuteHand = DrawPointer("Minute hand", 0f, MinuteHandLength, 0.045f, HandColor, sortingOrder + 4);
            DrawCircle("Pin", 0.13f, HandColor, sortingOrder + 5);
        }

        /// <param name="hour">Such as 9.5 for half past nine.</param>
        public void Show(float hour, bool isStopped)
        {
            IsStopped = isStopped;
            face.color = isStopped ? StoppedFaceColor : FaceColor;
            hourHand.localRotation = Turn(hour / 12f);
            minuteHand.localRotation = Turn(hour);
        }

        private static Quaternion Turn(float clockwiseTurns) => Quaternion.Euler(0f, 0f, -360f * clockwiseTurns);

        /// <summary>Draws a line that points up from the middle of the clock, and turns around it.</summary>
        private Transform DrawPointer(string label, float from, float to, float width, Color color, int sortingOrder)
        {
            Transform pointer = new GameObject(label).transform;
            pointer.SetParent(transform, false);
            PlaceholderSprite.Create(label, pointer, new Vector2(0f, (from + to) / 2f), new Vector2(width, to - from),
                color, sortingOrder);
            return pointer;
        }

        private SpriteRenderer DrawCircle(string label, float size, Color color, int sortingOrder)
        {
            SpriteRenderer circle = PlaceholderSprite.Create(label, transform, Vector2.zero, size * Vector2.one, color,
                sortingOrder);
            circle.sprite = PlaceholderSprite.Circle;
            return circle;
        }
    }
}
