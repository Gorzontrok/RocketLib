# CustomTriggers

- Register triggers in the mod's `Load`, before any level loads. The action name is the trigger's identity in saved levels: never rename a shipped one.
- Patches around `FileIO.SaveToBFL`, `SaveCampaign`, `SaveBFGCampaign` and the editor's Duplicate Current save each custom action as a vanilla `WeatherActionInfo` named `CUSTOMTRIGGER|<base64 JSON of {TriggerType, Data}>|<info name>`, `Data` being the info serialized by Json.NET. Any other code serializing a `MapData` or `Campaign` must encode the same way.
- An encoded action no loaded mod registers, or whose data can't be read, stays encoded through saves, runs as a no-op and logs a warning on each load.
- `CustomTriggerAction<TInfo>.info` is the typed info; the inherited `Info` is the game's `TriggerActionInfo`.
- At each level start (`GameModeController.Start`, or entering editor play mode) `CustomTriggerStateManager` copies and clears the level-end callbacks and runs the copy, clears current state, moves in the `SetForLevelStart` values, then copies and clears the level-start callbacks and runs the copy. A callback registered while they run is kept for the next level start, except a level-start callback registered by a level-end callback, which runs in the same pass.
