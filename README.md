# Golden Axe · HD widescreen and online co-op

Play **21 stages** solo or with **two or three players** in separate browsers. Take Ax Battler, Tyris Flare and Gilius Thunderhead through the original nine stages, then sail for the island and follow the lighthouse north in **The Hollow Sun**.

[Play in a browser](#play-in-a-browser) · [Online co-op](#online-co-op) · [Game previews](#game-previews) · [Controls](#controls-and-difficulty) · [Campaign guide](#campaign-guide) · [Hosting](#hosting-options)

[![Three players fighting together in the Stage 1 forest, with separate magic meters and health bars](img/browser/three-player-coop.webp)](img/browser/three-player-coop.webp)

*Stage 1 in a three-player room. Each fighter has their own health and magic. The party shares spare lives.*

## Play in a browser

Golden Axe runs in the browser. The repository includes a WebAssembly game client and a co-op server. One person hosts the game. Everyone else just needs a browser and the server address.

With Git and Docker Compose installed, start a fresh copy with these commands.

```sh
git clone https://github.com/krishenriksen/GoldenAxe.git
cd GoldenAxe
docker compose up -d --build
```

Already have a current checkout? Run only the last command from the project folder. Open [localhost:8088](http://localhost:8088/) when the build finishes. To stop the server, run `docker compose down`.

Select **Play solo** and let the opening seal fade. Press **S** at the title, use **Left / Right** to rotate the heroes, choose difficulty with **Up / Down**, then press **S** to confirm. Press **S** again to advance dialogue or a story map.

To watch the game play itself, leave the title screen idle for 15 seconds. The demo plays through all 21 stages with unlimited lives (∞). The hero still takes damage and respawns. After the final epilogue, the demo returns to the title. Press **S** during a demo battle to return to the title early.

**Save** and **Load** use one checkpoint per browser profile and site address. A save records the start of the current battle, including the equipment, health, potions and lives you had then. Saving at camp records the preceding battle. Loading replaces the current game immediately. Clearing site data removes the checkpoint.

### Online co-op

1. **Host** — Select **Online co-op**, choose a fighter and difficulty, then pick **2 players** or **3 players**. Leave the room code blank and select **Create room**.
2. **Invite** — Share the server address and eight-character room code. On the same network, guests open the host’s LAN address on port 8088, for example `http://192.168.1.25:8088/`. On a guest device, `localhost` points to that device.
3. **Guests** — Open **Online co-op**, choose a fighter, enter the code and select **Join room**. If two people pick the same hero, the server assigns the next available one in join order.

The game starts when the room fills. Stay together to scroll. Anyone can pause or advance the story. A player who falls with no spare lives can rejoin at the next camp if a teammate survives.

Across all campaigns, enemies and bosses have **50% more health with two players** (rounded up) and **double health with three**. The room size sets this bonus for the whole run, even while a teammate is down. Enemy attacks deal the same damage as in solo play.

**Rooms expire after ten minutes of waiting.** Leaving or losing the connection ends the session for everyone. Saving and loading are available in solo play only. See [hosting options](#hosting-options) for remote play and builds without Docker.

## Game previews

These screenshots come from the browser build. Select any image to open it at full size.

| Title screen | Hero selection |
| --- | --- |
| [![Gold title emblem emerging from blue clouds](img/browser/title.webp)](img/browser/title.webp) | [![The heroes on the rotating skeleton hand beside the difficulty choices](img/browser/hero-selection.webp)](img/browser/hero-selection.webp) |
| **Stage 1 · Dragon summon** | **Stage 3 · Turtle Village** |
| [![Tyris summons a dragon that breathes fire over the forest path](img/browser/dragon-summon.webp)](img/browser/dragon-summon.webp) | [![Ax Battler rides a blue dragon along the waterfront above the surf](img/browser/turtle-village.webp)](img/browser/turtle-village.webp) |

The game fills the browser width and shows at least 25% more horizontal scenery than the arcade view. The original hero selection, stage label, magic tiers and health bars keep their familiar layout. The browser draws fighters and the HUD at display resolution over a cached background, so a moving character can change pose without repainting the entire landscape.

Watch the shadows move around the campfire, the surf break below Turtle Village and the ground glow after a spell. Hits spray blood in the direction of impact. Lethal blows leave pools, and skeletons shed fragments. The [graphics audit](GRAPHICS.md) covers the artwork, effects and remaining limitations for every stage.

## Campaign guide

| Chapter | Stages | What to expect |
| --- | --- | --- |
| Original campaign | 1–9 | Five battles and four thief camps, ending with Death Adder and the victory album |
| Island expansion | 10–12 | Three battlefields, thirteen encounters and the Forge Bull |
| The Hollow Sun | 13–21 | Five battles, four playable camps and two new bosses |

Both expansions start automatically in the browser, including in an online room. Finish Stage 9 and watch or skip the victory album. The same party and difficulty carry over to the island and then to the north.

### Beyond the victory album

| Stage 10 · Glass Strand | Stage 12 · Cinder Foundry |
| --- | --- |
| [![Ax faces two Reef Raiders below the lighthouse at low tide](img/browser/glass-strand.webp)](img/browser/glass-strand.webp) | [![The Forge Bull winds up a slam inside a glowing ring in front of the furnace](img/browser/forge-bull.webp)](img/browser/forge-bull.webp) |

Reef Raiders rush straight down your lane on **Glass Strand**. Step toward the surf to dodge. In **Stage 11 · Thorn Vault**, turn as soon as a Thorn Wraith slips behind you. At **Cinder Foundry**, jump before the Forge Bull’s bright ring reaches the outer circle or move beyond it.

### The Hollow Sun

| Stage 15 · Amberwood | Stage 20 · Aurora camp |
| --- | --- |
| [![All three heroes facing Fox Duelists at a woodland shrine](img/browser/amberwood.webp)](img/browser/amberwood.webp) | [![Thieves approach a sleeping hero under the northern lights](img/browser/aurora-camp.webp)](img/browser/aurora-camp.webp) |
| **Stage 17 · Veyra the Stormcaller** | **Stage 21 · Aurel the Hollow King** |
| [![Veyra calls lightning down on a marked circle on the bridge](img/browser/veyra.webp)](img/browser/veyra.webp) | [![Aurel marks two crossing lanes of fire on the floor of Eclipse Keep](img/browser/aurel.webp)](img/browser/aurel.webp) |

<details>
<summary>Stage-by-stage guide and boss tactics</summary>

| Stage | What to watch for |
| --- | --- |
| 13 · Whalegrave Bay | Tusk Mariners charge alongside Reef Raiders. Move across the path to evade them. |
| 14 · Wreck camp | Chase the thieves and recover stolen potions. |
| 15 · Amberwood | Fox Duelists crouch before leaping forward with their blades. |
| 16 · Woodland camp | Thieves approach from both sides of the fire. |
| 17 · Skychain Pass | **Veyra the Stormcaller** marks a circle on the bridge. Run outside it or jump before the lightning lands. |
| 18 · High camp | A third thief joins the raid. |
| 19 · Mirror Glacier | Watch for Thorn Wraiths behind you as the Mariners charge. |
| 20 · Aurora camp | Recover supplies before the last battle. |
| 21 · Eclipse Keep | **Aurel the Hollow King** ignites two crossing lanes. Move diagonally out of both or jump before they catch fire. |

Each spell targets a fixed spot. Step away as soon as the warning appears. Both bosses cast more often at half health, and a single spell can hit several teammates.

</details>

At the start of each expansion, the party regains full health and two spare lives. Each hero receives up to two extra potions. Between battles in an expansion, each hero recovers one health segment and one potion.

After Stage 21, **First Light** tells the story of the voyage home. A quill then writes **Fin** on the northern chart beside your victorious party. Press **S** to advance each screen separately or let them play out. The celebration ends with a return to the title in solo play and closes the room in online co-op.

## Controls and difficulty

The browser accepts a keyboard, on-screen controls or a standard gamepad. Gamepads need localhost or HTTPS. Use **Fullscreen** to fill the display and **CRT** to toggle scanlines.

| Action | Keyboard | Gamepad |
| --- | --- | --- |
| Move | Arrow keys | D-pad or left stick |
| Run | Double-tap Left or Right | Double-tap left or right on the D-pad or stick |
| Attack, choose a hero, advance dialogue or skip the map | Ctrl or S | Left face button (Xbox X / PlayStation □) |
| Jump | Space or D | Top face button (Y / △) |
| Cast magic | Tab or A | Right face button (B / ○) |
| Dismount | Shift + Space or Shift + D | Left shoulder + Jump |
| Toggle CRT | F2 (Fn + F2 on some Macs) | — |
| Pause or resume | P | Start / Options |
| Save a solo checkpoint | F5 | — |
| Load a solo checkpoint | F9 | — |
| Return from hero selection to the title | Esc | Back / View / Create |

**Easy** gives four health bars and prevents camp thieves from stealing your potions. **Arcade** is the default. Arcade and **Hard** give three health bars. Difficulty is included in saved games.

Each enemy, including bosses, rolls its maximum health once when it spawns. In solo play, a soldier with 16 base HP gets **10–14 HP on Easy**, **14–18 on Arcade** and **20–24 on Hard**. The [co-op bonus](#online-co-op) applies after the roll. Everyone in the room sees the same result.

Red bars above enemies show remaining health. The gold trail shows how much damage the last hit dealt. Expansion bosses with a named health meter keep it at the top of the screen.

## Equipment drops

Walk over glowing gear to equip it. The first defeated enemy drops a weapon, then drops rotate through shields, armor and weapons. Every other enemy drops gear, and knights, giants and bosses always drop gear when defeated on solid ground. Unclaimed gear disappears after 12 seconds or when left behind. Stage clear distributes remaining upgrades to eligible heroes.

Each player has three independent slots. Ax and Tyris wield swords. Gilius uses axes. **Pause** to inspect the party’s equipment and bonuses. The ring around a shield fills as it recharges. A ready shield automatically blocks one frontal enemy melee strike on foot.

| Tier | First stage | Melee damage bonus | Shield recharge | Armor reduction |
| --- | ---: | ---: | ---: | ---: |
| Steel | 1 | +1 | 8 seconds | 15% |
| Ember | 7 | +2 | 6 seconds | 25% |
| Sun | 13 | +3 | 4 seconds | 35% |

Armor rounds protection to whole health points and leaves at least one point of damage. Pits remain lethal. Weaker and duplicate items can restore up to 2 HP without replacing stronger gear. If players reach an item together, an upgrade takes priority over healing. Equipment survives respawns, camps and campaign crossings. Older saves start with empty slots.

## Hosting options

Docker exposes port 8088 on all network interfaces. Keep the game on a private network. For play across networks, give everyone access to the same host through a private VPN.

The included server synchronizes inputs over WebSockets at 60 ticks per second. Room codes work on a single server instance. If you use an HTTPS reverse proxy, forward WebSocket upgrades for `/coop` and preserve the original `Host` header. Static hosting supports solo play only.

### Build without Docker

Install the .NET 8 SDK, Python 3 with Pillow, and Node.js. The browser project uses the game sources and assets in `GoldenAxe/` directly. Run these commands from the project folder.

```sh
python3 Browser/pack.py
dotnet publish Browser/Browser.csproj -c Release -o dist
dotnet publish BrowserServer/BrowserServer.csproj -c Release -o dist
cd dist
dotnet BrowserServer.dll --urls http://0.0.0.0:8088
```

Open [the local game](http://127.0.0.1:8088/). For solo play on a static web server, serve the contents of `dist/wwwroot` and set the MIME type for `.wasm` to `application/wasm`. The packer converts PNGs and decompresses Brotli data before compilation. Run it again after changing the assets. See the [asset notice](GoldenAxe/Assets/GoldenAxe/NOTICE.txt) for credits and usage information.

### Development and tests

The solution contains the WebAssembly client in [Browser](Browser), the WebSocket server in [BrowserServer](BrowserServer) and the [gameplay tests](GoldenAxe.Tests). The client and test runner compile the same C# game sources through [GameSources.props](GoldenAxe/GameSources.props).

Run `dotnet test GoldenAxe.Tests -c Release` with the .NET 8 SDK. The tests read the bundled source images directly. To check the full browser build, run `docker compose build`. To build the solution with the SDK, run `python3 Browser/pack.py` first so the client can embed its data.

## Credits

[Dean Edis](https://github.com/deanthecoder/GoldenAxe) built the original C# recreation.

[Kris Henriksen](https://github.com/krishenriksen) brought the game to the browser with WebAssembly. This fork adds widescreen play, online co-op, the HD presentation and both expansions. Development included help from OpenAI Codex.

Thanks to [atomic14](https://github.com/atomic14/golden-axe) for documenting the System 16B arcade data. The campaign targets the US set 6 release.

## Copyright & Disclaimer

Golden Axe and all associated characters, artwork, music, sound effects and trademarks are the property of SEGA and their respective rights holders.

This is a personal, non-commercial project created for educational purposes and out of a lifelong appreciation for the original arcade game.

This unofficial project is not affiliated with, endorsed by or sponsored by SEGA. No ownership of the original game assets is claimed.

## License

The [MIT License](LICENSE) covers the source code. See the [asset notice](GoldenAxe/Assets/GoldenAxe/NOTICE.txt) for artwork, audio and game data.
