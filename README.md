# Golden Axe · HD widescreen and online co-op

Play **21 stages** solo or with **two or three players** in separate browsers. Take Ax Battler, Tyris Flare and Gilius Thunderhead through the original nine stages, then sail for the island and follow the lighthouse north in **The Hollow Sun**.

[Play in a browser](#play-in-a-browser) · [Online co-op](#online-co-op) · [Game previews](#game-previews) · [Controls](#controls-and-difficulty) · [Campaign guide](#campaign-guide) · [Desktop](#desktop)

[![Three players fighting together in the Stage 1 forest, with separate magic meters and health bars](img/browser/three-player-coop.webp)](img/browser/three-player-coop.webp)

*Stage 1 in a three-player room. Each fighter has their own health and magic. The party shares spare lives.*

## Play in a browser

The `visual-overhaul` branch includes the browser game and its co-op server. One person hosts the game. Everyone else just needs a browser and the server address.

With Git and Docker Compose installed, start a fresh copy with these commands.

```sh
git clone --branch visual-overhaul https://github.com/krishenriksen/GoldenAxe.git
cd GoldenAxe
docker compose up -d --build
```

Already on this branch? Run only the last command from the project folder. Open [localhost:8088](http://localhost:8088/) when the build finishes. To stop the server, run `docker compose down`.

Select **Play solo** and let the opening seal fade. Press **S** at the title, use **Left / Right** to rotate the heroes, choose difficulty with **Up / Down**, then press **S** to confirm. Press **S** again to advance dialogue or a story map.

**Save** and **Load** use one checkpoint per browser profile and site address. A save records the start of the current battle, including the health, potions and lives you had then. Saving at camp records the preceding battle. Loading replaces the current game immediately. Clearing site data removes the checkpoint.

### Online co-op

1. **Host** — Select **Online co-op**, choose a fighter and difficulty, then pick **2 players** or **3 players**. Leave the room code blank and select **Create room**.
2. **Invite** — Share the server address and eight-character room code. On the same network, guests open the host’s LAN address on port 8088, for example `http://192.168.1.25:8088/`. On a guest device, `localhost` points to that device.
3. **Guests** — Open **Online co-op**, choose a fighter, enter the code and select **Join room**. If two people pick the same hero, the server assigns the next available one in join order.

The game starts when the room fills. Stay together to scroll. Anyone can pause or advance the story. A player who falls with no spare lives can rejoin at the next camp if a teammate survives.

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

Both expansions start automatically in the browser, including in an online room. Finish Stage 9 and watch or skip the victory album. The same party and difficulty carry over to the island and then to the north. The desktop game and browser autoplay demo end with the original campaign.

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

At the start of each expansion, the party regains full health and two spare lives. Each hero receives up to two extra potions. Between battles in an expansion, each hero recovers one health segment and one potion. Enemy health scales with party size. After Stage 21, the epilogue returns solo players to the title and closes online rooms.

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

**Easy** gives four health bars, reduces enemy health by 25%, and prevents camp thieves from stealing your potions. **Arcade** is the default. Arcade and **Hard** give three health bars. Hard increases enemy health by 25%. Difficulty is included in saved games.

## Hosting options

Docker exposes port 8088 on all network interfaces. Keep the game on a private network. For play across networks, give everyone access to the same host through a private VPN.

The included server synchronizes inputs over WebSockets at 60 ticks per second. Room codes work on a single server instance. If you use an HTTPS reverse proxy, forward WebSocket upgrades for `/coop` and preserve the original `Host` header. Static hosting supports solo play only.

### Build without Docker

Install the .NET 8 SDK, Python 3 with Pillow, and Node.js. The browser project uses the game sources and existing assets directly. It does not require the desktop submodules. Run these commands from the project folder.

```sh
python3 Browser/pack.py
dotnet publish Browser/Browser.csproj -c Release -o dist
dotnet publish BrowserServer/BrowserServer.csproj -c Release -o dist
cd dist
dotnet BrowserServer.dll --urls http://0.0.0.0:8088
```

Open [the local game](http://127.0.0.1:8088/). For solo play on a static web server, serve the contents of `dist/wwwroot` and set the MIME type for `.wasm` to `application/wasm`. The packer converts PNGs and decompresses Brotli data before compilation. Run it again after changing the assets. See the [asset notice](GoldenAxe/Assets/GoldenAxe/NOTICE.txt) for credits and usage information.

## Desktop

The [upstream desktop releases](https://github.com/deanthecoder/GoldenAxe/releases/latest) cover the original nine-stage campaign. For the HD graphics shown above, online co-op and both expansions, [run this branch in a browser](#play-in-a-browser).

- **Windows x64** — Run the installer or unzip the portable version.
- **Mac** — Open the disk image for Apple Silicon or Intel and drag Golden Axe into Applications.
- **Linux x64** — Extract the archive and run `./GoldenAxe` from the extracted folder.

<details>
<summary>Desktop controls, display settings and macOS launch help</summary>

The desktop build on this branch uses a 400 × 224 widescreen view. Toggle fullscreen with **Alt + Enter** on Windows or Linux, or **Command + Return** on Mac.

Plug in a controller at any time. Its name appears briefly in the corner. If you have several connected, press a button or move the stick or D-pad on the one you want to use.

For USB controllers without an SDL mapping, try buttons 1, 2 and 3 for attack, magic and jump. Button 5 acts as the left shoulder. Back and Start use buttons 7 and 8, or 9 and 10 on controllers with ten or more buttons. Physical labels vary by model.

CRT is on by default and softens horizontal pixel transitions while adding scanlines and subtle RGB phosphor stripes. Original shows the unfiltered pixels. The effect fades out at small window sizes to avoid banding.

Leave the title screen idle for 15 seconds to watch a hero play. Press Attack during autoplay to return to the title. Launch with `--mute` for quiet play.

There is one save slot. F5 works during play or while paused and keeps the health, lives and potions you had when you entered the area. **SAVED** briefly appears when the save succeeds. Saving in camp records the start of the area you just finished. F9 works on any screen and replaces the current game without asking.

### If macOS blocks Golden Axe on first launch

Only use these steps for a copy you downloaded directly from [the upstream GitHub Releases](https://github.com/deanthecoder/GoldenAxe/releases/latest), and only if you trust the download.

1. Try opening Golden Axe from **Applications**.
2. If macOS says it can't verify the developer or check the app for malicious software, dismiss the alert. Open **System Settings → Privacy & Security**, scroll to **Security**, and click **Open Anyway** for Golden Axe.
3. Confirm the prompt and authenticate if asked. This allows this copy of the app without turning off Gatekeeper. If **Open Anyway** isn't shown, try opening the app again and return to Settings. The button is only available for about an hour after an attempt.

If macOS says the app **will damage your computer** or that it **is damaged**, don't override the warning. See [Apple's guide to opening apps safely](https://support.apple.com/en-gb/102445).

</details>

### Earlier desktop previews

[Dragon ride](img/dragon-ride.webp) · [Dragon summon](img/tyris-dragon.webp) · [Moving shadows](img/shadows.gif) · [Turtle Village surf](img/turtle-surf.gif) · [Camp frog](img/golden-axe-camp-frog.gif)

## Credits

[Dean Edis](https://github.com/deanthecoder/GoldenAxe) built the C# recreation, originally as a playable screensaver for [G33kShell](https://github.com/deanthecoder/G33kShell). His other projects include [Wolfenshine](https://github.com/deanthecoder/Wolfenshine), a C# recreation of Wolfenstein 3D.

[Kris Henriksen](https://github.com/krishenriksen) brought the game to the browser with WebAssembly. This fork adds widescreen play, online co-op, the HD presentation and both expansions. Development included help from OpenAI Codex.

Thanks to [atomic14](https://github.com/atomic14/golden-axe) for documenting the System 16B arcade data. The campaign targets the US set 6 release.

## Copyright & Disclaimer

Golden Axe and all associated characters, artwork, music, sound effects and trademarks are the property of SEGA and their respective rights holders.

This is a personal, non-commercial project created for educational purposes and out of a lifelong appreciation for the original arcade game.

This unofficial project is not affiliated with, endorsed by or sponsored by SEGA. No ownership of the original game assets is claimed.

## License

The [MIT License](LICENSE) covers the source code. See the [asset notice](GoldenAxe/Assets/GoldenAxe/NOTICE.txt) for artwork, audio and game data.
