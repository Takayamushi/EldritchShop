using System;
using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>
    /// Draws the player and shows and sounds the result of each move. Only the body child is animated,
    /// because PlayerMovement moves the player itself.
    /// </summary>
    public sealed class MoveFeedback : MonoBehaviour
    {
        private const float BodySize = 0.7f;
        private const float AnimationSeconds = 0.2f;
        private const int SampleRate = 44100;

        private static readonly Color BodyColor = new Color(1f, 0.9f, 0.72f);
        private static readonly Color MovedColor = new Color(0.4f, 1f, 0.5f);
        private static readonly Color MissedColor = new Color(1f, 0.15f, 0.15f);

        [SerializeField] private PlayerMovement movement;
        [SerializeField, Range(0f, 1f)] private float volume = 0.3f;

        private SpriteRenderer body;
        private AudioSource source;
        private AudioClip movedSound;
        private AudioClip blockedSound;
        private AudioClip missedSound;
        private MoveResult result;
        private Vector2 direction;
        private float progress = 1f;

        private void Awake()
        {
            body = PlaceholderSprite.Create("Body", transform, Vector2.zero, new Vector2(BodySize, BodySize),
                BodyColor, 10);

            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;

            movedSound = CreateMovedSound();
            blockedSound = CreateBlockedSound();
            missedSound = CreateMissedSound();
        }

        private void OnEnable() => movement.MoveAttempted += React;

        private void OnDisable()
        {
            movement.MoveAttempted -= React;
            progress = 1f;
            Pose(Vector2.zero, Vector2.one, BodyColor);
        }

        private void OnDestroy()
        {
            Destroy(movedSound);
            Destroy(blockedSound);
            Destroy(missedSound);
        }

        private void React(MoveAttempt attempt)
        {
            result = attempt.Result;
            direction = attempt.Direction;
            progress = 0f;

            AudioClip sound = result == MoveResult.Moved ? movedSound
                : result == MoveResult.Blocked ? blockedSound
                : missedSound;
            source.PlayOneShot(sound, volume);
        }

        private void Update()
        {
            if (progress >= 1f)
                return;

            progress = Mathf.Min(1f, progress + Time.deltaTime / AnimationSeconds);
            float arc = Mathf.Sin(progress * Mathf.PI);

            switch (result)
            {
                case MoveResult.Moved:
                    var along = new Vector2(Mathf.Abs(direction.x), Mathf.Abs(direction.y));
                    var across = new Vector2(along.y, along.x);
                    Pose(Vector2.zero, Vector2.one + (0.35f * along - 0.25f * across) * arc,
                        Color.Lerp(MovedColor, BodyColor, progress));
                    break;
                case MoveResult.Blocked:
                    Pose(0.22f * arc * direction, Vector2.one, BodyColor);
                    break;
                default:
                    float shake = Mathf.Sin(progress * Mathf.PI * 6f) * (1f - progress) * 0.2f;
                    Pose(new Vector2(shake, 0f), Vector2.one, Color.Lerp(MissedColor, BodyColor, progress * progress));
                    break;
            }
        }

        private void Pose(Vector2 offset, Vector2 stretch, Color color)
        {
            if (body == null)
                return;

            body.transform.localPosition = offset;
            body.transform.localScale = new Vector3(BodySize * stretch.x, BodySize * stretch.y, 1f);
            body.color = color;
        }

        // A soft rising tone.
        private static AudioClip CreateMovedSound() => CreateSound("Move blip", 0.08f, time =>
            Math.Sin(2 * Math.PI * (600 + 2000 * time) * time) * Math.Exp(-time * 40) * 0.6);

        // A low tone that drops and dies quickly.
        private static AudioClip CreateBlockedSound() => CreateSound("Move thud", 0.12f, time =>
            Math.Sin(2 * Math.PI * (130 - 300 * time) * time) * Math.Exp(-time * 30));

        // Two close sawtooth waves, which beat against each other.
        private static AudioClip CreateMissedSound() => CreateSound("Move buzz", 0.18f, time =>
            (Saw(95 * time) + Saw(101 * time)) * 0.3);

        private static double Saw(double cycles) => 2 * (cycles - Math.Floor(cycles + 0.5));

        private static AudioClip CreateSound(string clipName, float length, Func<double, double> wave)
        {
            var samples = new float[(int)(SampleRate * length)];
            for (int i = 0; i < samples.Length; i++)
            {
                double time = (double)i / SampleRate;

                // Short fades at both ends prevent clicks.
                double fade = Math.Min(1.0, Math.Min(time, length - time) / 0.005);
                samples[i] = (float)(wave(time) * fade);
            }

            AudioClip clip = AudioClip.Create(clipName, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
