<p align="center">
  <img src="docs/images/banner.gif" alt="PNG: Pony Not Genuine. Un caballo de madera con ruedas y los personajes del juego en una balda" width="960">
</p>

<p align="center">
  <a href="https://truesoul.itch.io/png-pony-not-genuine"><b>▶ Juega en el navegador</b></a>
  &nbsp;·&nbsp; <a href="README.md">English</a> &nbsp;·&nbsp; Español
</p>

# PNG: Pony Not Genuine

Por solo 0,99 te has comprado la imagen de un caballo de madera. Al abrirla, resulta que dentro venía un virus.

Un juego 2D en pixel art hecho con Unity, donde cada mundo se juega como un clásico de recreativa distinto y el virus no para de romper las reglas.

<p align="center">
  <img src="docs/images/gameplay.gif" alt="Partidas de cinco minijuegos: Ovni, Waka, Jumper, Quest y Bubbles" width="800">
</p>

## Qué tiene

- **Modo historia:** seis mundos, cada uno con sus propias reglas, y un jefe final.
- **Cuatro dificultades,** desde cinco vidas hasta «un fallo y fuera».
- **Ocho minijuegos sin fin,** que se desbloquean al avanzar en la historia, con récords.
- **Enemigos de colores:** cuanto más raro el color, más guerra dan y más puntos valen.
- **Tienda y armario:** aspectos que se pagan con el oro que ganas jugando. No hay compras con dinero real.
- **Cuatro idiomas:** español, catalán, inglés y sueco.
- **Se juega con teclado, ratón o pantalla táctil.**

<p align="center"><img src="docs/images/minigames.png" alt="Ping Pong, Brickbreak, Ovni, Waka, Jumper, Quest, Fisher y Bubbles" width="600"></p>

| | |
|:---:|:---:|
| ![Menú](docs/images/menu.png) | ![Tienda](docs/images/shop.png) |
| Menú | Tienda |
| ![Brickbreak](docs/images/brickbreak.png) | ![Quest](docs/images/quest.png) |
| Brickbreak | Quest |

## Controles

| | Teclado y ratón | Táctil |
|---|---|---|
| **Ping Pong** | Ratón o flechas | Botones de subir y bajar, o arrastra |
| **Brickbreak, Ovni** | Ratón o flechas | Botones de izquierda y derecha, o arrastra |
| **Waka** | Flechas o WASD | Cruceta, o desliza el dedo |
| **Jumper** | Flechas o A/D para moverte, Espacio o W para saltar | Botones de izquierda y derecha, y saltar |
| **Quest** | Flechas o WASD para moverte, Espacio o E para atacar, Mayúsculas para esquivar (modo sin fin) | Joystick y botón |
| **Fisher** | Flechas o WASD para moverte, Espacio o clic para pescar | Joystick y toques |
| **Bubbles** | Flechas o A/D para moverte, Espacio para disparar | Botones de izquierda y derecha, y disparar |
| **Jefe final** | A/D para moverte, Arriba o W para saltar, Espacio para la espada | Botones de izquierda y derecha, saltar y espada |

## Cómo está hecho

Algunas partes del código que pueden interesarte:

- **Sin motor de física.** Las pelotas, los saltos y los choques se calculan a mano, así que cada mundo se comporta justo como está pensado. Mira [`PelotaMuro.cs`](Assets/Scripts/Muro/PelotaMuro.cs) y [`NivelSalto.cs`](Assets/Scripts/Salto/NivelSalto.cs).
- **Píxeles siempre cuadrados.** Todo se dibuja a 480 × 270 y, en ordenador, se amplía solo por números enteros. Mira [`Escala.cs`](Assets/Scripts/Comun/Escala.cs).
- **Música por capas.** En los cuatro primeros mundos, el bajo, la batería, el arpegio y la melodía van entrando mientras juegas. Mira [`Sonido.cs`](Assets/Scripts/Comun/Sonido.cs).
- **Cambios de escena que no se notan.** El laberinto se genera siempre con la misma semilla, y así los restos de un mundo pueden formar las paredes del siguiente. Mira [`Mapa.cs`](Assets/Scripts/Laberinto/Mapa.cs).
- **Traducciones en una sola tabla.** Para añadir un idioma basta con una columna más en [`Idiomas.csv`](Assets/Resources/Idiomas.csv) y su código en [`Idioma.cs`](Assets/Scripts/Comun/Idioma.cs).

El código está comentado en español y con mucho detalle a propósito, porque el proyecto también sirve para aprender.

## Abrirlo en Unity

1. Instala **Unity 6000.6.11f1** con el módulo **Web Build Support**.
2. Clona el repositorio y abre la carpeta desde Unity Hub:

   ```
   git clone https://github.com/josep-wanseth/PNG-Pony-Not-Genuine-My-First-AI-Game.git
   ```

3. Abre `Assets/Scenes/Menu/00_Menu.unity` y pulsa **Play**.

Para exportar la versión web, usa **PNG > Exportar para la web** en el menú de arriba. El resultado se guarda en `Builds/Web`.

En el editor, las teclas de números llevan directamente a cada mundo. La lista completa de atajos está en [`AtajosPrueba.cs`](Assets/Scripts/Comun/AtajosPrueba.cs); no van incluidos en el juego publicado.

## Carpetas

```
Assets/
  Scenes/            Menú, intro, una escena por mundo, jefe y final
  Scripts/
    Comun/           Lo que comparten todos: sonido, idiomas, guardado, vidas, aspectos, controles táctiles
    Rebote/          Ping Pong
    Muro/            Brickbreak
    Enjambre/        Ovni
    Laberinto/       Waka
    Salto/           Jumper
    Reino/           Quest, Fisher y Bubbles
    Jefe/            Jefe final
  Arte/              Pixel art
  Resources/         Sonido, aspectos, traducciones y dibujos que se cargan al jugar
  Editor/            Herramienta para exportar a web
```

## Sobre el proyecto

Es un proyecto de prueba para aprender a usar [Claude](https://claude.com/claude-code) haciendo un juego. El código, el pixel art, la música y los textos se han creado con su ayuda, desde cero y sin recursos de terceros.

© Jose Wänseth. El código es público para que puedas leerlo; pregunta antes de reutilizarlo.
