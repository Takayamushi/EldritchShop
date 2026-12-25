using System;
using System.Collections.Generic;
using System.Linq;
using EldritchShop.Game;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EldritchShop.Menu
{
    /// <summary>The first screen: continues the saved game, starts a new one, or one of the testers.</summary>
    public sealed class MainMenu : MonoBehaviour
    {
        private const string ContinueLabel = "Continue";
        private const string NewGameLabel = "New Game";
        private const string RoomTesterLabel = "Puzzle Room Tester";
        private const string DayTesterLabel = "Day Tester";

        private const int KeepGame = 0;
        private const int StartOver = 1;

        private enum Page
        {
            Title,
            Rooms,
            StartOver
        }

        [SerializeField] private PlaceholderMenu menu;
        [SerializeField] private PuzzleRoomTester tester;
        [SerializeField] private PuzzleRoomList roomList;
        [Tooltip("Draws the background, and is off while the game or a room is played.")]
        [SerializeField] private GameObject view;
        [Tooltip("Inactive in the scene. A new game starts when it is activated.")]
        [SerializeField] private GameObject game;
        [SerializeField] private DayTestData dayTest;

        private readonly List<string> titleOptions = new List<string>();
        private Page page;
        private int lastRoom;
        private SavedGame saved;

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

        private void Start() => ShowTitle();

        /// <param name="selected">The option to select, by its name. The first one if left out.</param>
        private void ShowTitle(string selected = null)
        {
            page = Page.Title;
            saved = game.GetComponent<GameFlow>().ReadSave();

            titleOptions.Clear();
            if (saved != null)
                titleOptions.Add(ContinueLabel);
            titleOptions.AddRange(new[] { NewGameLabel, RoomTesterLabel, DayTesterLabel });

            IEnumerable<string> labels = titleOptions.Select(option => option == ContinueLabel
                ? $"{ContinueLabel} (day {saved.day}, {saved.coins} coins)"
                : option);
            menu.Show("Curio Shop Dreamer", labels, Math.Max(0, titleOptions.IndexOf(selected)));
        }

        private void AskToStartOver()
        {
            page = Page.StartOver;
            menu.Show("Start over?", new[] { "Keep my game", "Start a new game" }, KeepGame,
                $"Your saved game from day {saved.day} will be erased.");
        }

        private void ShowRooms()
        {
            page = Page.Rooms;
            view.SetActive(true);

            IEnumerable<string> names = roomList.Rooms.Select(room => room.DisplayName);
            menu.Show("Puzzle Room Tester", names.Append("Back"), lastRoom);
        }

        private void Choose(int option)
        {
            switch (page)
            {
                case Page.Title:
                    ChooseFromTitle(titleOptions[option]);
                    break;
                case Page.StartOver when option == StartOver:
                    StartGame();
                    break;
                case Page.Rooms when option < roomList.Rooms.Count:
                    PlayRoom(option);
                    break;
                default:
                    Cancel();
                    break;
            }
        }

        private void ChooseFromTitle(string option)
        {
            switch (option)
            {
                case ContinueLabel:
                    ContinueGame();
                    break;
                case NewGameLabel when saved != null:
                    AskToStartOver();
                    break;
                case NewGameLabel:
                    StartGame();
                    break;
                case RoomTesterLabel:
                    ShowRooms();
                    break;
                default:
                    TestDay();
                    break;
            }
        }

        private void Cancel()
        {
            if (page == Page.Rooms)
                ShowTitle(RoomTesterLabel);
            else if (page == Page.StartOver)
                ShowTitle(NewGameLabel);
        }

        private void ContinueGame()
        {
            StartGame();
            game.GetComponent<GameFlow>().Continue(saved);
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
            flow.BeginDayTest(dayTest.Finds);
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
