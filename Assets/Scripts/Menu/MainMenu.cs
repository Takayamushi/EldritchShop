using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EldritchShop.Menu
{
    /// <summary>The first screen: starts a new game, or opens the selector of the Puzzle Room Tester.</summary>
    public sealed class MainMenu : MonoBehaviour
    {
        private const int NewGame = 0;

        [SerializeField] private string gameScene = "Main";
        [SerializeField] private PlaceholderMenu menu;
        [SerializeField] private PuzzleRoomTester tester;
        [SerializeField] private PuzzleRoomList roomList;
        [Tooltip("Draws the background, and is off while a room is played.")]
        [SerializeField] private GameObject view;

        private bool isSelectingRoom;
        private int lastRoom;

        private void OnEnable()
        {
            menu.Chosen += Choose;
            menu.Cancelled += Cancel;
            tester.Finished += ShowRooms;
        }

        private void OnDisable()
        {
            menu.Chosen -= Choose;
            menu.Cancelled -= Cancel;
            tester.Finished -= ShowRooms;
        }

        private void Start() => ShowTitle(NewGame);

        private void ShowTitle(int selected)
        {
            isSelectingRoom = false;
            menu.Show("Curio Shop Dreamer", new[] { "New Game", "Puzzle Room Tester" }, selected);
        }

        private void ShowRooms()
        {
            isSelectingRoom = true;
            view.SetActive(true);

            IEnumerable<string> names = roomList.Rooms.Select(room => room.DisplayName);
            menu.Show("Puzzle Room Tester", names.Append("Back"), lastRoom);
        }

        private void Choose(int option)
        {
            if (!isSelectingRoom)
            {
                if (option == NewGame)
                    StartGame();
                else
                    ShowRooms();
            }
            else if (option < roomList.Rooms.Count)
            {
                PlayRoom(option);
            }
            else
            {
                Cancel();
            }
        }

        private void Cancel()
        {
            if (isSelectingRoom)
                ShowTitle(NewGame + 1);
        }

        private void StartGame()
        {
            menu.enabled = false;
            SceneManager.LoadSceneAsync(gameScene);
        }

        private void PlayRoom(int room)
        {
            lastRoom = room;
            menu.enabled = false;
            view.SetActive(false);
            tester.Play(roomList.Rooms[room]);
        }
    }
}
