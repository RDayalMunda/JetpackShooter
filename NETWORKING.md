# Networking

## Decision

- **Stack:** Netcode for GameObjects 3.3.1 with Unity Transport, on Unity 6000.7.1f1.
- **Shape:** one player hosts and also plays (listen server). Up to 7 others on the same Wi-Fi join directly.
- **Reason:** friends play in the same room, so no paid server, account or internet connection is needed.
- **Not included:** online play over the internet, moving the host role to someone else, and cheat protection.

## How it works

| Topic | Choice |
| --- | --- |
| Finding rooms | A joining device asks the Wi-Fi once a second on UDP port 47777. Hosts answer with name, players, status and version |
| Connecting | UDP port 7777. The host refuses a full room, or a game with another major or minor version. The patch number does not matter, so raise the minor version whenever the network messages change |
| Scenes | The host picks the map in the room, and the room's state carries it to everyone. Each device then loads that map itself. Netcode's scene management is off |
| Hiding in grass | No messages. Each device works out who is hidden from their position, crouching and last attack, and the host does it for bots |
| Network objects | One: `Room Link`, with `NetworkRoom` and `NetworkMatch`. Fighters and items are ordinary objects with their own ids |
| Movement | Each device moves its own player and sends 30 messages a second. Others are shown 0.1 seconds late, so they move smoothly |
| Hits | The shooter's device reports a hit, with the damage for the body part it saw. The host checks it and applies the damage. Its answer to everyone names the weapon, for the kill messages |
| Everything else | The host decides: health, deaths, respawns, bots, grenades, pickups, circles, health packs, score and time |
| Flash grenades | The host says where one goes off. Each device works out how much its own player is blinded, and the host does it for bots |
| Mines | The host says where one sticks and when it goes off. Someone who joins late gets every mine that lies in the arena |
| Jet blocker | The shooter's device reports whom the bubble met. The host checks it, and the victim's own device empties the jetpack. The shooter can meet their own bubble later. Everyone sees the electricity, because it is part of the movement state |
| Cheat terminal | Only in the Editor and in builds from the `Android Dev` profile, which defines `CHEATS`. Only the host can use it. God mode is decided by the host. Unlimited ammo and fuel are sent to the player's own device, which counts them |
| Healing over time | Each device counts it for every fighter. Every hit from the host carries the exact health, so they stay in step |
| Playing alone | Uses the same path as hosting, so there is only one set of rules |

## Where the code is

- `Scripts/Network`: connecting, finding rooms and all messages.
- `Scripts/Cheats`: the cheat terminal, which acts through `Match` like everything else.
- `Scripts/Match/Match.cs`: the rules. `Decides` is true only on the host.

## Settings that matter

- **Run in background** is on, so a PC host keeps running when its window is not in front.
- **Android permissions:** internet, and Wi-Fi multicast (added by `Editor/WifiPermission.cs`).
- **Lost connection:** a device gives up after 10 seconds of silence.
- Netcode for Entities comes along as a dependency. Its automatic start is turned off.
