using NUnit.Framework;
using UnityEngine;

namespace EldritchShop.Tests
{
    /// <summary>Mutes the game while its tests run. Base class for every Play mode test.</summary>
    public abstract class SilentTests
    {
        private float volume;

        [OneTimeSetUp]
        public void Mute()
        {
            volume = AudioListener.volume;
            AudioListener.volume = 0f;
        }

        [OneTimeTearDown]
        public void Unmute() => AudioListener.volume = volume;
    }
}
