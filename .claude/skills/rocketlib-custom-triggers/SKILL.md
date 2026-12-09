---
name: rocketlib-custom-triggers
description: Create custom level-editor trigger actions for Broforce mods and custom bros with RocketLib's custom trigger system. Use when the user mentions creating triggers, custom trigger actions, level editor actions, the trigger system, CustomTriggerAction, CustomTriggerActionInfo, LevelStartTriggerAction, CustomTriggerStateManager, a trigger that never fires in a later level, or new trigger functionality for mods or custom bros. Applies even when the user doesn't name the skill.
---

# RocketLib Custom Triggers

A trigger is an Info class (editor settings, saved in the level) and an Action class (runtime behavior). [REFERENCE.md](REFERENCE.md) holds five triggers from shipping mods; read the one closest to the task before writing, and its Internals section when saving or loading misbehaves.

## 1. Pick the base classes

- Info: `CustomTriggerActionInfo` (override `ShowGUI`), or `LevelStartTriggerActionInfo`, which adds a "Run at level start" toggle, on by default.
- Action: `CustomTriggerAction<TInfo>` (override `Update`; you drive `state`), or `LevelStartTriggerAction<TInfo>` (override `ExecuteAction(bool isLevelStart)`; it sets `state` itself), which needs a `LevelStartTriggerActionInfo`. With "Run at level start" on, `ExecuteAction(true)` runs when the level's triggers are created at load, and the trigger firing later only marks it done; otherwise `ExecuteAction(false)` runs when the trigger fires.

## 2. Write the Info class

```csharp
using RocketLib.CustomTriggers;
using UnityEngine;

public class MyTriggerInfo : CustomTriggerActionInfo
{
    public bool myOption = true;
    public GridPoint spawnPoint = new GridPoint(0, 0);

    public override void ShowGUI(LevelEditorGUI gui)
    {
        // A LevelStartTriggerActionInfo subclass calls base.ShowGUI(gui) first
        myOption = GUILayout.Toggle(myOption, "Enable My Option");
        ShowGridPointOption(gui, spawnPoint, "Set Spawn Point");
    }
}
```

- Only public fields and properties are saved, through Json.NET: use JSON-serializable types.
- `ShowGridPointOption` shows a column/row button; clicking it lets the user pick a block, written into the `GridPoint` passed, so initialize the field. The point is in level-file coordinates: subtract `Map.lastXLoadOffset` and `Map.lastYLoadOffset` before `Map.GetBlockCenter`, as `ToMapPoint` does below.

## 3. Write the Action class

```csharp
using RocketLib.CustomTriggers;
using UnityEngine;

public class MyTrigger : CustomTriggerAction<MyTriggerInfo>
{
    public override void Start()
    {
        base.Start();
        if (info.myOption)
        {
            Vector3 position = Map.GetBlockCenter(ToMapPoint(info.spawnPoint));
            // act here
        }
        this.state = TriggerActionState.Done;
    }

    public override void Update() { }

    private static GridPoint ToMapPoint(GridPoint p)
    {
        return new GridPoint(p.collumn - Map.lastXLoadOffset, p.row - Map.lastYLoadOffset);
    }
}
```

- The game drives `state` each frame: while `Waiting`, `timeOffsetLeft` counts down, then `Start()` is called every frame until `state` changes; while `Busy`, `Update()` is called every frame; at `Done` the action is removed. Set `Busy` or `Done` in `Start()`.
- `info` is the typed Info; the inherited `Info` is the game's `TriggerActionInfo`.
- The action is constructed when the level's triggers are created at load: build or fetch prefabs there.
- A `TriggerAction` isn't a `MonoBehaviour`: pass `null` as `firedBy` to `ProjectileController.SpawnProjectileLocally`.
- Check `HeroController.PlayerIsAlive(i)` before reading `HeroController.players[i].character`.

## 4. Register it

Register before any level using the trigger loads: a saved action whose name isn't registered loads as a no-op, with a warning naming it.

```csharp
// A BroMaker custom bro
public override void RegisterCustomTriggers()
{
    CustomTriggerManager.RegisterCustomTrigger(
        typeof(MyTrigger),
        typeof(MyTriggerInfo),
        "My Mod - My Trigger Name",
        "Custom Bros",   // tag
        priority: 0      // higher appears earlier within the tag
    );
}
```

A standalone mod makes the same call in its UMM `Load(UnityModManager.ModEntry modEntry)`.

- Name triggers `"ModName - Action Description"`. Names must be unique (a second registration throws), and levels store them: never rename a shipped trigger.
- The editor lists triggers under "Modded Actions", by `[tag]`, as "Add New <name> Action" buttons, sorted by priority (descending), then name.

## 5. Share state

```csharp
CustomTriggerStateManager.SetForLevelStart("MyMod_FeatureOn", value); // staged; becomes current at the next level start
CustomTriggerStateManager.SetDuringLevel("MyMod_FeatureOn", value);   // current at once
var on = CustomTriggerStateManager.Get("MyMod_FeatureOn", false);
CustomTriggerStateManager.SetDuringLevel<List<MyType>>("MyMod_List", null); // clearing: name the type
```

- Use `SetForLevelStart` from `ExecuteAction(true)` and `SetDuringLevel` from `ExecuteAction(false)`.
- At each level start (`GameModeController.Start`, or the editor's switch into play mode): level-end callbacks run, current state is cleared, staged values become current, then level-start callbacks run. A restart loads the level again, so level-start triggers restage first. Never clear trigger state yourself.
- `RegisterLevelStartAction(callback)` and `RegisterLevelEndAction(callback)` run once, at the next level start (after or before the state swap), and are then dropped: register again per level. Use them only for work outside the state manager.

## 6. Test

In the level editor, add the action from "Modded Actions", configure it, save, and fire the trigger. Errors go to the UMM log (`UMM/Core/Log.txt` in the r2modman profile).

Offline, a trigger whose name, type and bounds match a trigger with `onlyTriggerOnce` set (the editor's "Only Trigger Once Per Play Session") that fired in an earlier level is marked triggered as its level loads, without its actions ever starting, whatever its own setting: `TriggerManager` keeps those fired triggers in a list that a level change never clears, only a pause-menu restart, the F6 debug restart or starting a campaign from the menus. Leave `onlyTriggerOnce` unset only on earlier triggers whose replay does no harm: unset, a trigger fires again each time its level reloads after the players run out of lives. Keep the flag on a cutscene trigger and empty the list after it fires and before the next level loads, as from a custom action the earlier level's exit trigger runs: `HarmonyLib.AccessTools.Method(typeof(TriggerManager), "ClearAlreadyTriggeredTriggerOnceTriggers").Invoke(null, null)`, through reflection since the method is internal. The `RegisterLevelStartAction` and `RegisterLevelEndAction` callbacks run after the next level's triggers load, too late.
