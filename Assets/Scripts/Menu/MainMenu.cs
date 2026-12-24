using System.Collections.Generic;
using System.Linq;
using EldritchShop.Game;
using EldritchShop.Shop;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EldritchShop.Menu
{
    /// <summary>The first screen: starts a new game, or one of the testers.</summary>
    public sealed class MainMenu : MonoBehaviour
    {
        private const int NewGame = 0;
        private const int RoomTester = 1;

        [SerializeField] private PlaceholderMenu menu;
        [SerializeField] private PuzzleRoomTester tester;
        [SerializeField] private PuzzleRoomList roomList;
        [Tooltip("Draws the background, and is off while the game or a room is played.")]
        [SerializeField] private GameObject view;
        [Tooltip("Inactive in the scene. A new game starts when it is activated.")]
        [SerializeField] private GameObject game;
        [Tooltip("What the Day Tester brings back from a made-up night.")]
        [SerializeField] private CurioData[] dayTestFinds;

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
            menu.Show("Curio Shop Dreamer", new[] { "New Game", "Puzzle Room Tester", "Day Tester" }, selected);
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
                else if (option == RoomTester)
                    ShowRooms();
                else
                    TestDay();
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
                ShowTitle(RoomTester);
        }

        private void StartGame()
        {
            Hide();
            game.SetActive(true);
        }

        private void TestDay()
        {
            StartGame();
            var flow = game.GetComponent<GameFlow>();
            flow.DayTestEnded += Restart;
            flow.BeginDayTest(dayTestFinds);
        }

        /// <summary>Forgets the game that was played, and returns to the title.</summary>
        private void Restart() => SceneManager.LoadScene(gameObject.scene.name);

        private void PlayRoom(int room)
        {
            lastRoom = room;
            Hide();
            tester.Play(roomList.Rooms[room]);
        }

        private void Hide()
        {
            menu.enabled = false;
            view.SetActive(false);
        }
    }
}
