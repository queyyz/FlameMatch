# FlameMatch!

**Read the fire. Pick the right extinguisher.**

A short, free-form practice game: work out what is burning, choose the right type of extinguisher, then use it by following the PASS steps. Built with Unity 6.3 and C#. The game in this repository is generated entirely from code, and it can also run in a scene with real places.

**Status:** complete, version 1.1.0. This is a self-contained project that needs no other files or projects.

![Putting out a cooking oil fire in a pan with a wet chemical extinguisher](docs/play.png)

**[Download the game for Windows (481 MB)](https://github.com/queyyz/FlameMatch/releases/latest)**, extract all the files, then open `FlameMatch.exe`.

## Highlights
- 4 fire classes and 6 extinguisher types, covering all 24 combinations. Wrong choices have different consequences.
- Random fire mode: the game does not name the class, so you have to work it out from what is burning.
- The game checks each PASS step against what you actually do: pull the pin, aim at the base of the fire, squeeze the lever, sweep side to side.
- After each round, the game explains which extinguishers would have worked and where you went wrong. There is no score, and no player data is stored.
- A Thai-language guide can be opened at any time, and the game pauses while you read.
- Two ways to practise: a training room generated entirely from code, or 4 real places where you walk to the fire and put it out.

## How to play
1. Choose a Class A, B, C or K fire, or pick a random one.
2. Take an extinguisher that suits the fire, then pull the pin.
3. Aim at the base of the fire, hold the lever down, and sweep side to side until the fire is out.
4. If the fire gets too big or you are not sure, you can retreat at any time. That is never counted as a mistake.

| In-game guide | End-of-round summary |
|---|---|
| ![In-game table of extinguishers and fire classes](docs/guide.png) | ![End-of-round summary screen](docs/result.png) |

## Real places

![Hay in a barn, an oil leak in a garage, a server rack in a lab and a pan on a kitchen stove](docs/places.png)

| Fire | Where |
|---|---|
| **A** | A pile of hay in the barn |
| **B** | An oil leak under a car in the garage |
| **C** | A server rack in the lab |
| **K** | Frying oil on the kitchen stove |

This scene uses models from the Unity Asset Store. Their licence allows them inside a built game but not to be shared as files, so **this repo does not include the models**. To play this scene, use the game from the Releases page. When opened from the repo, the game uses the training room generated from code. The rules and the way you play are exactly the same.

If you have a scene of your own, add `FlameMatchGame` and [`Town`](Assets/FlameMatch/Game/Town.cs) to it, then set the fire position, the starting point and the extinguisher rack position for each of the 4 fire classes.

### Controls

| Action | Computer | VR headset |
|---|---|---|
| Move | W A S D | Left stick |
| Look / turn | Mouse | Turn your head / right stick |
| Choose an extinguisher | 1-6, mouse wheel, or look at one and press E | A / B, or point at one and press the right grip |
| Pull the pin | R | Left grip |
| Spray | Hold the left mouse button or Space | Hold the right trigger |
| Retreat | X | Y |
| Guide | Tab | X |
| Pause | Esc or P | Menu |

## Game rules

| Fire | Water | Foam | ABC dry chemical | CO2 | Clean agent | Wet chemical |
|---|---|---|---|---|---|---|
| **A** Wood, paper, cloth | Works | Works | Works | Reignites | Reignites | No effect |
| **B** Petrol, thinner | Spreads | Works | Works | Works | No effect | No effect |
| **C** Electrical equipment | Dangerous | Dangerous | Works | Works | Works | No effect |
| **K** Frying oil | Dangerous | Reignites | Reignites | Reignites | Reignites | Works |

- A fire starts at level 20 out of 100 and grows by 1 every second.
- A suitable extinguisher lowers the fire level by 8 per second when the spray hits the base, and by half that when it only hits the flames.
- Each extinguisher sprays for 10 seconds. You can switch to another one during a round.
- **Reignites** means the fire only dies down while you spray, then flares back up within 5 seconds. **Spreads** means the fire immediately grows by 15. **Dangerous** means the round ends at once.
- The game tells you to retreat when the fire reaches level 60, when every suitable extinguisher is empty, or when more than 60 seconds have passed.

## Open in Unity
1. Install Unity 6000.3 (6.3 LTS) through Unity Hub.
2. Download or clone this repo, then add the folder in Unity Hub.
3. Open the scene `Assets/FlameMatch/FlameMatch.unity` and press Play.

To make an `.exe`, select the Windows platform in `File > Build Profiles` and press Build. The scene and settings are already prepared.

## Code structure

| Location | Purpose |
|---|---|
| [Rules](Assets/FlameMatch/Rules) | All the rules, in plain C# with no reference to Unity: the extinguisher and fire table, fire growth, the PASS sequence and a single practice round |
| [Game](Assets/FlameMatch/Game) | The room, fires, extinguishers, player, controls and screens |
| [Editor](Assets/FlameMatch/Editor) | Rebuilds the scene and settings from the menu `FlameMatch > Rebuild project assets` |
| [RulesCheck](Tools/RulesCheck) | A set of 24 rule checks that runs without opening Unity |

Keeping the rules separate from Unity means they can be checked in a few seconds with Windows PowerShell 5.1:

```powershell
powershell -ExecutionPolicy Bypass -File Tools\RulesCheck\run-checks.ps1
```

**Technology:** Unity 6.3, C#, Universal Render Pipeline, Input System, uGUI, OpenXR

## Scope
- This is an introductory learning aid and **does not replace real firefighting training**. The table is a simplified version that has not been reviewed by an expert, and the numbers are tuned for play. In a real fire, evacuate and call 199 (Thailand's fire emergency number).
- This version was tested on Windows. The code supports VR through OpenXR, but it has not been tested on a real headset.

## Credits
- Models in the real places scene (Unity Asset Store, not included in this repo): SimplePoly City, Farm Level, Simple Garage, Free Sci-Fi Office Pack, Clean & Cozy Modular Home Pack, Free Laboratory Pack and Low Poly Office Pack
- Code: © Tanapol Treerattananupap (solo project). All rights reserved. Published as a portfolio piece.
- Font: [Sarabun](https://fonts.google.com/specimen/Sarabun), used under the [SIL Open Font License](Assets/Resources/Fonts/Sarabun-OFL.txt)
