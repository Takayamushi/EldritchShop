---
name: run-all-tests
description: Run every automated test of the game in Unity and report the results. Use for /run-all-tests, or when asked to run all tests or the full test set.
---

# Run all tests

Runs the full Edit mode and Play mode test sets in Unity on the person's PC, then reports. It takes about 3 minutes. Only run and report: do not fix failures, change code, commit or push unless the person asks.

## What to test

- In a thread that is working on a branch, test that branch's latest pushed commit. If there are unpushed changes, say they are not included.
- Otherwise test the latest `main`.
- If the person names a branch or pull request, test that.

## Where to run

Unity runs only on the person's Windows PC. From a cloud session, start a Remote Control session on their approved project folder and give it the steps below, with the commit to test. Tell it that it only runs tests and changes no code. If the PC cannot be reached, say so and stop.

## Steps

1. Work in the separate worktree `Eldritch-Shop-verify`, beside the main folder (`git worktree list` shows its path), never in the main folder. Check `git status` there first and discard nothing that could be the person's work. `ProjectSettings/SceneTemplateSettings.json` is made by Unity and can be ignored.
2. Fetch, and check out the commit detached.
3. Check that no Unity instance uses that worktree. Never close the person's own Unity.
4. Use the Unity version named in `ProjectSettings/ProjectVersion.txt`, under `C:\Program Files\Unity\Hub\Editor\<version>\Editor\Unity.exe`.
5. Run Edit mode, then Play mode, one at a time, with results and logs in a temporary folder:

   ```
   Unity.exe -batchmode -runTests -projectPath "<worktree>" -testPlatform EditMode -testResults "<temp>\ALL-EditMode.xml" -logFile "<temp>\ALL-EditMode.log"
   Unity.exe -batchmode -runTests -projectPath "<worktree>" -testPlatform PlayMode -testResults "<temp>\ALL-PlayMode.xml" -logFile "<temp>\ALL-PlayMode.log"
   ```

   Leave out `-testCategory`, so that everything runs, and `-quit`, which ends Unity before the tests finish.
6. Wait for each run: start it with `Start-Process -PassThru`, call `WaitForExit` with a 15-minute limit, then wait until `Temp\UnityLockfile` is gone before starting the next.
7. Read the totals from the `test-run` element of each XML, and each test's result, category and duration from its `test-case`. A missing XML means the run failed, usually on a compile error: get the errors from the log.

Run the set once. If tests fail, do not rerun them to get a pass.

## Report

Lead with the outcome in one sentence, such as "All 183 tests pass" or "3 of 183 tests fail", with the branch or commit tested. Then give:

- A table with one row per category: passed out of total in Edit mode and in Play mode.
- For each failed test: its name, its category, what it checks in plain words, the failure message, and the likely cause if the code shows it. Mark a guess as a guess.
- Skipped tests, if any.
- How long each mode took, and the five slowest tests.

Offer to fix failures in one line. Never report a run that did not finish as passed.
