using System.Collections;
using System.IO;
using EldritchShop.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace EldritchShop.Tests
{
    /// <summary>
    /// Mutes the game while its tests run, and saves to a folder of their own, which leaves the player's game alone.
    /// Base class for every Play mode test.
    /// </summary>
    public abstract class SilentTests
    {
        private float volume;

        [OneTimeSetUp]
        public void Prepare()
        {
            volume = AudioListener.volume;
            AudioListener.volume = 0f;
            SaveFile.FolderOverride = Path.Combine(Application.temporaryCachePath, "test-save");
        }

        // A Unity set up, because those of the derived classes start the game before any plain set up runs.
        [UnitySetUp]
        public IEnumerator EmptyTheSaveFolder()
        {
            if (Directory.Exists(SaveFile.FolderOverride))
                Directory.Delete(SaveFile.FolderOverride, true);
            Directory.CreateDirectory(SaveFile.FolderOverride);
            yield break;
        }

        [OneTimeTearDown]
        public void Restore()
        {
            AudioListener.volume = volume;
            SaveFile.FolderOverride = null;
        }
    }
}
