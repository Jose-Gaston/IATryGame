<p align="center">
  <img src="docs/images/banner.gif" alt="PNG: Pony Not Genuine. A wooden horse on wheels and the cast of the game on a shelf" width="960">
</p>

<p align="center">
  <a href="https://truesoul.itch.io/png-pony-not-genuine"><b>▶ Play it in your browser</b></a>
  &nbsp;·&nbsp; English &nbsp;·&nbsp; <a href="README.es.md">Español</a>
</p>

# PNG: Pony Not Genuine

For just 0.99 you bought a picture of a wooden horse. Then you opened it, and there was a virus inside.

A 2D pixel art game made with Unity, where every world plays like a different arcade classic and the virus keeps breaking the rules.

<p align="center">
  <img src="docs/images/gameplay.gif" alt="Gameplay of five minigames: Ovni, Waka, Jumper, Quest and Bubbles" width="800">
</p>

## Features

- **Story mode:** six worlds, each with its own rules, and a final boss.
- **Four difficulty levels,** from five lives to "one mistake and you're out".
- **Eight endless minigames,** unlocked as you progress through the story, with high scores.
- **Coloured enemies:** the rarer the colour, the tougher they are and the more points they give.
- **Shop and wardrobe:** skins bought with the gold you earn by playing. There are no real-money purchases.
- **Four languages:** Spanish, Catalan, English and Swedish.
- **Keyboard, mouse and touch controls.**

<p align="center"><img src="docs/images/minigames.png" alt="Ping Pong, Brickbreak, Ovni, Waka, Jumper, Quest, Fisher and Bubbles" width="600"></p>

| | |
|:---:|:---:|
| ![Main menu](docs/images/menu.png) | ![Shop](docs/images/shop.png) |
| Main menu | Shop |
| ![Brickbreak](docs/images/brickbreak.png) | ![Quest](docs/images/quest.png) |
| Brickbreak | Quest |

## Controls

| | Keyboard and mouse | Touch |
|---|---|---|
| **Ping Pong** | Mouse or arrow keys | Up and down buttons, or drag |
| **Brickbreak, Ovni** | Mouse or arrow keys | Left and right buttons, or drag |
| **Waka** | Arrow keys or WASD | D-pad, or swipe |
| **Jumper** | Arrow keys or A/D to move, Space or W to jump | Left and right buttons, and jump |
| **Quest** | Arrow keys or WASD to move, Space or E to attack, Shift to dodge (endless mode) | Joystick and button |
| **Fisher** | Arrow keys or WASD to move, Space or click to fish | Joystick and tap |
| **Bubbles** | Arrow keys or A/D to move, Space to shoot | Left and right buttons, and shoot |
| **Final boss** | A/D to move, Up or W to jump, Space for the sword | Left and right buttons, jump and sword |

## How it works

Some parts of the code that may be worth a look:

- **No physics engine.** Balls, jumps and collisions are calculated by hand, so each world behaves exactly as designed. See [`PelotaMuro.cs`](Assets/Scripts/Muro/PelotaMuro.cs) and [`NivelSalto.cs`](Assets/Scripts/Salto/NivelSalto.cs).
- **Pixel-perfect scaling.** Everything is drawn at 480 × 270 and, on desktop, enlarged only by whole numbers. See [`Escala.cs`](Assets/Scripts/Comun/Escala.cs).
- **Layered music.** In the first four worlds, bass, drums, arpeggio and melody join in as you play. See [`Sonido.cs`](Assets/Scripts/Comun/Sonido.cs).
- **Seamless scene changes.** The maze is always generated from the same seed, so the wreckage of one world can build the walls of the next. See [`Mapa.cs`](Assets/Scripts/Laberinto/Mapa.cs).
- **Translations in one table.** Adding a language means adding a column to [`Idiomas.csv`](Assets/Resources/Idiomas.csv) and its code to [`Idioma.cs`](Assets/Scripts/Comun/Idioma.cs).

The code comments are in Spanish and deliberately detailed, because the project is also a way of learning.

## Run it in Unity

1. Install **Unity 6000.6.11f1** with the **Web Build Support** module.
2. Clone the repository and open the folder from Unity Hub:

   ```
   git clone https://github.com/josep-wanseth/PNG-Pony-Not-Genuine-My-First-AI-Game.git
   ```

3. Open `Assets/Scenes/Menu/00_Menu.unity` and press **Play**.

To build the web version, use **PNG > Exportar para la web** in the top menu. The result is saved in `Builds/Web`.

In the editor, the number keys jump straight to each world. The full list of shortcuts is in [`AtajosPrueba.cs`](Assets/Scripts/Comun/AtajosPrueba.cs); they are not included in the published game.

## Project structure

```
Assets/
  Scenes/            Menu, intro, one scene per world, boss and ending
  Scripts/
    Comun/           Shared systems: audio, languages, saves, lives, skins, touch controls
    Rebote/          Ping Pong
    Muro/            Brickbreak
    Enjambre/        Ovni
    Laberinto/       Waka
    Salto/           Jumper
    Reino/           Quest, Fisher and Bubbles
    Jefe/            Final boss
  Arte/              Pixel art
  Resources/         Audio, skins, translations and art loaded at runtime
  Editor/            Web export tool
```

## About this project

This is a test project to learn how to use [Claude](https://claude.com/claude-code) to make a game. The code, pixel art, music and texts were created with its help, from scratch and without third-party assets.

© Jose Wänseth. The source is public so you can read it; please ask before reusing it.
