#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;

namespace EldritchShop.Tests
{
    /// <summary>
    /// Writes what the game shows and sounds like into an mp4, while keeping the speakers silent.
    /// Needs a visible Game view, so it does not work in batch mode.
    /// </summary>
    public sealed class VideoRecorder : MonoBehaviour
    {
        private const int Fps = 30;
        private const int Channels = 2;

        private MediaEncoder encoder;
        private Texture2D frame;
        private AudioTap tap;
        private double startTime;
        private long frames;
        private long samplesPerChannel;
        private int sampleRate;

        public static VideoRecorder Record(string path, int width, int height)
        {
            var recorder = new GameObject("Video Recorder").AddComponent<VideoRecorder>();
            DontDestroyOnLoad(recorder.gameObject);
            recorder.Begin(path, width, height);
            return recorder;
        }

        private void Begin(string path, int width, int height)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            sampleRate = AudioSettings.outputSampleRate;
            var video = new VideoTrackAttributes
            {
                frameRate = new MediaRational(Fps),
                width = (uint)width,
                height = (uint)height,
                includeAlpha = false,
                bitRateMode = VideoBitrateMode.High
            };
            var audio = new AudioTrackAttributes
            {
                sampleRate = new MediaRational(sampleRate),
                channelCount = Channels,
                language = "en"
            };
            encoder = new MediaEncoder(path, video, audio);
            frame = new Texture2D(width, height, TextureFormat.RGBA32, false);
            startTime = Time.realtimeSinceStartupAsDouble;
            StartCoroutine(Capture());
        }

        /// <summary>Writes what is left and closes the file.</summary>
        public void Finish()
        {
            StopAllCoroutines();
            WriteSound();
            encoder.Dispose();
            if (tap != null)
                Destroy(tap);
            Destroy(frame);
            Destroy(gameObject);
        }

        private IEnumerator Capture()
        {
            var endOfFrame = new WaitForEndOfFrame();
            while (true)
            {
                yield return endOfFrame;
                Listen();

                // A slow frame is written more than once, so that the video keeps the game's time.
                long due = (long)((Time.realtimeSinceStartupAsDouble - startTime) * Fps) + 1 - frames;
                if (due <= 0)
                    continue;

                Texture2D screen = ScreenCapture.CaptureScreenshotAsTexture();
                if (screen.width != frame.width || screen.height != frame.height)
                    throw new InvalidOperationException($"The Game view is {screen.width}x{screen.height}.");
                frame.SetPixels32(screen.GetPixels32());
                frame.Apply(false);
                Destroy(screen);
                for (; due > 0; due--, frames++)
                    encoder.AddFrame(frame);

                WriteSound();
            }
        }

        /// <summary>Every scene has its own listener, so this follows the one that is there.</summary>
        private void Listen()
        {
            if (tap != null)
                return;

            AudioListener listener = FindFirstObjectByType<AudioListener>();
            if (listener != null)
                tap = listener.gameObject.AddComponent<AudioTap>();
        }

        private void WriteSound()
        {
            float[] heard = tap != null ? tap.Take() : Array.Empty<float>();

            // Silence stands in for what was missed while scenes changed, so that sound and picture stay together.
            long missing = frames * sampleRate / Fps - samplesPerChannel - heard.Length / Channels;
            if (missing > sampleRate / 5)
                Add(new float[missing * Channels]);
            Add(heard);
        }

        private void Add(float[] samples)
        {
            if (samples.Length == 0)
                return;

            using (var buffer = new NativeArray<float>(samples, Allocator.Temp))
                encoder.AddSamples(buffer);
            samplesPerChannel += samples.Length / Channels;
        }

        /// <summary>Takes the mixed sound on its way to the speakers.</summary>
        private sealed class AudioTap : MonoBehaviour
        {
            private readonly List<float> samples = new List<float>();

            public float[] Take()
            {
                lock (samples)
                {
                    float[] taken = samples.ToArray();
                    samples.Clear();
                    return taken;
                }
            }

            private void OnAudioFilterRead(float[] data, int channels)
            {
                lock (samples)
                {
                    for (int i = 0; i < data.Length; i += channels)
                    {
                        samples.Add(data[i]);
                        samples.Add(data[i + (channels > 1 ? 1 : 0)]);
                    }
                }

                Array.Clear(data, 0, data.Length);
            }
        }
    }
}
#endif
