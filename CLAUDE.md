# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Game overview

ProjectBeatEmUpRev is a side-scrolling 2.5D beat 'em up (a belt-scroller). Characters and props are 3D models viewed from a side-on camera.

- **Gameplay references:** *Double Dragon Gaiden: Rise of the Dragons* and *Dragon's Crown Pro*, for combat feel and structure only (not their assets, names or levels).
- **Stage:** early. The first gameplay stage is `Assets/Scenes/Stage_01_NeonStreet.unity`.
- **Features so far:**
  - **Player input** (`Assets/Scripts/Player/PlayerInputBehavior.cs`): the Move action, plus 4 face-button actions (`ActionNorth/West/South/East` on I/J/K/L and the gamepad face buttons), exposed as events.
  - **Player movement** (`Assets/Scripts/Player/PlayerController.cs`): 8-way movement on the X/Z plane through a CharacterController, with separate horizontal and depth speeds, left/right facing, and the Idle/Walk animation driven by the `IsWalking` parameter.
  - **Player combat** (`Assets/Scripts/Player/States/`, `Assets/Scripts/Player/Combat/`): a state pattern (`PlayerState` subclasses run by `PlayerStateMachine`, with `PlayerController` as the context). The states are Locomotion, Attack, Defend, Dodge and HitStun.
    - **Buttons:** North (I) punches, West (J) kicks, East (L) is hold-to-guard and South (K) dodges.
    - **Combos:** fast presses chain 3-hit combos (Light, Medium, then a Knockout that launches the target) along the routes in `PlayerCombatConfig`: PPP, PPK, PKK, KKK, KKP and KPP. A press that is too slow (`comboResetTime`) or leaves every route restarts the combo.
    - **Defend:** cuts damage. A hit within `perfectDefendWindow` of pressing guard is a perfect defend: no damage, and it staggers the attacker.
    - **Dodge:** avoids every attack.
    - **Tuning:** all values live in `Assets/Data/Combat/`.
  - **Damage system** (`Assets/Scripts/Combat/`): `AttackData` ScriptableObjects, `Hitbox` / `Hurtbox` (on the `Hurtbox` layer, with a lane-tolerance check on Z), `Health`, `IDamageable`, and `AnimationEventRelay`. The relay forwards the `HitboxOn` / `HitboxOff` / `ComboWindow` / `ActionEnd` clip events from the model to the character logic. Attack clips with these events are copies of the Kevin Iglesias clips in `Assets/Animation/Clips/Player/`.
  - **Training dummy** (`Assets/Scripts/Enemies/TrainingDummy.cs`): a test target, disabled in Stage_01 by default. It flinches on light and medium hits, is launched and knocked down by knockout hits, and refills its health after getting up. Turn on `attackEnabled` and it punches periodically, for testing defend and dodge.
  - **Shared state machine** (`Assets/Scripts/Core/States/`): `IState` and a generic `StateMachine<TState>`, used by both the player and the enemies.
  - **Enemy framework** (`Assets/Scripts/Enemies/`):
    - **`EnemyController`** is the abstract context for each enemy's state machine. The states derive from `EnemyState` and handle hurt, launch/down/get-up, death and daze.
    - **Tuning** lives in `EnemyConfig` ScriptableObjects under `Assets/Data/Combat/Enemies/`. Prefabs are in `Assets/Prefabs/Enemies/`.
    - **Friendly fire** is prevented by hurtbox layers: the player's hitbox only hits `EnemyHurtbox`, and enemy hitboxes and projectiles only hit `PlayerHurtbox`.
  - **Melee enemy** (`Enemies/Melee/`): walks into the player's lane to attack range and shows an orange "!" warning, then throws a random combo: 3 punches or 2 kicks. A perfect defend leaves it **dazed** (stars circle its head) for `dazeDuration`.
  - **Ranged enemy** (`Enemies/Ranged/`): keeps its distance in the player's lane and stays on screen. It then aims, frozen in place, with a red "!" and an aim line that turns from yellow to red, and throws a bottle (`Combat/Projectile.cs`) straight along the lane. Hitting it while it aims cancels the throw.
  - **Boss** (`Assets/Prefabs/Enemies/Boss.prefab`, `BossConfig`): a bigger melee enemy, "BRUTUS". It has 240 HP and **super armor**, so light and medium hits don't interrupt its attacks. It shows a boss health bar (`UI/BossHealthBar.cs`) while alive. `EnemyConfig` holds `displayName`, `isBoss` and `superArmor`.
  - **Level structure** (`Assets/Scripts/Level/`):
    - **`LevelDirector`** runs an ordered list of **Encounters**, starting each one when the player reaches its trigger X. Encounters can't be skipped. Clearing the last one shows "STAGE CLEAR" and raises `LevelCompleted`.
    - **`Encounter`** has a trigger, a bounds box, and an array of **`WaveDefinition`**s. While it runs, the player is fenced into the bounds (`PlayerController.SetHorizontalLimits`) and the camera is locked to them (`EncounterCameraLock`, which swaps the Cinemachine confiner's volume).
    - **Waves:** each wave lists enemy groups (prefab × count), a spawn interval, a max-alive cap and an optional boss flag. A wave opens with a center-screen title (`UI/ScreenAnnouncer.cs`).
    - **Finisher:** the last kill of every wave plays a slow-motion close-up (`KillCam`).
    - **Stage_01** has 3 encounters; the last one ends in a boss wave.
  - **Player HUD** (`Assets/Scripts/UI/PlayerHud.cs`, under the `HUD` canvas in Stage_01): a top-left layout in the style of Streets of Rage 4.
    - **Portrait and name:** a portrait slot (empty placeholder until art exists) and the player's name.
    - **Score:** right-aligned above the health bar, rolling up to new totals. Points come from `Player/PlayerScore.cs`: each landed hit is worth its damage × `pointsPerDamage`, and a kill adds the enemy's `EnemyConfig.scoreValue`.
    - **Health bar** (`UI/HudBar.cs`, a fill with a delayed chip) and, below it, the **special meter** (`Player/SpecialMeter.cs`). Collectables will fill the special meter later; for now its context menu has debug add/spend.
    - **Combo counter** (`UI/ComboCounterDisplay.cs`, fed by `Player/Combat/HitComboCounter.cs`): counts hits landed since the player last took a full hit (`PlayerController.HitTaken`). A full hit sets it back to 0 and hides it; blocks, perfect defends and dodges don't.
  - **Interactive props** (`Assets/Scripts/Props/`, prefabs in `Assets/Prefabs/Props/`):
    - **Breakable props** (`BreakableProp`, e.g. the cardboard box): punches and kicks damage them (wobble and chips on each hit) until they burst. Launched enemies that crash into one smash it. Hits on props return `HitResult.PropHit`, so they give no score or combo. They drop their `dropPrefab` collectable when they break, and raise `Broken`.
    - **Knockback props** (`KnockbackProp`, e.g. the metal barrels): punches and kicks don't affect them. A launched enemy that falls on or flies into one bounces back the opposite way and takes bonus damage.
    - **Screen edges** (`Core/ScreenBounds.cs` on the main camera): launched enemies also bounce off the left and right edges of the screen. The `KillCam` freezes these bounds while it plays.
    - **Bounce rules:** `EnemyLaunchedState` checks the `Props` layer (8) for prop triggers while an enemy is airborne. Bounce tuning is under "Bounces" in `EnemyConfig`, and bounce damage never kills (`Health.TakeNonLethalDamage`).
  - **Collectables** (`Assets/Scripts/Collectables/`, prefabs in `Assets/Prefabs/Collectables/`): pickups that hop out when dropped, then bob on the floor. They're collected automatically when the player walks over them in the same lane (a distance check, no physics).
    - **Health** (`HealthCollectable`, the roast meat): restores 10 health through `Health.Heal`. It stays on the floor while health is full.
    - **Experience** (`ExperienceCollectable`, the blue orb): adds 20 to the special meter. It stays on the floor while the meter is full.
    - **Drops:** each `EnemyConfig` has a `DropTable` (weighted prefabs plus a drop chance). Every enemy currently drops one of the two at random, 50/50, where its body lands. Breakable props drop health through `BreakableProp.dropPrefab`.
  - **Enemy spawner** (`Enemies/Spawning/EnemySpawner.cs`): spawns enemies just outside the camera view, on a random left or right side, in a random lane (the `Lane_Top` / `Lane_Center` / `Lane_Down` markers). It exposes `Spawn` / `SpawnRandom`, and a test mode keeps a set number of enemies alive.

## Tech stack

- **Unity editor:** `6000.6.10f1` (Unity 6), installed at `C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe`. Other installed versions don't match the project, so don't use them.
- **Render pipeline:** URP 17.6, with two quality tiers (`Assets/Settings/PC_RPAsset` / `PC_Renderer` and `Mobile_RPAsset` / `Mobile_Renderer`).
- **Input:** New Input System only (`activeInputHandler: 1`). Actions are defined in `Assets/InputSystem_Actions.inputactions`, which is registered as the project-wide actions asset. The `Player` map already has `Move`, `Look`, `Attack`, `Interact`, `Crouch`, `Jump`, `Sprint`, `Previous` and `Next`. Use these actions instead of the legacy `UnityEngine.Input` API.
- **Scenes:** `Assets/Scenes/SampleScene.unity` is the only scene in the build list.
- **Other packages:** uGUI, Unity AI Assistant and Inference Engine (editor tooling), and Rider and Visual Studio IDE integrations.
- **Version control:** the project isn't a git repository yet.

## Gameplay conventions

Follow these rules in all character, combat and animation code:

- **Axes:** X runs left and right along the stage, Z is depth into the floor (the "lane"), and Y is height, used only while a character is in the air (jumps, knockbacks, juggles). Ground movement stays on the X/Z plane.
- **Facing:** characters only ever face left or right. Flip them by turning 180° around Y. Don't use negative scale, which mirrors colliders and normals.
- **Character bodies:** the player and enemy roots are on the `Characters` layer (9), which doesn't collide with itself, so characters pass through each other. They still collide with the world and props. Enemies keep apart with soft spacing (`EnemyController.GetSeparationVelocity` / `GetSeparationOffset`, tuned under "Spacing" in `EnemyConfig`). Melee enemies flank to the emptier side of the player. Attack lunges stop at arm's length (`LimitStepTowardTarget` / `LimitStepTowardEnemies`).
- **Floor lock:** ground movement (`EnemyController.Move`, `PlayerController.Move`) always pulls the body back to its `GroundY`. Only airborne states move in Y, through `EnemyController.MoveAirborne`. A launch only ends at floor height; a body that lands on a prop's top slides off.
- **Hit detection:** animation events turn hitboxes on at the start of an attack's active frames and off at the end, so damage never runs on a timer. An attack only lands when the attacker and target are in roughly the same lane: their Z difference must be within a lane tolerance you can tune, not a hard-coded value.
- **Animation:** use in-place clips with root motion turned off (`Animator.applyRootMotion = false`). Code drives all movement, which keeps controls tight and responsive.

## Code style

Follow @docs/code-style.md for all C# under `Assets/Scripts/`.

## Generated files: don't edit

`Library/`, `Temp/`, `Logs/`, `UserSettings/`, all root `*.csproj` files and `ProjectBeatEmUpRev.slnx` are regenerated by Unity. When you add, move or delete an asset, move or delete its `.meta` file with it. Scenes, prefabs and ScriptableObjects are YAML, but prefer editing them through the editor (or Unity MCP) over editing the text by hand.

## Building, compiling and testing

There is no CLI build script. Unity compiles scripts when the editor regains focus.

- **When the editor is open with Unity MCP connected** (`mcp__unity-mcp__*` tools): check for compile errors with `Unity_GetConsoleLogs`, and run editor-side commands with `Unity_RunCommand`. Prefer this route. Batch mode fails while the editor has the project open.
- **Headless compile check** (editor must be closed):
  ```
  "C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe" -batchmode -quit -projectPath . -logFile -
  ```
- **Tests** (Unity Test Framework is present as a dependency; add test assemblies with `.asmdef` files that reference `UnityEngine.TestRunner` / `UnityEditor.TestRunner`):
  ```
  "C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe" -batchmode -projectPath . -runTests -testPlatform EditMode -testResults TestResults.xml -logFile -
  ```
  Use `-testPlatform PlayMode` for play mode tests. Add `-testFilter <FullyQualifiedTestName>` to run a single test.

## Debugging

`.vscode/launch.json` has an "Attach to Unity" configuration, which needs the Visual Studio Tools for Unity extension (`visualstudiotoolsforunity.vstuc`).
