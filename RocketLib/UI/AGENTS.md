# UI

- Call `Notification.Show` from the main thread only: it writes the host's lists unsynchronized.
- `Position`, `MaxVisible`, `MaxQueued` and `DeferUntilReady` are global, shared by every mod.
- With `DeferUntilReady` on (default), calls wait in the queue until the main menu is reached and then either the Pixel04B font resolves or the game's persistent assets have all loaded without it (60 s after host creation regardless). Setting it false opens the gate for every mod's queued calls, for good.
- Past `MaxQueued`, arrivals fold into one "N more notifications" summary. An exact duplicate (message, source, severity) of a shown or queued notification bumps its count badge instead of adding one.
