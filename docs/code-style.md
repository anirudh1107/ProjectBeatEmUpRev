# Code Style and Quality

- Every class, functions, enums identifier should be written using Pascal case and every variable identifier should be written using Camel case.
- Every C# file under `Assets/Scripts/` gets a namespace matching its directory relative to Scripts (e.g. `Scripts/Player/Combat`  → namespace `Player.Combat`).
- Ignore any code inside the `Assets/3rdParty/` folder for any guidance on code formatting, quality and practices. Only consider reading skills file inside `Assets/3rdParty/` folder for better understanding of assets.
- Prefer to define properties as public with private setters.
- Prefer using events over polling when working with Unity’s input system.
- Prefer to use hash IDs when working with animator parameters. Store the IDs in readonly fields.
- Prefer to use OnSetup() for setting up components in the Unity.Behavior.Action class.
- Prefer UnityAction over Action, including for event types;
- Always update game overview section in Claud.md whenever new feature is added in the project. Mention major features and not update or upgrade of feature.
