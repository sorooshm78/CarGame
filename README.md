<p align="center">
  <img src="docs/menu.png" alt="CarGame main menu" width="720">
</p>

<h1 align="center">CarGame</h1>

<p align="center">
  A top-down arcade racer built with <a href="https://godotengine.org">Godot 4</a> and C#.<br>
  Weave through traffic on an 8-lane highway for as long as you can, picking up abilities along the way. Every pixel forward is a point.
</p>

<p align="center">
  <a href="#-play"><b>Play</b></a> ·
  <a href="#-features"><b>Features</b></a> ·
  <a href="#-controls"><b>Controls</b></a> ·
  <a href="#-tuning"><b>Tuning</b></a> ·
  <a href="#-project-layout"><b>Project layout</b></a>
</p>

---

## 📸 Screenshots

| Gameplay | Pause |
|:---:|:---:|
| ![Gameplay](docs/gameplay.png) | ![Pause menu](docs/pause.png) |

| Main menu | Game over |
|:---:|:---:|
| ![Main menu](docs/menu.png) | ![Game over](docs/gameover.png) |

<p align="center">
  <img src="docs/ghost_active.png" alt="Ghost ability active: the car turns semi-transparent and passes through traffic" width="720">
  <br><sub><b>Ghost ability</b> — collect a glowing orb, press <code>Shift</code>, and drive straight through traffic while the bar drains.</sub>
</p>

---

## ▶️ Play

You need the **Godot 4 .NET (Mono) edition** — the standard build cannot run C#. The project targets Godot 4.8 and .NET 10.

1. Install [Godot 4 .NET](https://godotengine.org/download/archive/) and the [.NET 10 SDK](https://dotnet.microsoft.com/download).
2. Clone the repository:

   ```sh
   git clone https://github.com/sorooshm78/CarGame.git
   cd CarGame
   ```

3. Open the folder in Godot (or run `godot --path .` from a terminal). Godot builds the C# project on first launch.
4. Press **Play** (F5).

To build the C# assembly on its own:

```sh
dotnet build
```

---

## ✨ Features

- **Procedurally drawn world** — the road, sidewalks, trees, flowers, tire wear, asphalt grain and every car are drawn in code with `CanvasItem`. No image assets, so it stays crisp at any resolution.
- **Scrolling scenery** — grass bands, lane dashes, sidewalk joints and trees all scroll at the road's speed; tree and grain placement is hashed from the grid cell, so the world is stable while it scrolls.
- **Realistic traffic** — cars drive in lanes on a one-way 8-lane road, keep a safe following distance, and a new car only spawns when the lanes beside it are free, so there is always a way through.
- **Difficulty curve** — the road keeps accelerating the further you drive, and traffic starts sparse and gets denser over distance.
- **Smooth handling** — steering eases the car toward the pressed direction exponentially: immediate, but without snapping or overshoot. The car leans into turns.
- **Six abilities** — glowing orbs appear on the road, color-coded by ability. Drive over one to hold its charge and press `Shift` to use it. One charge is held at a time; a new orb replaces it.

  | Ability | Effect | Lasts |
  |---|---|---|
  | **Ghost** (cyan) | Car turns semi-transparent and passes through traffic | 4 s |
  | **Slow-Mo** (violet) | Road and traffic slow to half speed | 4 s |
  | **Turbo** (amber) | Road speeds up 60 % and points are doubled | 3 s |
  | **Shrink** (lime) | Car and its collision box shrink to 60 % | 5 s |
  | **Shockwave** (coral) | Instantly destroys every car within 250 px of yours | instant |
  | **Shield** (gold) | The next crash is absorbed: the other car is destroyed, you keep driving | until used |

  The pill in the bottom-right shows the held ability in its color: `SHIFT` when ready, `ACTIVE` with a draining bar while it runs, `EMPTY` once spent.

  <p align="center">
    <img src="docs/orbs.png" alt="The six ability orbs on the road: ghost, slow-mo, turbo, shrink, shockwave and shield" width="560">
  </p>
- **Full game loop** — main menu, pause menu, game-over screen with score and best, and a persistent best score saved to `user://`.
- **Polished UI** — glass panels, pill-shaped HUD, pop and fade animations, keyboard-navigable menus.

---

## 🎮 Controls

| Key | Action |
|---|---|
| `←` `→` `↑` `↓` or `W` `A` `S` `D` | Steer |
| `Shift` | Use the held ability (once picked up) |
| `Esc` | Pause / resume |
| `Enter` / `Space` | Press the focused button |
| `↑` `↓` | Move focus in menus |

Both arrow keys and WASD are bound in *Project Settings → Input Map* (`move_left`, `move_right`, `move_up`, `move_down`).

---

## 🔧 Tuning

Everything gameplay-related is an `[Export]` property, so it can be tweaked in the Godot inspector without touching code.

| Node | Property | Default | Effect |
|---|---|---|---|
| `Road` | `LaneWidth` | 80 | Lane width in pixels |
| `Road` | `LanesPerDirection` | 3 | Lanes in each direction |
| `Road` | `ScrollSpeed` | 300 | Starting road speed (px/s) |
| `Road` | `MaxScrollSpeed` | 900 | Top speed (px/s) |
| `Road` | `SpeedGain` | 6 | Acceleration (px/s²) |
| `Cars` | `MinGapTime` / `MaxGapTime` | 2.6 / 5.2 | Seconds between cars in a lane |
| `Cars` | `SideClearance` | 340 | Min distance to cars in adjacent lanes |
| `Cars` | `MinTrafficSpeed` / `MaxTrafficSpeed` | 120 / 220 | Traffic speed range (px/s) |
| `Player` | `Speed` | 420 | Player top speed (px/s) |
| `Player` | `SteeringResponse` | 14 | How quickly the car reaches the input speed (higher = snappier) |
| `Main` | `BottomMargin` | 20 | Gap under the player at the bottom edge |
| `Main` | `GhostDuration` / `SlowMoDuration` / `TurboDuration` / `ShrinkDuration` | 4 / 4 / 3 / 5 | Timed ability durations (seconds) |
| `Main` | `SlowMoMultiplier` / `TurboMultiplier` | 0.5 / 1.6 | Road speed multiplier while slow-mo / turbo runs |
| `Main` | `TurboScoreMultiplier` | 2 | Point multiplier while turbo runs |
| `Main` | `ShockwaveRadius` | 250 | Radius the shockwave clears (px) |
| `Pickups` | `FirstSpawnTime` | 6 | Seconds before the first orb appears |
| `Pickups` | `MinSpawnTime` / `MaxSpawnTime` | 9 / 16 | Seconds between orbs |

Lower `MinGapTime` / `SideClearance` for denser traffic; raise `SpeedGain` for a harder difficulty curve.

---

## 🗂 Project layout

```
.
├── main.tscn              # The game scene: road, traffic, player, HUD
├── Main.cs                # Game loop, crash detection, pause wiring
├── CarPainter.cs          # Draws every car (procedural sedan) + traffic palette
├── Save.cs                # Best score persistence (user://highscore.cfg)
├── road/                  # Road.cs: scrolling world (grass, trees, lanes, wear)
├── cars/                  # Cars.cs: traffic spawning, movement, collision
├── abilities/             # Ability.cs: ability list, names, colors, behaviors
├── pickups/               # Pickups.cs: colored orbs that grant abilities
├── player/                # Player.cs: input, steering, bounds
├── hud/                   # Score, GameOver and Pause overlays (CanvasLayers)
├── menu/                  # Main menu scene
├── ui/theme.tres          # Shared theme: fonts, glass panels, buttons, pills
└── docs/                  # Screenshots used in this README
```

---

## 📝 Notes

- The best score is stored in Godot's `user://` directory (`%APPDATA%/Godot/app_userdata/CarGame/` on Windows, `~/.local/share/godot/app_userdata/CarGame/` on Linux, `~/Library/Application Support/Godot/app_userdata/CarGame/` on macOS). Records set before the project was renamed from *Green Box* are carried over automatically.
- The game is rendered at a 960 × 540 viewport and scales with the window; the road layout recalculates on resize.

---

## 📄 License

This project is provided as-is for learning and personal use. Feel free to fork and modify it.
