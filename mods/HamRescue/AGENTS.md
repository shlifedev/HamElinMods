# Ham Rescue instructions

- Keep `src/Rescue.cs` independent of Unity, Elin and player state.
  The HR1 format includes the route cost rules and checkpoint tie breaks.
  Version the format if these change.
- `src/Plugin.cs` reads local map data only on opening an empty board or requesting a new capture.
  Keep names, coordinates and save identifiers out of share codes.
- `src/RescueWindow.cs` uses the game's layer stack.
  Read the clipboard only in response to Paste.
  Verify every reply by replaying it against the sender's latest request before recording a score.
- Run `pwsh mods/HamRescue/tests/Play.ps1` and `pwsh scripts/CiCheck.ps1 -Mod HamRescue -StrictGenerated`.
- On a game copy, check map edges, the Esc menu, a round trip through the clipboard, rejection of a reply to a different board and a restart with the best score retained.
