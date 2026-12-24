using System;
using EldritchShop.Dungeon;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace EldritchShop.Menu
{
    /// <summary>
    /// Plays one room of a dungeon without its curios, beside the scene this is in.
    /// It is over when the player goes through a door, dies or cancels.
    /// </summary>
    public sealed class PuzzleRoomTester : MonoBehaviour
    {
        private readonly GUIContent content = new GUIContent();
        private InputAction cancel;
        private PuzzleRoomEntry entry;
        private Scene scene;
        private bool isOver;

        public event Action Finished;

        /// <summary>True once the room is loaded, until the player leaves it.</summary>
        public bool IsPlaying { get; private set; }

        private void Awake()
        {
            useGUILayout = false;
            cancel = InputSystem.actions.FindActionMap("UI", true).FindAction("Cancel", true);
        }

        private void OnDestroy() => SceneManager.sceneLoaded -= Begin;

        public void Play(PuzzleRoomEntry room)
        {
            entry = room;
            content.text = $"{room.DisplayName}\n\nEscape, or B on a gamepad: room selector";

            // Raised before the first frame of the scene, so the player never sees another room.
            SceneManager.sceneLoaded += Begin;
            SceneManager.LoadSceneAsync(room.Scene, LoadSceneMode.Additive);
        }

        public void Leave() => isOver = true;

        private void Begin(Scene loadedScene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= Begin;
            scene = loadedScene;
            SceneManager.SetActiveScene(scene);

            var run = FindFirstObjectByType<DungeonRun>();
            run.RoomLeft += Leave;
            run.Ended += Leave;
            run.StartIn(entry.Room, entry.Entrance);
            run.RemoveCurios(_ => true);

            isOver = false;
            IsPlaying = true;
        }

        private void Update()
        {
            if (!IsPlaying)
                return;

            if (isOver || cancel.WasPressedThisFrame())
                Finish();
        }

        private void Finish()
        {
            IsPlaying = false;

            // Unloading takes a few frames. Until then the scene is silent and out of sight.
            foreach (GameObject root in scene.GetRootGameObjects())
                root.SetActive(false);
            SceneManager.UnloadSceneAsync(scene);

            Finished?.Invoke();
        }

        private void OnGUI()
        {
            if (IsPlaying)
                PlaceholderPanel.Draw(content, Vector2.zero);
        }
    }
}
