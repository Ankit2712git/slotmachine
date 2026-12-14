# Jackpot Slot Machine (Unity)

A retro arcade 3-reel slot machine game built in **Unity 6 (`6000.3.4f1`)** with modular C# architecture, cryptographically backed unbiased RNG, physics-inspired reel animations, synthesized arcade audio, and a clean uGUI interface.

---

## Game Overview

**Jackpot Slot Machine** simulates a classic 3-reel mechanical slot cabinet:
- **Starting Credits:** `1,000 G` (with a built-in `1,000 G` refill prompt if credits run out)
- **Bet Options:** `10 G`, `25 G`, `50 G`, `100 G`, `250 G` (via Left/Right arrow controls or `MAX` shortcut)
- **Controls:** Click the **Cabinet Lever**, click the **SPIN** button, or press `Space` / `Enter`
- **Winning Logic:** Strict **3-of-a-kind** evaluation across the center payline—the player wins when all three reels land on the same symbol.

### Winning Combinations & Paytable

| Symbol | Reel Weight | 3-of-a-Kind Payout | Bonus |
| --- | :---: | :---: | --- |
| **Lucky 7** (`slot-symbol1`) | 12% | **50× Bet** | **JACKPOT!** Fanfare + Gold Sparkle Burst |
| **Triple BAR** (`slot-symbol4`) | 18% | **20× Bet** | Big Win Chime |
| **Golden Bell** (`slot-symbol3`) | 24% | **10× Bet** | **+3 Free Spins (with 2× Win Multiplier)** |
| **Cherry** (`slot-symbol2`) | 46% | **5× Bet** | Win Chime |

- **Base RTP:** `82.8%` from standard 3-of-a-kind matches (`~92%` effective RTP including Bell Free Spins at `2×`).

---

## Bonus Features

1. **Free Spins (`3× Golden Bell`):** Awards **3 Free Spins** that spin without deducting credits and double (`2×`) all winning payouts during the bonus round.
2. **Jackpot Suspense / Anticipation:** When Reels 1 and 2 land on matching symbols, the third reel spins slightly longer with a golden anticipation glow and elevated tick pitch.
3. **Double-or-Nothing Gamble (`2× GAMBLE`):** After any winning spin, an optional `2× GAMBLE` button lets the player risk their win in a fair `50/50` RNG modal (`YES` / `NO`).
4. **Paytable & Session Stats Modal:** Displays live symbol weights, payout multipliers, theoretical RTP, total spins, total wins, best win, and net profit.
5. **Synthesized Retro Arcade Audio:** Custom `.wav` sound effects (`Assets/Sounds/`) with pitch-varied reel ticks, ascending reel-stop thuds, win chimes, bonus chords, and jackpot fanfare, plus a live `SFX: ON/OFF` toggle.

---

## Instructions to Run WebGL Build

> **Note on `/Build/WebGL`:** The local Unity `6000.3.4f1` installation on this machine is missing `PlaybackEngines/WebGLSupport/BuildTools/prejs`, which prevented exporting `/Build/WebGL` directly during this session. Once WebGL Build Support is repaired/reinstalled via **Unity Hub**, generate the build in one click from the Unity Editor menu:
>
> `Tools → Slot Machine → Build WebGL (Release)`
>
> This writes the ready-to-serve output directly to `Build/WebGL/` with **Gzip compression** and **Decompression Fallback** enabled.

### Serving & Playing Locally
Browsers block `file://` WebGL execution due to CORS/Wasm security policies. Serve `Build/WebGL/` over any local HTTP server:

```bash
# Option 1: Python 3
cd Build/WebGL
python -m http.server 8000

# Option 2: Node.js
npx serve Build/WebGL -l 8000
```

Then open **http://localhost:8000** in Chrome, Edge, or Firefox.

---

## Thought Process & Architecture

1. **3-Layer Modular Separation (`Assets/Scripts/`):**
   - **`Core` (`SlotMachine.Core`):** `IRandomNumberGenerator`, `CryptoRandomGenerator` (rejection-sampled `System.Security.Cryptography.RandomNumberGenerator` eliminating modulo bias), `SeededRandomGenerator` (for deterministic tests), `Ease` tween curves, and `Palette` single-source color tokens.
   - **`Data` (`SlotMachine.Data`):** `SlotMachineConfig` (`ScriptableObject`), immutable `SlotMachineRules`, `SymbolDefinition`, and `SpinOutcome`.
   - **`Runtime` (`SlotMachine.Runtime`):**
     - `SlotMachineEngine` is **pure C#** with zero `UnityEngine` references, making RNG odds, winning logic, free spins, and gamble rules fast and deterministic to unit-test.
     - Thin `MonoBehaviour` bridges (`SlotMachineController`, `SlotReelView`, `LeverAnimatorView`) handle Unity lifecycle, Input System shortcuts (`Space`/`Enter`), Animator triggers, and pooled masked reel scrolling (`RectMask2D`).
   - **`UI` (`SlotMachine.UI`) & `Audio` (`SlotMachine.Audio`):** Event-driven HUD (`SlotHudView`), modals (`PaytableModalView`, `PromptModalView`), win VFX (`WinEffectsView`), and `SlotAudioController`.
2. **Smooth Reel Physics (`SlotReelView`):**
   - Each reel pools 5 vertical symbol cells inside a pixel-aligned `108×210` `RectMask2D` window behind `slot-machine4.png`.
   - Spins run through three phases: upward wind-up anticipation (`-14 px`), high-speed circular wrap scrolling (`2000 px/s`), and staggered `OutCubic` deceleration with a damped overshoot bounce (`-10 px`) so the target symbol locks cleanly onto the center payline.
3. **Verification:**
   - **9/9 EditMode NUnit tests** (`Assets/Scripts/Tests/EditMode/`) verify unbiased `CryptoRandomGenerator` range/distribution, strict 3-of-a-kind matching (including 2-of-a-kind negative checks), Bell Free Spins (`2×`), Double-or-Nothing gamble outcomes, credit refill logic, and RTP bounds.
   - **PlayMode verification** in Unity `6000.3.4f1` validated live HUD credit tweening, reel alignment, Paytable modal, and Prompt (`YES`/`NO`) modal rendering.

---

## Project Folder Structure

```text
Assets/
├── Animations/          # LeverAnimator.controller, LeverIdle.anim, LeverPull.anim
├── Prefabs/             # SlotMachineCabinet, SlotMachineCanvas, SlotReel, SymbolCell, WinSparkleVFX
├── Scenes/              # SlotMachine.unity
├── Scripts/
│   ├── Core/            # RNG interfaces & implementations, Ease, Palette (SlotMachine.Core.asmdef)
│   ├── Editor/          # SlotAssetImporter, SlotProjectBuilder (SlotMachine.Editor.asmdef)
│   ├── SlotMachine/
│   │   ├── Audio/       # SlotAudioController (SlotMachine.Audio.asmdef)
│   │   ├── Data/        # ScriptableObject Config, Rules, Outcomes (SlotMachine.Data.asmdef)
│   │   ├── Runtime/     # Pure C# SlotMachineEngine & reel/lever views (SlotMachine.Runtime.asmdef)
│   │   └── UI/          # HUD, Paytable modal, Prompt modal, WinEffects (SlotMachine.UI.asmdef)
│   └── Tests/EditMode/  # NUnit unit tests (SlotMachine.Tests.EditMode.asmdef)
├── Sounds/              # 8 synthesized retro arcade .wav SFX
└── UI/
    ├── Materials/       # SparkleParticle.mat
    └── Sprites/         # Provided slot cabinet, symbol, button, and popup sprites
```
