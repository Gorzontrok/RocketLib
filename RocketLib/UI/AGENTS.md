# UI

- Call `Notification.Show` from the main thread only: it writes the host's lists unsynchronized.
- `Position`, `MaxVisible`, `MaxQueued` and `DeferUntilReady` are global, shared by every mod.
- With `DeferUntilReady` on (default), calls wait in the queue until the main menu is reached and then either the Pixel04B font resolves or the game's persistent assets have all loaded without it (60 s after host creation regardless). Setting it false opens the gate for every mod's queued calls, for good.
- Past `MaxQueued`, arrivals fold into one "N more notifications" summary.
- An exact duplicate (message, source, severity) of a shown or queued notification bumps its count badge and keeps it on screen for at least the new call's duration instead of adding one; its first `onClick` stays.
- `message` renders IMGUI rich text (`<b>`, `<i>`, `<color=…>`): strip tags from text the mod doesn't control.
- Toasts draw from a plain `OnGUI` at `GUI.depth` -1000, above every `GUI.Window` (UMM's included), and take clicks before them; never move them into a `GUI.Window`: clicking one would take keyboard focus from other windows' text fields.
