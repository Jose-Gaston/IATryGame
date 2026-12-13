using UnityEngine;                     // Lo básico de Unity
using UnityEngine.UI;                  // Canvas, Image, CanvasScaler
using UnityEngine.SceneManagement;     // Para saber qué escena se carga

// Los controles en pantalla para el móvil (idea 1 elegida por el usuario):
//   - Un joystick semitransparente abajo a la izquierda: un aro y una bola
//     que sigue a tu dedo.
//   - Botones redondos abajo a la derecha: saltar (flecha) y espada. Solo
//     salen cuando se pueden usar (en Salto no hay espada; en Reino no se
//     salta). En Reino, el de la espada es una mano mientras no la tienes:
//     sirve para cogerla, y también para pescar el pez.
//
// El botón principal va siempre en la esquina y el segundo, a su lado. El
// dedo no tiene que acertar justo en el dibujo: vale tocar cerca, y si hay
// dos botones gana el que esté más cerca del dedo.
//
// Solo aparece en móviles. Se crea solo, no hay que ponerlo en ninguna
// escena. Cada mundo dice cada fotograma qué botones quiere con Mostrar(),
// y lee los dedos con Eje, SaltoPulsado, SaltoSostenido y AtaquePulsado.
//
// F10 (AtajosPrueba) lo enciende en el ordenador para probarlo con el ratón.

public class ControlesMovil : MonoBehaviour
{
    public enum Boton { Salto, Ataque }

    // ---- Lo que leen los mundos ------------------------------------------

    // ¿Se usan los controles de pantalla en este dispositivo?
    public static bool Activo => (Application.isMobilePlatform || Forzar) && instancia != null;

    // Hacia dónde empuja el joystick: cada eje entre -1 y 1.
    public static Vector2 Eje { get; private set; }

    // El dedo acaba de tocar el botón (solo este fotograma) / lo mantiene.
    public static bool SaltoPulsado { get; private set; }
    public static bool SaltoSostenido { get; private set; }
    public static bool AtaquePulsado { get; private set; }
    public static bool AtaqueSostenido { get; private set; }   // Para mantener (la barra de Pesca).
    public static bool VolteretaPulsado { get; private set; }  // El botón azul (voltereta de las oleadas).

    // Para probar en el ordenador (el ratón hace de dedo).
    public static bool Forzar;

    // ---- Medidas, en píxeles del juego (480 x 270) -----------------------
    private const float RadioAro = 30f;     // El aro del joystick.
    private const float RadioBola = 12f;    // La bola que mueves.
    private const float RadioBoton = 26f;   // Los botones redondos.
    private const float Margen = 22f;       // Cuánto te puedes salir del botón y que cuente igual.
    private static readonly Vector2 CentroStick = new Vector2(58f, 58f);        // Desde abajo a la izquierda.
    private static readonly Vector2 Esquina = new Vector2(-40f, 62f);           // Desde abajo a la derecha: el botón principal.
    private static readonly Vector2 AlLado = new Vector2(-101f, 38f);           // El segundo botón, si hay dos.

    private static ControlesMovil instancia;

    private Canvas canvas;
    private RectTransform bola, salto, ataque, voltereta, brillo;
    private bool quiereSalto, quiereAtaque, quiereVoltereta;   // Lo que ha pedido el mundo este fotograma.
    private bool quiereMano, manoBrilla;       // La mano en vez de la espada / hay algo que coger cerca.
    private Image dibujoAtaque;                // La imagen del botón de la espada (para cambiarla por la mano).
    private Sprite botonEspada, botonMano;

    // Dónde va cada botón. Saltar manda: si está, la espada se va al lado.
    // La voltereta solo sale en Reino, donde no se salta: siempre al lado.
    private static Vector2 CentroSalto => Esquina;
    private Vector2 CentroAtaque => quiereSalto ? AlLado : Esquina;
    private static Vector2 CentroVoltereta => AlLado;
    private int dedoStick = -1;               // El dedo que mueve el joystick (-1: ninguno).
    private float resaltado;                  // Segundos que le quedan al brillo.
    private Boton cualResaltado;

    // ----------------------------------------------------------------------

    // Unity llama a esto al arrancar el juego: se crea una sola vez y vive
    // en todas las escenas.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Crear()
    {
        GameObject o = new GameObject("ControlesMovil");
        DontDestroyOnLoad(o);   // No se borra al cambiar de escena.
        instancia = o.AddComponent<ControlesMovil>();
        instancia.Montar();
        SceneManager.sceneLoaded += (e, m) => instancia.Esconder();
    }

    // El mundo pide qué botones quiere ver. Hay que llamarlo cada fotograma:
    // si nadie lo llama (menú, Rebote...), no sale nada.
    // conMano: el botón de atacar enseña una mano (para coger cosas) en vez de
    // la espada. Se lee igual, con AtaquePulsado. brilla: parpadea, porque
    // tienes algo que coger justo al lado.
    public static void Mostrar(bool conSalto, bool conAtaque, bool conVoltereta = false, bool conMano = false, bool brilla = false)
    {
        if (instancia == null) return;
        instancia.quiereSalto = conSalto;
        instancia.quiereAtaque = conAtaque || conMano;   // La mano ocupa el sitio de la espada.
        instancia.quiereMano = conMano;
        instancia.manoBrilla = conMano && brilla;
        instancia.quiereVoltereta = conVoltereta;
        instancia.pedido = Time.frameCount;
    }

    // Hace brillar un botón unos segundos (por ejemplo, al coger la espada).
    public static void Resaltar(Boton b, float segundos)
    {
        if (instancia == null) return;
        instancia.cualResaltado = b;
        instancia.resaltado = segundos;
    }

    private int pedido = -10;   // El último fotograma en el que un mundo llamó a Mostrar.

    private void Esconder()
    {
        pedido = -10;
        dedoStick = -1;
    }

    // ---- Montaje ---------------------------------------------------------

    private void Montar()
    {
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;   // Por encima del juego, debajo de la pausa.
        CanvasScaler escala = gameObject.AddComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(480f, 270f);
        escala.matchWidthOrHeight = 1f;   // Manda el alto: en móviles anchos, los lados se separan.

        // El aro: borde más fuerte y un relleno muy suave.
        Pieza("Aro", Circulo(RadioAro, 3f, 0.45f, 0.12f, Color.white), Vector2.zero, CentroStick);
        bola = Pieza("Bola", Circulo(RadioBola, 0f, 0.55f, 0.55f, Color.white), Vector2.zero, CentroStick);
        salto = Pieza("Saltar", Boton_(new Color32(159, 232, 184, 255), DibujoFlecha), Vector2.right, CentroSalto);
        botonEspada = Boton_(new Color32(255, 179, 107, 255), DibujoEspada);
        botonMano = Boton_(new Color32(255, 226, 122, 255), DibujoMano);
        ataque = Pieza("Espada", botonEspada, Vector2.right, CentroAtaque);
        dibujoAtaque = ataque.GetComponent<Image>();
        voltereta = Pieza("Voltereta", Boton_(new Color32(122, 170, 255, 255), DibujoVoltereta), Vector2.right, CentroVoltereta);
        brillo = Pieza("Brillo", Circulo(RadioBoton + 5f, 3f, 0.9f, 0f, new Color32(255, 226, 122, 255)), Vector2.right, CentroAtaque);
        Esconder();
    }

    // Crea un dibujo pegado a una esquina de abajo (izquierda o derecha).
    private RectTransform Pieza(string nombre, Sprite s, Vector2 esquina, Vector2 sitio)
    {
        GameObject o = new GameObject(nombre);
        o.transform.SetParent(transform, false);
        Image img = o.AddComponent<Image>();
        img.sprite = s;
        img.raycastTarget = false;
        RectTransform rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = esquina;   // (0,0) abajo izquierda; (1,0) abajo derecha.
        rt.sizeDelta = s.rect.size;
        rt.anchoredPosition = sitio;
        return rt;
    }

    // ---- Cada fotograma ----------------------------------------------------

    private void Update()
    {
        bool ver = Activo && pedido >= Time.frameCount - 1 && !Pausa.Bloquea;
        canvas.enabled = ver;
        Eje = Vector2.zero;
        SaltoPulsado = SaltoSostenido = AtaquePulsado = AtaqueSostenido = VolteretaPulsado = false;
        if (!ver)
        {
            dedoStick = -1;
            return;
        }

        salto.gameObject.SetActive(quiereSalto);
        voltereta.gameObject.SetActive(quiereVoltereta);
        ataque.gameObject.SetActive(quiereAtaque);
        ataque.anchoredPosition = CentroAtaque;
        dibujoAtaque.sprite = quiereMano ? botonMano : botonEspada;
        if (resaltado > 0f) resaltado -= Time.deltaTime;
        Boton b = cualResaltado;
        bool brilla = resaltado > 0f && (b == Boton.Ataque ? quiereAtaque : quiereSalto) && (int)(resaltado * 4f) % 2 == 0;
        if (manoBrilla)
        {
            // Hay algo que coger: la mano parpadea mientras estés cerca.
            b = Boton.Ataque;
            brilla = (int)(Time.time * 4f) % 2 == 0;
        }
        brillo.gameObject.SetActive(brilla);
        brillo.anchoredPosition = b == Boton.Ataque ? CentroAtaque : CentroSalto;

        // Los dedos (o el ratón si estamos probando en el ordenador).
        if (Input.touchCount > 0)
        {
            bool sigue = false;
            foreach (Touch t in Input.touches)
            {
                bool acaba = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                if (Dedo(t.fingerId, t.position, t.phase == TouchPhase.Began, acaba)) sigue = true;
            }
            if (!sigue) dedoStick = -1;
        }
        else if (Forzar && (Input.GetMouseButton(0) || Input.GetMouseButtonUp(0)))
        {
            if (!Dedo(0, Input.mousePosition, Input.GetMouseButtonDown(0), Input.GetMouseButtonUp(0))) dedoStick = -1;
        }
        else
        {
            dedoStick = -1;
        }

        // La bola sigue al joystick.
        bola.anchoredPosition = CentroStick + Eje * (RadioAro - RadioBola);
    }

    // Mira un dedo. Devuelve true si es el que mueve el joystick y sigue apoyado.
    private bool Dedo(int id, Vector2 pantalla, bool empieza, bool acaba)
    {
        // De píxeles de la pantalla a píxeles del juego.
        float k = canvas.scaleFactor;
        Vector2 p = pantalla / k;
        float ancho = Screen.width / k;

        // Botones: se miden desde la esquina de abajo a la derecha.
        Vector2 desdeDerecha = new Vector2(p.x - ancho, p.y);
        // A cada uno le toca una zona más grande que su dibujo. Como las zonas
        // se pisan un poco, nos quedamos con el botón más cercano al dedo.
        float aSalto = quiereSalto ? Vector2.Distance(desdeDerecha, CentroSalto) : float.MaxValue;
        float aVoltereta = quiereVoltereta ? Vector2.Distance(desdeDerecha, CentroVoltereta) : float.MaxValue;
        float aAtaque = quiereAtaque ? Vector2.Distance(desdeDerecha, CentroAtaque) : float.MaxValue;
        float cerca = Mathf.Min(aSalto, Mathf.Min(aVoltereta, aAtaque));
        bool toca = cerca < RadioBoton + Margen;
        bool enSalto = toca && aSalto == cerca;
        bool enVoltereta = toca && aVoltereta == cerca;
        bool enAtaque = toca && aAtaque == cerca;
        if (id != dedoStick)
        {
            if (enVoltereta)
            {
                VolteretaPulsado |= empieza;
                return false;
            }
            if (enSalto)
            {
                SaltoSostenido = !acaba;
                SaltoPulsado |= empieza;
                return false;
            }
            if (enAtaque)
            {
                AtaquePulsado |= empieza;
                AtaqueSostenido |= !acaba;
                return false;
            }
        }

        // El joystick: cualquier dedo que empiece en la mitad izquierda.
        if (empieza && dedoStick < 0 && p.x < ancho * 0.5f)
        {
            dedoStick = id;
        }
        if (id != dedoStick || acaba)
        {
            return false;
        }
        Vector2 d = (p - CentroStick) / (RadioAro - RadioBola);
        Eje = Vector2.ClampMagnitude(d, 1f);   // Como mucho, 1 de largo.
        return true;
    }

    // ---- Dibujos hechos con código (pixel art) ---------------------------

    // Un círculo: "borde" píxeles de aro con fuerza "aBorde" y el resto
    // relleno con fuerza "aRelleno" (0 = transparente).
    private static Sprite Circulo(float r, float borde, float aBorde, float aRelleno, Color col)
    {
        int n = Mathf.CeilToInt(r * 2f);
        Texture2D tex = Textura(n);
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                float a = d > r ? 0f : (d > r - borde || borde <= 0f && aRelleno == aBorde ? aBorde : aRelleno);
                tex.SetPixel(x, y, new Color(col.r, col.g, col.b, a));
            }
        }
        return Hecho(tex);
    }

    // Los dibujos que van dentro de los botones (21 x 21; "#" = blanco). Se
    // leen como se ven: la primera fila es la de arriba.
    // Saltar: una flecha hacia arriba.
    private static readonly string[] DibujoFlecha =
    {
        ".....................",
        ".....................",
        "..........#..........",
        ".........###.........",
        "........#####........",
        ".......#######.......",
        "......#########......",
        ".....###########.....",
        "....#############....",
        "...###############...",
        "..#################..",
        "........#####........",
        "........#####........",
        "........#####........",
        "........#####........",
        "........#####........",
        "........#####........",
        "........#####........",
        "........#####........",
        ".....................",
        ".....................",
    };

    // Atacar: la espada en diagonal.
    private static readonly string[] DibujoEspada =
    {
        "..................###",
        ".................####",
        "................#####",
        "...............#####.",
        "..............#####..",
        ".............#####...",
        "............#####....",
        "...........#####.....",
        "..........#####......",
        ".........#####.......",
        "........#####........",
        ".##....#####.........",
        ".###..#####..........",
        "..###.####...........",
        "...###.##............",
        "....###..............",
        "...#.###.............",
        "..###.###............",
        ".###...##............",
        "###..................",
        "##...................",
    };

    // Coger: una mano abierta.
    private static readonly string[] DibujoMano =
    {
        "........###..........",
        "....###.###.###......",
        "....###.###.###......",
        "....###.###.###.###..",
        "....###.###.###.###..",
        "....###.###.###.###..",
        "....###.###.###.###..",
        "....###.###.###.###..",
        "....###############..",
        "##..###############..",
        "###.###############..",
        "###.###############..",
        ".##################..",
        ".##################..",
        "..#################..",
        "...################..",
        "....##############...",
        "....##############...",
        ".....############....",
        "......##########.....",
        ".....................",
    };

    // Voltereta: una flecha que da la vuelta.
    private static readonly string[] DibujoVoltereta =
    {
        "..........##.........",
        "..........###........",
        "..........####.......",
        ".......########......",
        ".....###########.....",
        "....###########......",
        "...####...####.......",
        "...###....###........",
        "..###.....##.........",
        "..###.....#..........",
        "..###................",
        "..###...........###..",
        "..###...........###..",
        "..###...........###..",
        "..###...........###..",
        "...###.........###...",
        "...####.......####...",
        "....#############....",
        ".....###########.....",
        ".......#######.......",
        ".....................",
    };

    // Un botón redondo de color, con aro blanco y un dibujo en el centro.
    private static Sprite Boton_(Color col, string[] dibujo)
    {
        float r = RadioBoton;
        int n = Mathf.CeilToInt(r * 2f);
        Texture2D tex = Textura(n);
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                Color c = d > r ? Color.clear : (d > r - 2f ? new Color(1f, 1f, 1f, 0.55f) : new Color(col.r, col.g, col.b, 0.42f));
                tex.SetPixel(x, y, c);
            }
        }

        // El dibujo, centrado. En la textura la "y" crece hacia arriba, así
        // que la fila 0 del dibujo va en la parte de arriba.
        Color blanco = new Color(1f, 1f, 1f, 0.92f);
        int medio = dibujo.Length / 2;
        for (int fila = 0; fila < dibujo.Length; fila++)
        {
            for (int c = 0; c < dibujo[fila].Length; c++)
            {
                if (dibujo[fila][c] == '#') tex.SetPixel(n / 2 - medio + c, n / 2 + medio - fila, blanco);
            }
        }
        return Hecho(tex);
    }

    private static Texture2D Textura(int n)
    {
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;   // Píxeles nítidos, sin difuminar.
        return tex;
    }

    private static Sprite Hecho(Texture2D tex)
    {
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 1f);
    }
}
