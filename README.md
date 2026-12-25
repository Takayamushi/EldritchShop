# Eldritch Shop

A top-down 2D game made with Unity 6000.3.11f1 (working title *Curio Shop Dreamer*: run a curio shop by day, explore dream dungeons on the beat by night).

## Playing

Open `Assets/Scenes/Main.unity` and press Play. Main stays loaded: it shows the menu, and New Game brings in the Dungeon or Shop scene to fit the time of day.

The game saves as each day and each night begins, and Continue in the menu takes it up from there. The one save is `save.json` in Unity's persistent data folder (on Windows under `%USERPROFILE%\AppData\LocalLow`); delete it to see the menu of a first start.

The Puzzle Room Tester in the menu plays one puzzle room on its own. Add new puzzle rooms to `Assets/Data/PuzzleRooms/PuzzleRooms.asset` to list them there.

The Day Tester in the menu starts on the second morning, with unidentified curios as if from the night before, and returns to the menu when the player falls asleep. The *Main Menu* object in the Main scene lists those curios.

To add a curio or a customer, use *Assets > Create > Eldritch Shop* in `Assets/Data`. No code is needed.

A new game starts on the morning of day 1. The *Game* object in the Main scene lists the curios that stand on the shelves at the start.

By day, the player looks out over the counter of the shop, which leads on to the next step. Once the shop has closed, the view moves to the bedroom, where the bed starts the night. The *Shop Day* object in the Shop scene holds the texts for falling asleep.

Choosing a curio in the shop opens a closer look at it. Before the shop opens, an unidentified curio can be identified there for a fee. The *Game* object in the Main scene holds the fee and the coins of a new game.

During a visit, choosing a curio on a shelf offers it to the customer. If it fits the request, the customer names a price, and the player can take it or ask for more until the customer runs out of patience. `Assets/Data/Settings/Haggling.asset` holds the values.

A dungeon is a text map in `Assets/Data/Dungeons`, one character for each tile. `DungeonLayout.cs` lists what each character means.

## In the editor

The toolbar shows next to the play button which pull request is checked out, found on GitHub by the branch. Click it to open the pull request. Unity hides it at first: right-click the toolbar and turn on *Eldritch Shop > Pull Request*.

## Tests

Every test has one category, named after its feature, so that only the tests of a change need to run. Pick them in the category list of *Window > General > Test Runner*, or run them from the command line with the editor closed, once with `EditMode` and once with `PlayMode`:

```
Unity.exe -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory "Shop;Curios" -testResults results.xml
```

| Change | Categories |
| --- | --- |
| The beat or movement | Rhythm, Dungeon, Puzzles, Enemies |
| Rooms, doors or hazards | Dungeon, Puzzles, Enemies, GameFlow |
| A room puzzle | Puzzles, Menu |
| An enemy | Enemies, Dungeon, Menu |
| The shop view or the time of day | Shop, Curios, Customers |
| Identifying, pricing or shelves | Curios |
| A customer, a conversation or haggling | Customers |
| Phases of the day and night | GameFlow, Shop, Menu |
| Saving and continuing | GameFlow, Menu |
| The main menu or a tester | Menu |
| The Game Data window | GameData |
| The toolbar widget | EditorTools |

Changed values in `Assets/Data` also need GameData. New tests also need EditorTools, which fails when a test has no category.

To run everything, type `/run-all-tests` to Claude, which reports the results.

## Recording a video

`PlaythroughVideo.RecordOneDayAndNight` plays one day and one night and writes them to `Recordings/playthrough.mp4`, which Git ignores. It runs only when asked for by name, takes a few minutes, and needs a visible Game view, so leave out `-batchmode` and do not click into the window:

```
Unity.exe -projectPath . -runTests -testPlatform PlayMode -testFilter EldritchShop.Tests.PlaythroughVideo.RecordOneDayAndNight -testResults results.xml
```

## Where things go

| Path | Contents |
| --- | --- |
| `Assets/Art/Characters` | Character sprites |
| `Assets/Art/Dungeon` | Dungeon tiles and sprites |
| `Assets/Art/Shop` | Shop tiles and sprites |
| `Assets/Art/UI` | UI art |
| `Assets/Audio/Music` | Music tracks |
| `Assets/Audio/Sfx` | Sound effects |
| `Assets/Data/Curios` | Curio data |
| `Assets/Data/Customers` | Customer data |
| `Assets/Data/Dungeons` | Dungeon maps |
| `Assets/Data/Tracks` | Track data |
| `Assets/Data/Rhythm` | Rhythm data |
| `Assets/Data/PuzzleRooms` | Rooms of the Puzzle Room Tester |
| `Assets/Scenes/Dungeon` | Dungeon scenes |
| `Assets/Scenes/Shop` | Shop scenes |
| `Assets/Scenes/Test` | Test scenes |
| `Assets/Scripts/Game` | Day and night cycle, scene loading |
| `Assets/Scripts/Menu` | Main menu, Puzzle Room Tester |
| `Assets/Scripts/Rhythm` | Rhythm scripts |
| `Assets/Scripts/Dungeon` | Dungeon scripts |
| `Assets/Scripts/Shop` | Shop scripts |
| `Assets/Editor` | Tools for the Unity editor, not part of the game |
| `Assets/Tests` | Tests |

Images, audio, video, models and fonts are stored in Git LFS through `.gitattributes`, so run `git lfs install` once after cloning.
