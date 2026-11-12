# RocketLib Custom Triggers Reference

## Internals

- Saving: patches on `FileIO.SaveToBFL`, `SaveCampaign` and `SaveBFGCampaign` replace each custom action, in level triggers and in the triggers doodads such as switches and altars carry, with a vanilla `WeatherActionInfo` named `CUSTOMTRIGGER|<base64 JSON of {TriggerType, Data}>|<info name>`, and restore the originals after the save, even when it throws. The editor's Duplicate Current (`LevelEditorGUI.ShowCampaignMenu`) is wrapped the same way.
- Loading: patches on `FileIO.LoadCampaignBytes` and `LoadLevelBytes` decode those names back into Info objects by `TriggerType`. An action whose trigger no installed mod registers, or whose data can't be read, stays a `WeatherActionInfo` with its data intact through later saves and logs a warning per trigger on each load; `TriggerFactory.CreateAction` turns it into an action that does nothing and builds the registered Action class for the rest.
- `LevelEditorGUI.ShowTriggerMenu` is replaced to list custom triggers.

## Examples

Lightly trimmed from shipping mods. `StoredHero`, `BroMakerStorage`, `BroUnlockManager` and `BMLogger` come from BroMakerLib.

### Example 1: Captain Ameribro - Spawn Shield

Shows: GridPoint selection with the load-offset correction; toggle option; LevelStartTriggerAction pattern; projectile spawning.

Info:
```csharp
using RocketLib.CustomTriggers;
using UnityEngine;

public class CaptainAmeribroActionInfo : LevelStartTriggerActionInfo
{
    public GridPoint SpawnPoint = new GridPoint(0, 0);
    public bool PermanentlyGrantShield = false;

    public override void ShowGUI(LevelEditorGUI gui)
    {
        base.ShowGUI(gui);
        ShowGridPointOption(gui, this.SpawnPoint, "Set Spawn Point");
        GUILayout.Space(10);
        PermanentlyGrantShield = GUILayout.Toggle(PermanentlyGrantShield, "Keep shield on respawn");
    }
}
```

Action:
```csharp
using RocketLib.CustomTriggers;
using UnityEngine;

public class CaptainAmeribroAction : LevelStartTriggerAction<CaptainAmeribroActionInfo>
{
    // Shield is the mod's own Projectile subclass; shieldPrefab is built once for the mod
    public static Shield shieldPrefab;

    protected override void ExecuteAction(bool isLevelStart)
    {
        GridPoint realPoint = new GridPoint(
            this.info.SpawnPoint.collumn - Map.lastXLoadOffset,
            this.info.SpawnPoint.row - Map.lastYLoadOffset);
        Vector3 spawnPoint = Map.GetBlockCenter(realPoint);

        Shield shield = ProjectileController.SpawnProjectileLocally(
            shieldPrefab, null, spawnPoint.x, spawnPoint.y, 0f, 0f, false, 0, false, false, 0f) as Shield;
        shield.permanentlyGrantShield = this.info.PermanentlyGrantShield;
    }
}
```

### Example 2: R.J. Brocready - Disable The Thing

Shows: paired toggles as an on/off choice; player iteration; CustomTriggerAction pattern; a registration that calls the base method.

Info:
```csharp
using RocketLib.CustomTriggers;
using UnityEngine;

public class RJBrocreadyActionInfo : CustomTriggerActionInfo
{
    public bool enableBecomingThing = true;

    public override void ShowGUI(LevelEditorGUI gui)
    {
        enableBecomingThing = GUILayout.Toggle(enableBecomingThing, "Enable transforming into the thing on death.");
        enableBecomingThing = !GUILayout.Toggle(!enableBecomingThing, "Disable transforming into the thing on death.");
    }
}
```

Action:
```csharp
using RocketLib.CustomTriggers;

public class RJBrocreadyAction : CustomTriggerAction<RJBrocreadyActionInfo>
{
    public override void Start()
    {
        base.Start();

        for (int i = 0; i < 4; ++i)
        {
            if (HeroController.PlayerIsAlive(i))
            {
                try
                {
                    if (HeroController.players[i].character is RJBrocready brocready)
                    {
                        brocready.SetCanBecomeThing(this.info.enableBecomingThing);
                    }
                }
                catch { }
            }
        }

        this.state = TriggerActionState.Done;
    }

    public override void Update() { }
}
```

Registration:
```csharp
using RocketLib.CustomTriggers;

// In your CustomHero class
public override void RegisterCustomTriggers()
{
    base.RegisterCustomTriggers();

    CustomTriggerManager.RegisterCustomTrigger(
        typeof(RJBrocreadyAction),
        typeof(RJBrocreadyActionInfo),
        "R.J. Brocready - Disable The Thing",
        "Custom Bros"
    );
}
```

### Example 3: Furibrosa - Summon War Rig

Shows: two GridPoint selections; prefab built in the constructor; linking the summoning player.

Info:
```csharp
public class FuribrosaSummonWarRigActionInfo : CustomTriggerActionInfo
{
    public bool StartOnGround = true;
    public GridPoint SpawnPoint = new GridPoint(0, 0);
    public GridPoint TargetPoint = new GridPoint(0, 0);

    public override void ShowGUI(LevelEditorGUI gui)
    {
        ShowGridPointOption(gui, SpawnPoint, "Set Spawn Point");
        ShowGridPointOption(gui, TargetPoint, "Set Target Point");
        GUILayout.Space(5);
        StartOnGround = GUILayout.Toggle(StartOnGround, "Spawn on the nearest ground below");
    }
}
```

Action:
```csharp
public class FuribrosaSummonWarRigAction : CustomTriggerAction<FuribrosaSummonWarRigActionInfo>
{
    public FuribrosaSummonWarRigAction()
    {
        Furibrosa.CreateWarRigPrefab();
    }

    public override void Start()
    {
        base.Start();

        Furibrosa summoner = null; // the first living Furibrosa, found with Example 2's player loop

        GridPoint realPoint = new GridPoint(info.SpawnPoint.collumn - Map.lastXLoadOffset, info.SpawnPoint.row - Map.lastYLoadOffset);
        Vector3 spawnPoint = Map.GetBlockCenter(realPoint);
        realPoint = new GridPoint(info.TargetPoint.collumn - Map.lastXLoadOffset, info.TargetPoint.row - Map.lastYLoadOffset);
        Vector3 targetPoint = Map.GetBlockCenter(realPoint);
        float direction = Mathf.Sign(targetPoint.x - spawnPoint.x);

        WarRig currentWarRig = Object.Instantiate<WarRig>(Furibrosa.warRigPrefab, spawnPoint, Quaternion.identity);
        if (info.StartOnGround)
        {
            currentWarRig.SetToGround();
        }

        currentWarRig.SetTarget(summoner, targetPoint.x,
            new Vector3(direction, currentWarRig.transform.localScale.y, currentWarRig.transform.localScale.z),
            direction, true);
        currentWarRig.gameObject.SetActive(true);

        if (summoner != null)
            summoner.currentWarRig = currentWarRig;

        state = TriggerActionState.Done;
    }

    public override void Update() { }
}
```

### Example 4: BroMaker - Force Custom Bro

Shows: multi-selection checklist; state staged at level start or set mid-level; a one-shot level-start callback; priority.

Info:
```csharp
public class ForceBroActionInfo : LevelStartTriggerActionInfo
{
    public List<string> ForcedBros = new List<string>();
    public bool EnableForced = true;

    public override void ShowGUI(LevelEditorGUI gui)
    {
        base.ShowGUI(gui);

        EnableForced = GUILayout.Toggle(EnableForced, "Enable custom bro forced spawn");
        EnableForced = !GUILayout.Toggle(!EnableForced, "Disable custom bro forced spawn");
        GUILayout.Space(15);
        GUILayout.Label("Forced Bros:");
        foreach (StoredHero hero in BroMakerStorage.Bros)
        {
            if (ForcedBros.Contains(hero.name))
            {
                if (!GUILayout.Toggle(true, hero.name))
                    ForcedBros.Remove(hero.name);
            }
            else if (GUILayout.Toggle(false, hero.name))
            {
                ForcedBros.Add(hero.name);
            }
        }
    }
}
```

Action:
```csharp
public class ForceBroAction : LevelStartTriggerAction<ForceBroActionInfo>
{
    protected override void ExecuteAction(bool isLevelStart)
    {
        try
        {
            if (info.EnableForced)
            {
                List<StoredHero> storedHeroes = new List<StoredHero>();
                foreach (string broName in info.ForcedBros)
                {
                    if (BroMakerStorage.GetStoredHeroByName(broName, out StoredHero hero))
                        storedHeroes.Add(hero);
                }
                if (storedHeroes.Count > 0)
                {
                    if (isLevelStart)
                    {
                        CustomTriggerStateManager.SetForLevelStart("forceCustomBros", true);
                        CustomTriggerStateManager.SetForLevelStart("forcedCustomBroList", storedHeroes);
                        CustomTriggerStateManager.RegisterLevelStartAction(() =>
                        {
                            if (Map.MapData != null)
                                Map.MapData.forcedBro = HeroType.Rambro;
                        });
                    }
                    else
                    {
                        CustomTriggerStateManager.SetDuringLevel("forceCustomBros", true);
                        CustomTriggerStateManager.SetDuringLevel("forcedCustomBroList", storedHeroes);
                        if (Map.MapData != null)
                            Map.MapData.forcedBro = HeroType.Rambro;
                    }
                }
            }
            else
            {
                // Mirror image: stage or set "forceCustomBros" to false and restore HeroType.Random
            }
        }
        catch (Exception ex)
        {
            BMLogger.Log("Exception in force bro trigger: " + ex.ToString());
        }
    }
}
```

Registration:
```csharp
CustomTriggerManager.RegisterCustomTrigger(
    typeof(ForceBroAction),
    typeof(ForceBroActionInfo),
    "BroMaker - Force Custom Bro",
    "Custom Bros",
    10  // Appears early in its tag
);
```

### Example 5: BroMaker - Play Custom Bro Cutscene

Shows: radio-button selection; number text field; timer in the Busy state.

Info:
```csharp
public class HeroUnlockCutsceneActionInfo : CustomTriggerActionInfo
{
    public bool finishCampaignAfterCutscene = true;
    public string broName = string.Empty;
    public float delay = 1f;

    public override void ShowGUI(LevelEditorGUI gui)
    {
        finishCampaignAfterCutscene = GUILayout.Toggle(finishCampaignAfterCutscene, "Finish campaign after cutscene");
        GUILayout.Space(5);
        GUILayout.BeginHorizontal();
        GUILayout.Label("Delay:", new GUILayoutOption[0]);
        float.TryParse(GUILayout.TextField(delay.ToString("0.00"), new GUILayoutOption[0]), out delay);
        GUILayout.EndHorizontal();
        GUILayout.Space(15);
        foreach (StoredHero hero in BroMakerStorage.Bros)
        {
            bool thisBro = hero.name == broName;
            if (thisBro)
            {
                if (!GUILayout.Toggle(true, hero.name))
                    broName = string.Empty;
            }
            else if (GUILayout.Toggle(false, hero.name))
            {
                broName = hero.name;
            }
        }
    }
}
```

Action:
```csharp
public class HeroUnlockCutsceneAction : CustomTriggerAction<HeroUnlockCutsceneActionInfo>
{
    public float timer = 0f;
    StoredHero hero;

    public override void Start()
    {
        base.Start();

        // Skip if the bro isn't found or is already unlocked
        if (!BroMakerStorage.GetStoredHeroByName(this.info.broName, out this.hero) || BroUnlockManager.IsBroUnlocked(this.info.broName))
        {
            this.state = TriggerActionState.Done;
        }
        else
        {
            this.state = TriggerActionState.Busy;
        }
    }

    public override void Update()
    {
        timer += Time.deltaTime;
        if (timer >= this.info.delay)
        {
            try
            {
                // BroMaker's unlock check and cutscene playback for this.hero
            }
            finally
            {
                this.state = TriggerActionState.Done;
            }
        }
    }
}
```

Registration:
```csharp
CustomTriggerManager.RegisterCustomTrigger(
    typeof(HeroUnlockCutsceneAction),
    typeof(HeroUnlockCutsceneActionInfo),
    "BroMaker - Play Custom Bro Cutscene",
    "Custom Bros",
    9
);
```

## Vanilla prefabs

```csharp
this.myPrefab = HeroController.GetHeroPrefab(HeroType.Rambro).projectile;
```

A custom bro's prefabs aren't reachable through `HeroType`: build them, as Furibrosa's `CreateWarRigPrefab()` does.
