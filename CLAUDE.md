# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Game overview

ProjectBeatEmUpRev is a side-scrolling 2.5D beat 'em up (a belt-scroller). Characters and props are 3D models viewed from a side-on camera.

- **Gameplay references:** *Double Dragon Gaiden: Rise of the Dragons* and *Dragon's Crown Pro*, for combat feel and structure only (not their assets, names or levels).
- **Stage:** early. The first gameplay stage is `Assets/Scenes/Stage_01_NeonStreet.unity`.
- **Features so far:**
  - **Player input** (`Assets/Scripts/Player/PlayerInputBehavior.cs`): the Move action, 4 face-button actions (`ActionNorth/West/South/East` on I/J/K/L and the gamepad face buttons), `Special` (E / R1) and `Pause` (Esc / Start), exposed as events.
  - **Player movement** (`Assets/Scripts/Player/PlayerController.cs`): 8-way movement on the X/Z plane through a CharacterController, with separate horizontal and depth speeds, left/right facing, and the Idle/Walk animation driven by the `IsWalking` parameter.
  - **Player combat** (`Assets/Scripts/Player/States/`, `Assets/Scripts/Player/Combat/`): a state pattern (`PlayerState` subclasses run by `PlayerStateMachine`, with `PlayerController` as the context). The states are Locomotion, Attack, Defend, Crouch, Dodge and HitStun.
    - **Buttons:** North (I) punches, West (J) kicks, East (L) is hold-to-guard and South (K) is hold-to-crouch (it dodges instead when `PlayerCombatConfig.crouchReplacesDodge` is off).
    - **Combos:** fast presses chain 3-hit combos (Light, Medium, then a Knockout that launches the target) along the routes in `PlayerCombatConfig`: PPP, PPK, PKK, KKK, KKP and KPP. A press that is too slow (`comboResetTime`) or leaves every route restarts the combo.
    - **Defend:** cuts damage. A hit within `perfectDefendWindow` of pressing guard is a perfect defend: no damage, and it staggers the attacker.
    - **Crouch** (`CrouchState`, tuned under "Crouch" in `PlayerCombatConfig`): lowers the player's hurtbox to `crouchHurtboxTop` (0.75 m), so punches and thrown bottles pass over. Kicks (`AttackData.type` = Kick) still hit, for `crouchKickDamageMultiplier` (x2) damage; the tank's charge hits at normal damage. The player can turn but not walk, and isn't invincible. Punch, kick, guard and special stand up into that action, and coming back to locomotion with the button still held crouches again.
    - **Dodge** (when crouch is off): avoids every attack.
    - **Early cancel** (`earlyGuardDodgeCancel`): guard, crouch and dodge cancel a light or medium attack at once, or as soon as its hitbox switches off. Knockout finishers and specials stay committed.
    - **Tuning:** all values live in `Assets/Data/Combat/`.
  - **Special attacks** (`Player/States/SpecialAttackState.cs`, tuned under "Special" in `PlayerCombatConfig`): the Special button (E / R1) spends 40 of the special meter. With no left/right held it's the **area special** (`Special_Area`, a slam that launches every enemy around the player, in every nearby lane through `AttackData.laneReach`). Holding forward or back gives the **punch special** (`Special_Punch`, turns to the held side and throws one enemy far for heavy damage). Both are knockout hits, so they break the boss's super armor. The player is invulnerable while a special plays. A special pressed during a combo is buffered to the combo window. Without enough meter nothing happens and the special bar flashes red (`PlayerController.SpecialDenied`).
  - **Damage system** (`Assets/Scripts/Combat/`): `AttackData` ScriptableObjects, `Hitbox` / `Hurtbox` (on the `Hurtbox` layer, with a lane-tolerance check on Z), `Health`, `IDamageable`, and `AnimationEventRelay`. The relay forwards the `HitboxOn` / `HitboxOff` / `ComboWindow` / `ActionEnd` clip events from the model to the character logic. Attack clips with these events are copies of the Kevin Iglesias clips in `Assets/Animation/Clips/Player/`.
  - **Training dummy** (`Assets/Scripts/Enemies/TrainingDummy.cs`): a test target, disabled in Stage_01 by default. It flinches on light and medium hits, is launched and knocked down by knockout hits, and refills its health after getting up. Turn on `attackEnabled` and it punches periodically, for testing defend and dodge.
  - **Shared state machine** (`Assets/Scripts/Core/States/`): `IState` and a generic `StateMachine<TState>`, used by both the player and the enemies.
  - **Enemy framework** (`Assets/Scripts/Enemies/`):
    - **`EnemyController`** is the abstract context for each enemy's state machine. The states derive from `EnemyState` and handle hurt, launch/down/get-up, death and daze.
    - **Tuning** lives in `EnemyConfig` ScriptableObjects under `Assets/Data/Combat/Enemies/`. Prefabs are in `Assets/Prefabs/Enemies/`.
    - **Friendly fire** is prevented by hurtbox layers: the player's hitbox only hits `EnemyHurtbox`, and enemy hitboxes and projectiles only hit `PlayerHurtbox`.
    - **Shields:** `EnemyController.SetShield` / `ClearShield` make an enemy immune to every hit (`HitResult.Shielded`, no score or combo) and show a `Feedback/ShieldBubble` around it. Only the enemy that cast the shield can clear it.
  - **Melee enemy** (`Enemies/Melee/`): walks into the player's lane to attack range, picks a random combo (3 punches or 2 kicks) and warns about its first hit: an orange "!" for a punch, a cyan upside-down "¡" for a kick (`AlertKind.Kick`), since kicks hit a crouch. Each follow-up hit is warned the same way. The boss uses the same warnings. A perfect defend leaves it **dazed** (stars circle its head) for `dazeDuration`.
  - **Ranged enemy** (`Enemies/Ranged/`): keeps its distance in the player's lane and stays on screen. It then aims, frozen in place, with a red "!" and an aim line that turns from yellow to red, and throws a bottle (`Combat/Projectile.cs`) straight along the lane. Hitting it while it aims cancels the throw.
  - **Tank enemy** (`Enemies/Tank/`, `TankEnemy.prefab`, "Bruiser"): 160 HP and super armor. It lines up in the player's lane at a distance, braces behind a red "!" and warning line, then charges straight along the lane. The charge (`Tank_Charge`, a knockout) knocks the player back, and the tank skids to a stop. A dodged charge that runs into a knockback prop (the barrel bounces it for bonus damage) or the edge of the screen/zone leaves it **dazed**; a perfect defend dazes it too. Breakable props in its path are smashed.
  - **Mage enemy** (`Enemies/Mage/`, `MageEnemy.prefab`, "Hexer"): 40 HP and never attacks. It casts a shield on the nearest non-mage enemy (a purple tether shows the link), keeps away from the player behind that ally, and stays on screen. The shield lasts until the mage is defeated; hitting the mage mid-cast cancels the cast.
  - **Boss** (`Assets/Prefabs/Enemies/Boss.prefab`, `BossConfig`): a bigger melee enemy, "BRUTUS". It has 240 HP and **super armor**, so light and medium hits don't interrupt its attacks. It shows a boss health bar (`UI/BossHealthBar.cs`) while alive. `EnemyConfig` holds `displayName`, `isBoss` and `superArmor`.
  - **Level structure** (`Assets/Scripts/Level/`):
    - **`LevelDirector`** runs an ordered list of **`LevelStep`s** (encounters and cutscenes), starting each one when the player reaches its trigger X. Steps can't be skipped. Finishing the last one shows "STAGE CLEAR" and raises `LevelCompleted`. "GO →" only shows after encounters (`LevelStep.ShowsGoMessage`).
    - **`LevelStep`** is the shared base: a trigger, a bounds box, `Begin(LevelServices)`, a `Completed` event and `LockArea` / `ReleaseArea`.
    - **`Encounter`** (a `LevelStep`) has an array of **`WaveDefinition`**s. While it runs, the player is fenced into the bounds (`PlayerController.SetHorizontalLimits`) and the camera is locked to them (`EncounterCameraLock`, which swaps the Cinemachine confiner's volume).
    - **Waves:** each wave lists enemy groups (prefab × count), a spawn interval, a max-alive cap and an optional boss flag. A wave opens with a center-screen title (`UI/ScreenAnnouncer.cs`).
    - **Finisher:** the last kill of every wave plays a slow-motion close-up (`KillCam`).
    - **Stage_01** has 3 encounters, with a cutscene between the first and second. The last encounter ends in a boss wave.
    - **Advanced spawns** (`Level/AdvancedSpawnTable.cs`, `Assets/Data/Level/AdvancedSpawnTable.asset`, set on `LevelDirector`): each regular (non-boss) spawn may be swapped for an advanced enemy (tank, mage). The chance grows with the difficulty level (`LevelServices.DifficultyLevel`, the number of waves already started in the level), within per-type alive and per-wave caps. In Stage_01 the first wave has none; by the last waves about a third of spawns can be tanks.
  - **Cutscenes** (`Assets/Scripts/Cutscenes/`): a command-track sequencer, not Timeline.
    - **`Cutscene`** is a `LevelStep` with its own trigger and bounds.
    - **Start:** when it begins, it fences the player and camera, shows the letterbox (`UI/CutsceneLetterbox.cs`, which also fades the player HUD) and takes control of its **actors**.
    - **Actors:** each one is a `CutsceneActorBinding` with an `id`, a source (`Player`, a scene character, or a spawned prefab), a **start mark** with facing, an arrival mode (walk or teleport) and an end behaviour (return to gameplay, despawn, or stay idle). Every actor moves to its mark before the first scene plays.
    - **Scenes:** child `CutsceneScene` components that play in the cutscene's `scenes` order. Any number of each type can be chained:
      - **`ActionScene`:** one `ActorTrack` per actor. The tracks run in parallel; each is an ordered `[SerializeReference]` list of `ActorAction`s, picked from a type dropdown (`Core/SubclassPickerAttribute.cs` plus `Core/Editor/SubclassPickerDrawer.cs`). The actions are Move (waypoints), Wait, Face, Play Animation, Attack (visual only, no hitbox), Raise / Wait For Signal (to sync tracks), Teleport and Despawn. The scene ends when every track is done, or at `maxDuration`.
      - **`DialogueScene`:** plays a `DialogueChain` in the dialogue box.
    - **Scripted control:** characters are driven through `Core/IScriptedCharacter.cs`, which `PlayerController` (`ScriptedState`) and `EnemyController` (`EnemyScriptedState`) implement. While scripted, a character ignores input and AI and can't be hit. A walk blocked by a prop gives up with a warning, so route paths around props.
    - **Gizmos:** the bounds, trigger, marks (with labels and facing arrows) and each action scene's paths, colored per actor.
    - **Stage_01** has `Cutscene_01_Ambush` between Encounter 1 and 2: the thug and BRUTUS walk in, there's a dialogue, BRUTUS punches the thug and both leave, then a second dialogue.
  - **Dialogue** (`Assets/Scripts/Dialogue/`, data in `Assets/Data/Dialogue/`):
    - **Speakers:** `DialogueSpeaker` assets hold a name, portrait and name color. The placeholder portraits in `Assets/UI/Portraits/` are rendered from the character models.
    - **Chains:** `DialogueChain` assets (Create > Dialogue > Dialogue Chain) are lists of lines, each with a speaker, text and an optional typing speed.
    - **Dialogue box** (`UI/DialogueBox.cs`, under `HUD`): a window at the bottom of the screen with the portrait and name at the top left and typewriter text below.
    - **Controls:** South (K) finishes the typing, then advances to the next line. Holding East (L) for `skipHoldTime` fills a bar and skips the whole chain.
  - **Player HUD** (`Assets/Scripts/UI/PlayerHud.cs`, under the `HUD` canvas in Stage_01): a top-left layout in the style of Streets of Rage 4.
    - **Portrait and name:** a portrait slot (empty placeholder until art exists) and the player's name.
    - **Score:** right-aligned above the health bar, rolling up to new totals. Points come from `Player/PlayerScore.cs`: each landed hit is worth its damage × `pointsPerDamage`, and a kill adds the enemy's `EnemyConfig.scoreValue`.
    - **Health bar** (`UI/HudBar.cs`, a fill with a delayed chip) and, below it, the **special meter** (`Player/SpecialMeter.cs`). Experience collectables fill it and special attacks spend it; its context menu also has debug add/spend.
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
  - **Main menu and scene flow** (`Assets/Scenes/MainMenu.unity`, build index 0; `UI/Menus/MainMenu.cs`): New Game, Load, Settings and Exit.
    - **New Game** loads Stage_01 through `UI/SceneTransition.cs`, a fade to black that survives the scene change. It also resumes a paused game and resets the time scale.
    - **Load** is greyed out until a save system exists. **Exit** asks for confirmation, then quits.
    - **Menu building blocks** (`UI/Menus/`), shared by every menu:
      - `MenuPanel` fades a screen in and out and owns the keyboard/gamepad selection.
      - `MenuButton` is the look of a menu item: the accent color, a slide and an accent bar. Hovering with the mouse selects the item.
      - `ConfirmDialog` asks yes/no, with Cancel selected first.
      - `MenuCancelListener` handles back (UI Cancel: Esc / gamepad B).
      - Reusable prefabs are in `Assets/Prefabs/UI/`.
    - **Navigation:** every scene with menus needs an `EventSystem` with `InputSystemUIInputModule` on the project-wide actions.
  - **Settings** (`UI/Menus/SettingsMenu.cs`, `SettingsMenu.prefab`): tabs for Controls, Video, Audio and Gameplay. Only Controls has content so far.
    - **Controls tab** (`ControlsSettingsTab`): rebinds the keyboard key and gamepad button of Move (WASD parts), Punch, Kick, Dodge, Guard and Special. The list is data-driven (`RebindEntry`, one `RebindRow` per entry).
    - **Rebinding:** a key already used by another listed action is swapped onto it. Esc cancels, or listening stops on its own after a timeout.
    - **Storage:** `Core/InputBindingStore.cs` saves rebinds as binding-override JSON in PlayerPrefs and applies them to the project-wide actions before the first scene loads.
  - **Pause menu** (`UI/Menus/PauseMenu.cs`, `PauseMenu.prefab` in Stage_01): Pause (Esc / gamepad Start, the Player map's `Pause` action) opens Resume, Save, Load and Exit.
    - **Behind the menu:** the frozen game shows blurred. One frame is captured with `ScreenCapture.CaptureScreenshotIntoRenderTexture` and blurred once by `UI/ScreenBlur.cs` with the `Hidden/UI/GaussianBlur` shader (`Assets/UI/Shaders/UIBlur.shader`, `Assets/UI/Blur.mat`).
    - **Items:** Save and Load are greyed out. Exit returns to the main menu after a confirmation.
    - **`Core/GamePause.cs`:** pauses time and audio and restores the previous time scale, so pausing during the kill cam resumes in slow motion. Systems on unscaled time check `GamePause.IsPaused`: KillCam, the encounter wave gap, DialogueBox and ScreenAnnouncer.
    - **Input while paused:** `PlayerInputBehavior` only reports Pause; movement and guard read as released.
  - **Game over** (`Core/GameOver.cs`, `Level/Conditions/`, `UI/Menus/GameOverMenu.cs`): ends the run and offers Retry or Main Menu.
    - **Trigger:** `GameOver.Trigger(reason)` is the single place that ends a run, and it raises `GameOver.Triggered` once. Each lose condition is a `GameOverCondition` component; the first is `PlayerDefeatedCondition` (player `Health.Died`), on the `GameOverConditions` object in Stage_01.
    - **Player:** a fatal hit puts the player in `DefeatedState`, which ignores input and hits, slides with the hit's knockback and holds the `HurtHeavy` pose. There's no death animation yet.
    - **Enemies:** while `GameOver.IsOver`, each enemy stands down into its scripted idle state (`EnemyController.StandDown`), once it's back on its feet.
    - **Screen** (`GameOverMenu.prefab` in Stage_01): after `showDelay` (1.25 s real time) the game pauses and "GAME OVER" fades in over a blurred capture of the frame, with RETRY (selected first, reloads the current stage) and MAIN MENU. The pause menu can't open during game over.
    - **Reset:** `SceneTransition` clears the pause and game over state and resets the time scale before every scene load.
  - **Enemy spawner** (`Enemies/Spawning/EnemySpawner.cs`): spawns enemies just outside the camera view, on a random left or right side, in a random lane (the `Lane_Top` / `Lane_Center` / `Lane_Down` markers). It exposes `Spawn` / `SpawnRandom`, and a test mode keeps a set number of enemies alive.

## Tech stack

- **Unity editor:** `6000.6.10f1` (Unity 6), installed at `C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe`. Other installed versions don't match the project, so don't use them.
- **Render pipeline:** URP 17.6, with two quality tiers (`Assets/Settings/PC_RPAsset` / `PC_Renderer` and `Mobile_RPAsset` / `Mobile_Renderer`).
- **Input:** New Input System only (`activeInputHandler: 1`). Actions are defined in `Assets/InputSystem_Actions.inputactions`, which is registered as the project-wide actions asset. The `Player` map already has `Move`, `Look`, `Attack`, `Interact`, `Crouch`, `Jump`, `Sprint`, `Previous` and `Next`. Use these actions instead of the legacy `UnityEngine.Input` API.
- **Scenes:** the build list is `MainMenu` (index 0, the first scene loaded) then `Stage_01_NeonStreet`. `SampleScene` is still listed but disabled.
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
