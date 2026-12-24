# Code map

Read this before opening scripts, then open only what the task needs. When a script is added, removed, renamed or changes role, update this map in the same commit. Play, data, folders and test categories are described in `README.md`.

## How it fits together

- `Scenes/Main.unity` stays loaded. `Game/GameFlow` owns the state (cycle, `Inventory`, `Wallet`, `DaySales`) and loads the Dungeon or Shop scene beside it: by night it drives `DungeonRun`, by day `ShopDay`.
- Adjustable values are `GameData` assets in `Assets/Data`, edited in the Game Data window. New values belong there.
- Art, sound and interface are placeholders drawn by code.

Paths below are under `Assets/Scripts` unless they say otherwise.

## Day and night (`Game/`)
- `GameFlow`: runs the phases, loads scenes; `DayNightCycle`: the order of the phases
- `ShopDay`: the shop scene from morning to the bedroom, with offering and haggling; `ShopDayData`: its customers, hours and texts
- `ShopHours`: time of day, halts when a customer arrives; `DayBar`: shows the time left
- `DaySales`, `DaySummary`: what was sold; `RewardOverview`: finds, after the night
- `PhasePanel`: placeholder phase name and night key
- `GameSave` (what a saved game keeps, from the morning of a day), `SaveFile` (the one save, as a file): saved at each morning by `GameFlow`, continued from `MainMenu`

## Shop (`Shop/`)
- Views: `ShopView` (seller's view, shelves), `StreetView` (street and its light), `BedroomView`, `FallingAsleep`
- Selecting: `ShopSelection` (mouse, keys, gamepad), `ShopSpot` (a selectable place), `SpotNavigation` (arrow keys)
- Curios: `CurioData` (definition), `CurioItem` (one owned), `Inventory`, `Identification`, `CurioPanel` (identify, price, shelve, offer)
- Customers: `CustomerData` (requests, lines, haggling style), `CustomerFigure` (walks, mood), `ConversationBox` (lines, options, patience, price bar)
- Haggling: `Haggling` (rules of one visit, no scene, by the customer's `HagglingStyle`), `HagglingData` (its values); `Game/ShopDay` leads through it
- Other: `Wallet`, `ShopClock`; values in `MoneyData`, `SleepData`

## Dungeon (`Dungeon/`)
- Map: `DungeonData` (one dungeon), `DungeonLayout` (parses the text map, lists its characters), `DungeonMap` (builds tiles and rooms), `Directions`
- A night: `DungeonRun`, `DungeonCamera` (one room at a time), `CurioPickup`, `FoundCuriosDisplay`
- Player: `PlayerMovement` (one tile per beat), `MoveFeedback`, `PlayerHealth`, `HealthDisplay`; values in `PlayerData`
- Enemies: `Enemy`, `DungeonCombat` (turns and weak spots), `EnemyPattern` with `RoutePattern` and `FollowPattern`; values in `EnemyData`
- `BeatIndicator`: the coming beat; `RhythmTestControls`: test room keys
- Puzzles (`Puzzles/`): `RoomPuzzle` (base class) and `RoomPuzzleData`; `FollowLightPuzzle` + `LightPath`; `EchoPuzzle` + `EchoGame` (rules); `DreamDoublePuzzle`; each has a `...Data`

## Rhythm (`Rhythm/`)
- `BeatClock` (only source of beat times), `BeatMap` (seconds to beats), `BeatJudge` (on beat or not), `Metronome`
- Values in `RhythmSettings`, `TrackData`

## Menu and shared
- `Menu/`: `MainMenu` (New Game, testers, and Continue once a game is saved), `PuzzleRoomTester`, `PuzzleRoomList`, `DayTestData`
- `GameData` (base of all data assets), `LookAndSoundData`, `ScreenFade`, `Quad` (four-corner shapes)
- Placeholders: `PlaceholderMenu`, `PlaceholderPanel`, `PlaceholderSound`, `PlaceholderSprite`

## Editor tools (`Assets/Editor`)
- Game Data window: `GameDataWindow`, `GameDataPage` (its pages), `MapDraft` (undo for map text)
- Toolbar pull request widget: `PullRequestToolbar`, `GitCheckout`, `PullRequest`

## Tests (`Assets/Tests`)
- `EditMode/` tests rules without scenes, `PlayMode/` plays the game. Files are named `<Subject>Tests.cs`; search for the class under test.
- `PlayMode/DungeonWalker`: helper that plays the dungeon. Play mode test classes derive from `SilentTests` (muted).
- `PlayMode/PlaythroughVideo` + `VideoRecorder`: records a day and a night to mp4, only when asked (see `README.md`).
- Every test has a `[Category]`; `README.md` says which to run for a change.
