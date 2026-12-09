---
name: rocketlib-networking
description: Make a Broforce mod work in multiplayer through the game's RPC system with RocketLib installed — calling a static or instance method on every client with `Networking.RPC` and `[AllowedRPC]`, registering an RPC target in the game's `Registry` under one NID on every client, spawning networked objects with `Networking.Instantiate` from the owner only, destroying shared units on every game, and what RocketLib's network patches change (private base-class RPC methods, null arguments, logged RPC failures). Use when a modder asks how to sync something across players, run code on other clients, send an RPC, use `RpcSignature`, `PID.TargetAll`/`TargetOthers`, `NID`, `Registry.RegisterObject`, `IsMine`, `InstantiationController.PrefabList` or `DestroyNetworked`; when a mod feature works offline or for the host but not other players, or a unit is gone, hurt or dead on one player's game only; or when an RPC does nothing or the log shows an `[RPC]` line. Applies even when the user names neither RocketLib nor the skill.
---

# RocketLib Networking

Write against the game's `Networking` namespace; RocketLib adds no API, only [patches](https://github.com/Gorzontrok/RocketLib/tree/main/RocketLib/Network) that change the behavior marked **RocketLib**. Every client must run both the mod and RocketLib.

## 1. Pick the RPC kind

- **Static RPC**: a static method, found by class and method name; nothing to register. Use it for coordination and to register instance-RPC targets (step 4).
- **Instance RPC**: a method on an object every client has registered under the same NID (step 4). A client where the NID maps to nothing drops the call.

## 2. Write the method

1. Mark it `[AllowedRPC]`.
2. Overloading the name on one class works: the receiver calls the overload whose parameter types fit the arguments, and accepts the call when any of them carries `[AllowedRPC]`. In a subclass, declare a method with the same name and parameter types as a base class's RPC method only as an override or with its own `[AllowedRPC]`: otherwise RPCs of that name to the subclass and the classes below it can be dropped or run the wrong method.
3. Any access level works. **RocketLib**: a private method on a base class of the target's runtime type works too, unless that type or a class between the two declares a method of the same name.
4. Use only these parameter types:

   | Type | Arrives as |
   |---|---|
   | `bool`, `byte`, `char`, `short`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `string`; `int[]`, `byte[]`, `float[]`, `bool[]`, `double[]`; `Vector2`, `Vector3`, `Quaternion`, `Color`, `GridPoint`, `PID`, `NID`; enums from Assembly-CSharp or mscorlib | the value |
   | any other enum (mod or UnityEngine, `KeyCode` included) | a failed call: pass it as `int` and cast back |
   | a class instance: `GameObject`, a game or mod component | the object registered under its NID on the receiver, or `null`. **RocketLib** makes this work for mod types |
   | `null` | **RocketLib**: `null`, only when the parameter's declared type resolves on the receiver: a game or mscorlib type, or a mod type in a namespace whose first segment is its assembly's name (item 5). Otherwise the call fails on every client, the caller's own `TargetAll` run included, logged as an exception reading the arguments. Without RocketLib the call can arrive an argument short |
   | a mod struct or data class | not its contents: send its fields as separate arguments |

5. For a static RPC, put the class in a namespace whose first segment is the mod assembly's name (`MyMod.Net.Sync` in `MyMod.dll`). Otherwise resolving it throws on the receiver while decoding, silently, before RocketLib can log, and drops the call and every RPC batched after it for that client, the game's own included.

## 3. Call it

```csharp
Networking.Networking.RPC(PID.TargetAll, new RpcSignature<int, Vector3>(SomeRPC), count, position);
```

- `RpcSignature<T1, …>` has one overload per argument count.
- `PID.TargetAll` runs on the caller at once and on every other client; `PID.TargetOthers` only on the others; `PID.TargetServer` on the host only.
- Call on one client, normally the owner (`IsMine` on any `NetworkObject`; true on the host for scene objects). A call made on every client runs once per client on every client.

## 4. Register an instance RPC's target

Objects spawned with `Networking.Instantiate*` (step 5) or registered by the game already share NIDs, prefab components included. A component added at runtime needs a NID allocated on one client and registered on every client with a static RPC:

```csharp
using Networking;
using UnityEngine;

namespace MyMod
{
    public class Shield : MonoBehaviour
    {
        public static void Give(TestVanDammeAnim bro)
        {
            if (!bro.IsMine)
            {
                return;
            }
            NID nid = Registry.AllocatePlayerUniqueID();
            Networking.Networking.RPC(PID.TargetAll, new RpcSignature<TestVanDammeAnim, NID>(GiveRPC), bro, nid);
        }

        [AllowedRPC]
        private static void GiveRPC(TestVanDammeAnim bro, NID nid)
        {
            if (bro == null)
            {
                Main.mod.Logger.Log("Shield: bro is not registered on this client");
                return;
            }
            Shield shield = bro.gameObject.AddComponent<Shield>();
            Registry.RegisterObject(ref nid, shield);
        }

        public void Break(float force)
        {
            Networking.Networking.RPC(PID.TargetAll, new RpcSignature<float>(BreakRPC), force);
        }

        [AllowedRPC]
        private void BreakRPC(float force)
        {
            Destroy(this);
        }
    }
}
```

- Never call `Registry.AllocateDeterministicID`: an extra call on one client shifts every later ID there.
- `Registry.RegisterObject` returns `false` without registering when the NID or object is already registered.
- Each scene's `Registry` clears all registrations on wake: register per level, not at mod load.

## 5. Spawn networked objects

1. Call `Networking.Networking.Instantiate(prefab, position, rotation)` (or `InstantiateBuffered`) on the owner only; each call spawns on every client.
2. The prefab's GameObject must be in `InstantiationController.PrefabList`, which the spawn sends by index; otherwise `Instantiate` returns `null` silently.
3. For a mod prefab, call `InstantiationController.PrefabList.Add(prefab.gameObject)` (the GameObject, not the component) once `TFBGames.Systems.GameSystems.ResourceManager.AllPersistentAssetsLoaded` is true, with the same prefabs in the same order on every client before any spawn. A mismatched index spawns nothing or the wrong object on the receiver.
4. Keep the prefab's components the same and in the same order on every client: component NIDs are numbered by position.
5. Set the spawned object up with instance RPCs from the owner after the spawn, never from its `Awake`, which runs before it has a NID. RPCs run in arrival order, except `immediate: true` ones, which can overtake.

```csharp
if (bro.IsMine)
{
    Beacon beacon = Networking.Networking.Instantiate(beaconPrefab, bro.transform.position, Quaternion.identity);
    if (beacon == null)
    {
        Main.mod.Logger.Log("Beacon prefab is not in PrefabList");
        return;
    }
    Networking.Networking.RPC(PID.TargetAll, new RpcSignature<int>(beacon.SetupRPC), bro.playerNum);
}
```

## 6. Destroy a shared unit

- `Object.Destroy` on a `Mook` removes only your game's copy, and on another unit reaches the other games only when its `SyncDestroy` is set or its owner has syncing on. Call `NetworkObject.DestroyNetworked()` on the owner instead.
- To replace a hero that `Player.InstantiateHero` spawned (buffered), destroy it with `InstantiationController.Destroy_Networked`: hero prefabs leave `SyncDestroy` off, so a local destroy reaches the other games only while that bro's syncing is on, from the owner's first move after spawning until the bro dies.
- Where the game destroys a bro on every game itself, as `HeroController.ChangeBro` and `DropoutRPC` do to their own copy of `players[n].character`, add no networked destroy of it.

## 7. When an RPC does nothing or clients disagree

1. An instance `PID.TargetAll` call that doesn't run on the caller either: the target isn't registered there (step 4).
2. Read the UMM log on the failing client. **RocketLib** logs an exception reading the arguments, checking the method or running it as `[RocketLib] [Exception] [RPC] <method> on <target type>: <exception type> - <message>` (static: `<Namespace.Class>.<method>`), at most once per 60 s per method, target type and exception type. A startup line `[RocketLib] [Warning] <patch name>: Could not find …` means that patch didn't apply on that client.
3. Nothing reaches the UMM log when the target isn't registered on the receiver, the method lacks `[AllowedRPC]`, or a static RPC's class can't be resolved (step 2, item 5). A method name the receiver can't find logs `Method <Type>.<name> does not exist.` to Unity's player log.
4. A non-hero unit that loses health or dies on a game that doesn't own it while the owner's copy lives: that copy runs its own damage and physics. `TestVanDammeAnim.Damage` subtracts a non-hero's health on every game (a hero's only on the owner), and a copy whose position a mod syncs from the owner keeps building gravity between sync updates up to `maxFallSpeed`, past a `Mook`'s fall-death speed.
