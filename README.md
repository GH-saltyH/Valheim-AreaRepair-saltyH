# Camera Area Repair (Valheim)

A small BepInEx 5 client-side mod that repairs damaged, building pieces within a configurable radius **centered on the active camera**, not the character.

## Setup (Visual Studio 2022)

1. Install Valheim and **BepInEx 5** (Mono version).
2. Edit `Directory.Build.props`: set `ValheimDir` to the folder containing `valheim.exe`.
3. Open `CameraAreaRepair.sln` in Visual Studio 2022.
4. Build **Release | Any CPU**.
5. Copy `CameraAreaRepair/bin/Release/net48/CameraAreaRepair.dll` into `Valheim/BepInEx/plugins/`.
   Alternatively set `InstallToValheim` to `true` in `Directory.Build.props` to copy on each build.
6. Run the game. Install ConfigurationManager separately to configure in game (normally F1).

## Defaults

| Setting | Value | Description |
| --- | --- | --- |
| Enabled | true | Enable hotkey repair |
| Repair Hotkey | F7 | Key can be reassigned via ConfigurationManager |
| Radius | 20 | Meter radius, 1-100 |
| Target Filter | AllRepairablePieces | OwnOnly = your pieces; IncludeOtherPlayers = all player-built pieces; AllRepairablePieces = any repairable Piece with WearNTear, including world-generated structures |
| Show Notification | true | Display count of `WearNTear.Repair()` accepted calls |

ConfigurationManager is optional; settings are also saved to `BepInEx/config/com.saltyh.cameraarearepair.cfg`.

## Version 1.1 world-piece expansion

The new `AllRepairablePieces` mode does **not** require `Piece.IsPlacedByPlayer()` or a creator ID.
It targets any *loaded* damaged object with both `Piece` and `WearNTear` components, a valid `ZNetView`, and a pivot within the camera radius. This covers world-generated repairable building pieces, while excluding non-building `WearNTear` objects without `Piece`.

**Existing users:** BepInEx retains values already stored in the `.cfg` file. If you previously selected `OwnOnly` or `IncludeOtherPlayers`, change `Repair > Target Filter` to `AllRepairablePieces` in ConfigurationManager to enable the expanded scope. Newly generated configs default to the new mode.

This mod still invokes direct `WearNTear.Repair()` and does **not** re-enforce all vanilla hammer tool, station, stamina, ward, or interaction conditions. A repair request is not guaranteed to be applied if the network owner rejects it.

## Implementation

- Evaluated only when the hotkey is pressed, not per-frame world scanning.
- Uses `WearNTear.GetAllInstances()`, squared-distance checks, and early max-health filtering.
- Uses the vanilla `WearNTear.Repair()` network call; no direct ZDO health writes, custom RPC or Harmony.
- Scans **loaded** pieces; unloaded sectors cannot be repaired.
- Range is measured to the **piece pivot**; a long piece extending into the sphere whose pivot is outside will not match.
- Intended for use in permitted/cooperative worlds. Does not enforce workbench/tool/stamina costs, building ward permissions, or server-side creator validation. Configuration is client-side, not a security boundary.
- The displayed count is the count of successful local `Repair()` invocations, not a confirmed count of replicated server-side health updates.
- Does not require the separate ConfigurationManager assembly at compile time.

## Verification

The project is provided as source. It has **not** been compiled against your installed Valheim binaries or tested in a live game in this environment. If an API changes in a future Valheim update, rebuild against the current `assembly_valheim.dll` and related DLLs.

## Test checklist

1. F7 repairs damaged objects within radius around the camera.
2. F7 does not repair when targets are out of radius or already at full health.
3. OwnOnly skips another player's pieces; IncludeOtherPlayers includes them.
4. AllRepairablePieces includes damaged world-generated building pieces with Piece and WearNTear.
5. OwnOnly and IncludeOtherPlayers still filter on player construction.
6. In multiplayer, confirm actual health synchronization on host and client.
7. Rebind F7 from ConfigurationManager, then restart and verify persistence.
