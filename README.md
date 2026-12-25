[![Twitter URL](https://img.shields.io/twitter/url/https/twitter.com/deanthecoder.svg?style=social&label=Follow%20%40deanthecoder)](https://twitter.com/deanthecoder) [![GitHub Repo stars](https://img.shields.io/github/stars/deanthecoder/GoldenAxe?style=social&label=Star)](https://github.com/deanthecoder/GoldenAxe/stargazers)

# Golden Axe

**Ride a dragon, steal back your potions and take on Death Adder.** Play the 1989 arcade campaign as Ax Battler, Tyris Flare or Gilius Thunderhead in a native C# recreation for Windows, Mac and Linux. The original pixel art, music and sound effects are here, with post-processing effects not possible in the original.

As a kid I loved this game, literally spending hours watching people play at the arcade whilst I rationed out my limited money so I could play it myself. Even watching the auto-play was exciting.

This branch restores the opening seal, gold title emblem and rotating skeleton-hand selector in HD. The original title animation blends into the new painting. The forest has a sunlit stone path and moving shadows that follow each pose.

The browser draws the stage, magic tiers, bottles, health segments, lives and portraits at display resolution. The [graphics audit](GRAPHICS.md) covers the painted characters, mounts, spells and scenery across all 21 stages, including both browser expansions.

![Tyris rides a red dragon and fires at an enemy in the forest](img/dragon-ride.webp)

## Beyond the victory album

In the browser, finish Stage 9 and let the victory album play or skip it. The island map opens automatically in solo and online co-op. Press **S** to advance the story. Your party keeps its heroes and difficulty, starts the crossing with full health and two spare lives, and gains two potions per hero up to capacity.

| Stage | What to watch for |
| --- | --- |
| 10 · Glass Strand | Reef Raiders rush down your lane. Step toward the shore or the water to dodge. |
| 11 · Thorn Vault | Thorn Wraiths can slip behind you. Turn and strike while they recover. |
| 12 · Cinder Foundry | Watch the Forge Bull’s warning circle. Jump before the bright ring reaches the edge, or move outside it. |

## The Hollow Sun

After the Forge Bull falls, the lighthouse points the party north. The second browser expansion follows the original nine-stage structure, with five battles and four playable camps. Stage 13 restores health and spare lives and gives each hero up to two extra potions.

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

Both northern bosses cast more often at half health. In co-op their spells can hit everyone in the marked area. Enemy health scales with party size.

In both expansions, each crossing within a chapter restores one health segment and one potion per hero. In solo play, F5 saves the start of the current battle and F9 restores it, including when you save during its camp. After Stage 21, the epilogue returns solo players to the title and ends the online room. The desktop campaign and browser demo retain their original ending.

## What I added

- **Combat effects.** Hits spray blood in the direction of impact. Lethal blows produce a larger spray and a spreading pool where the enemy lands. Skeletons shed fragments.
- **Scenery and lighting.** Sunlight filters through the forest onto moss and fallen leaves. Mountains rise behind Turtle Village, and flickering wall torches light the castle stonework. Surface detail follows each scrolling layer on desktop and in the browser.
- **Firelight and lightning.** The ground glows red beneath Tyris’s dragon and slowly cools after the flame passes. Blue light follows the arcs of Gilius’s lightning cages and Death Adder’s bolts.
- **Moving shadows.** Fighters cast shadows that soften with distance from their feet. Circle the campfire and your shadow swings around with you, darkest at your feet.
- **Transparency and softer sprite edges.** You can see the scenery through a sword swipe. A little of the background shows through the black outlines of the fighters, while the detail inside each sprite stays crisp.
- **Particle effects.** Blue sparks drift up from potions, and smoke curls up behind dragon fire. Skeletons break through the earth in a plume of dust that drifts with the wind. When Death Adder’s axe lands, the blood spatters and stays on the stone.
- **Smoother palette transitions.** Green creeps into the trees as you cross the first forest. Later, the sky over the eagle’s back fades from blue to peach.
- **Full-campaign autoplay.** Leave the title running and watch the hero break out of a crowd, pick a moment to spend potions and take on Death Adder.
- **A little company at camp.** While the thieves make off with your potions, a frog goes hopping past the sleeping party.
- **Widescreen gameplay** shows 400 × 224 pixels on desktop. In the browser, gameplay fills the window width and shows at least 25% more horizontal scenery than the arcade view. On wider displays, the camera reveals more of the map while preserving sprite proportions. Title art and story maps retain the centered 320 × 224 layout. The browser redraws all four story maps and the victory parchment in HD.
- **Online co-op** lets two or three players share the campaign from separate browsers with a room code.
- **A gentler camera** follows the action over ledges and bridges.
- **A glint on the water** catches the swell beneath Turtle Village.

## In motion

![Tyris calls down a dragon that breathes fire across the battlefield](img/tyris-dragon.webp)

![Projected fighter shadows on the arcade scenery](img/shadows.gif)

![Highlights travelling across the water beneath Turtle Village](img/turtle-surf.gif)

## Meanwhile, at camp…

I found this little chap’s hopping animation in the original Golden Axe ROM. As far as I can tell, the arcade game never used it. I thought camp would be more fun with a frog, so here he is.

![A frog hops behind the sleeping dwarf as thieves arrive at camp](img/golden-axe-camp-frog.gif)

## Play Golden Axe

[Download Golden Axe](https://github.com/deanthecoder/GoldenAxe/releases/latest)

- **Windows x64** — Run the installer or unzip the portable version.
- **Mac** — Open the disk image for Apple Silicon or Intel and drag Golden Axe into Applications.
- **Linux x64** — Extract the archive and run `./GoldenAxe` from the extracted folder.

### Controls and difficulty

Press a key or any face button on a connected gamepad to start. On the fighter selection screen, move left or right to choose a hero and up or down to choose Easy, Arcade, or Hard, then press Attack to confirm both. Arcade is the default. Easy gives four health bars, reduces enemy health by 25%, and prevents camp thieves from stealing your potions. Arcade and Hard give three health bars. Hard increases enemy health by 25%. Difficulty is included in saved games.

| Action | Keyboard | Gamepad |
| --- | --- | --- |
| Move | Arrow keys | D-pad or left stick |
| Run | Double-tap Left or Right | Double-tap left or right on the D-pad or stick |
| Attack, choose a hero, advance dialogue or skip the map | Ctrl or S | Left face button (Xbox X / PlayStation □) |
| Jump | Space or D | Top face button (Y / △) |
| Cast magic | Tab or A | Right face button (B / ○) |
| Dismount | Shift + Space or Shift + D | Left shoulder + Jump |
| Toggle between CRT and Original | F2 (Fn + F2 on some Macs) | — |
| Toggle fullscreen | Alt + Enter (Windows/Linux), Command + Return (Mac) | — |
| Pause or resume | P | Start / Options |
| Save the start of the current area | F5 | — |
| Load the saved area | F9 | — |
| Return from hero selection to the title | Esc | Back / View / Create |

Plug in a controller at any time. Its name appears briefly in the corner. If you have several connected, press a button or move the stick or D-pad on the one you want to use.

For USB controllers without an SDL mapping, try buttons 1, 2 and 3 for attack, magic and jump. Button 5 acts as the left shoulder. Back and Start use buttons 7 and 8, or 9 and 10 on controllers with ten or more buttons. Physical labels vary by model.

CRT is on by default and softens horizontal pixel transitions while adding scanlines and subtle RGB phosphor stripes. Original shows the unfiltered pixels. The effect fades out at small window sizes to avoid banding.

Leave the title screen idle for 15 seconds to watch a hero play. Press Attack during autoplay to return to the title. Launch with `--mute` for quiet play.

There is one save slot. F5 works during play or while paused and keeps the health, lives and potions you had when you entered the area. **SAVED** briefly appears when the save succeeds. Saving in camp records the start of the area you just finished. F9 works on any screen and replaces the current game without asking.

### If macOS blocks Golden Axe on first launch

Only use these steps for a copy you downloaded directly from [this project's GitHub Releases](https://github.com/deanthecoder/GoldenAxe/releases/latest), and only if you trust the download.

1. Try opening Golden Axe from **Applications**.
2. If macOS says it can't verify the developer or check the app for malicious software, dismiss the alert. Open **System Settings → Privacy & Security**, scroll to **Security**, and click **Open Anyway** for Golden Axe.
3. Confirm the prompt and authenticate if asked. This allows this copy of the app without turning off Gatekeeper. If **Open Anyway** isn't shown, try opening the app again and return to Settings. The button is only available for about an hour after an attempt.

If macOS says the app **will damage your computer** or that it **is damaged**, don't override the warning. See [Apple's guide to opening apps safely](https://support.apple.com/en-gb/102445).

## Play in a browser

Thanks to [Kris Henriksen](https://github.com/krishenriksen), you can also run Golden Axe in a browser. It uses the same C# game code as the desktop version, compiled to WebAssembly.

You’ll need to host it yourself. If you have Docker, download or clone this repository and run the following command from the project folder.

```sh
docker compose up -d --build
```

Open [localhost:8088](http://localhost:8088/), select **Play solo**, wait for the opening seal to fade, then press **S** at the title. Rotate the fighters with **Left / Right**, change difficulty with **Up / Down**, and press **S** to confirm. Press **Attack** to advance the opening dialogue.

- Use the keyboard controls above, the on-screen buttons or a standard gamepad. Gamepads need localhost or HTTPS.
- Use **Fullscreen** to fill the screen and **CRT** or **F2** to toggle scanlines.
- **Save** and **Load** use one checkpoint per browser profile and site address. Clearing site data removes it.

Docker exposes port 8088 on all network interfaces. Keep it on a private network. To play on another device, open the host computer’s LAN address on port 8088. Run `docker compose down` to stop the server.

### Online co-op

1. Everyone opens the same game server. On another device, use the server’s network address instead of localhost.
2. The host selects **Online co-op**, chooses a fighter, room size and difficulty, leaves the code blank and clicks **Create room**. The default is three players. Choose **2 players** for a pair.
3. Each guest selects **Online co-op**, picks a fighter, enters the same eight-character code and clicks **Join room**. The lobby shows the lineup. If a fighter is already taken, the server assigns the next available one in join order.
4. The campaign starts as soon as the room fills. A three-player party includes Ax Battler, Tyris Flare and Gilius Thunderhead.

Everyone uses the usual controls on their own device. Any player can advance dialogue or pause for the team. Stay together to scroll. Each fighter has separate health and magic. The team shares spare lives. Anyone who falls with no spares rejoins when the survivors reach camp.

Rooms expire after ten minutes of waiting. Leaving or losing the connection ends the session for everyone. Save and Load are available in solo play only.

The included server synchronizes inputs over WebSockets at 60 ticks per second. For play across networks, all players need access to the same server, for example through a private VPN. If you use an HTTPS reverse proxy, forward WebSocket upgrades for `/coop` and preserve the original Host header. Room codes work on a single server instance.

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

## A couple of my other projects

I first built Golden Axe as a playable screensaver for [G33kShell](https://github.com/deanthecoder/G33kShell).

I also rebuilt Wolfenstein 3D in C# as [Wolfenshine](https://github.com/deanthecoder/Wolfenshine), with many post-processing effects.

[![The same Wolfenshine corridor split diagonally between enhanced lighting and the original-style renderer](img/wolfenshine-comparison.png)](https://github.com/deanthecoder/Wolfenshine)

## Copyright & Disclaimer

Golden Axe and all associated characters, artwork, music, sound effects and trademarks are the property of SEGA and their respective rights holders.

This is a personal, non-commercial project created for educational purposes and out of a lifelong appreciation for the original arcade game.

This unofficial project is not affiliated with, endorsed by or sponsored by SEGA. No ownership of the original game assets is claimed.

## Credits

Thank you to **atomic14** for documenting the System 16B arcade data. The campaign targets the US set 6 release. Golden Axe, its artwork, music and sound effects belong to Sega. The code license below applies to the source.

[atomic14’s Golden Axe project](https://github.com/atomic14/golden-axe)

I built this recreation with some help from OpenAI Codex.

## License

Licensed under the MIT License. See [LICENSE](LICENSE) for details.
