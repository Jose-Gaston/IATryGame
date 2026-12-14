using System.Collections.Generic;      // List y HashSet
using UnityEngine;                     // Lo básico de Unity
using UnityEngine.UI;                  // Canvas, Image, CanvasScaler
using UnityEngine.SceneManagement;     // Para saber qué escena se carga

// Los controles en pantalla para el móvil:
//   - Para moverte, lo que mejor le va a cada juego:
//       · Reino y Pesca: un joystick semitransparente abajo a la izquierda
//         (un aro y una bola que sigue a tu dedo), porque vas a todos lados.
//       · Salto, Burbujas y el jefe: dos flechas juntas, izquierda y derecha.
//       · Muro y Enjambre: las dos flechas juntas, pero a la derecha, para
//         jugar solo con el pulgar derecho.
//       · Rebote: subir y bajar, a la derecha (tu pala está a la izquierda).
//       · Laberinto: una cruceta de cuatro flechas.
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
// escena. Cada mundo dice cada fotograma qué botones quiere con Mostrar()
// (joystick) o MostrarFlechas(), y lee los dedos con Eje, SaltoPulsado,
// SaltoSostenido y AtaquePulsado. Los que además dejan arrastrar el dedo por
// la pantalla (las palas, la nave y el laberinto) usan DedoLibre().
//
// El botón que estás tocando se ilumina.
//
// F10 (AtajosPrueba) lo enciende en el ordenador para probarlo con el ratón.

public class ControlesMovil : MonoBehaviour
{
    public enum Boton { Salto, Ataque }

    // Las maneras de colocar las flechas (Ninguna = joystick).
    public enum Flechas { Ninguna, Juntas, JuntasDerecha, SubirBajar, Cruceta }

    // ---- Lo que leen los mundos ------------------------------------------

    // ¿Se usan los controles de pantalla en este dispositivo?
    public static bool Activo => (Application.isMobilePlatform || Forzar) && instancia != null;

    // Hacia dónde empuja el joystick: cada eje entre -1 y 1. Con flechas es
    // siempre una de las cuatro direcciones enteras, o cero.
    public static Vector2 Eje { get; private set; }

    // El dedo acaba de tocar el botón (solo este fotograma) / lo mantiene.
    public static bool SaltoPulsado { get; private set; }
    public static bool SaltoSostenido { get; private set; }
    public static bool AtaquePulsado { get; private set; }
    public static bool AtaqueSostenido { get; private set; }   // Para mantener (la barra de Pesca).
    public static bool VolteretaPulsado { get; private set; }  // El botón azul (voltereta de las oleadas).

    // Para probar en el ordenador (el ratón hace de dedo).
    public static bool Forzar;

    // ¿Hay un dedo (o el ratón) arrastrándose por el juego, sin estar en un
    // botón? Da su sitio en la pantalla. Así, en Rebote, pulsar una flecha
    // no hace que la pala salga corriendo hacia el botón.
    public static bool DedoLibre(out Vector2 pantalla)
    {
        if (Activo)
        {
            pantalla = instancia.sitioLibre;
            return instancia.dedoLibre >= 0;
        }
        // En el ordenador, el ratón de siempre.
        pantalla = Input.mousePosition;
        return Input.GetMouseButton(0);
    }

    // ---- Medidas, en píxeles del juego (480 x 270) -----------------------
    private const float RadioAro = 30f;     // El aro del joystick.
    private const float RadioBola = 12f;    // La bola que mueves.
    private const float RadioBoton = 26f;   // Los botones redondos.
    private const float Margen = 22f;       // Cuánto te puedes salir del botón y que cuente igual.
    private static readonly Vector2 CentroStick = new Vector2(58f, 58f);        // Desde abajo a la izquierda.
    private static readonly Vector2 Esquina = new Vector2(-40f, 62f);           // Desde abajo a la derecha: el botón principal.
    private static readonly Vector2 AlLado = new Vector2(-101f, 38f);           // El segundo botón, si hay dos.
    private const float RadioCruceta = 19f;                                     // Los cuatro botones de la cruceta.
    private static readonly Vector2 CentroCruceta = new Vector2(54f, 62f);      // Desde abajo a la izquierda.
    private const float PasoCruceta = 31f;                                      // Del centro de la cruceta a cada botón.
    private const float AlcanceCruceta = 76f;                                   // Hasta dónde puedes salirte de la cruceta.

    private static ControlesMovil instancia;

    private Canvas canvas;
    private RectTransform aro, bola, salto, ataque, voltereta, brillo;

    // Una flecha de las de moverse. Hay varias colocaciones (ver Flechas) y
    // cada una tiene las suyas, ya puestas en su sitio: solo se encienden.
    private class Flecha
    {
        public Flechas grupo;       // A qué colocación pertenece.
        public Vector2 hacia;       // Hacia dónde te mueve.
        public bool derecha;        // ¿Pegada al borde derecho? (Si no, al izquierdo.)
        public Vector2 centro;      // Su sitio, desde esa esquina.
        public float radio;
        public Image dibujo;
        public Sprite normal, pulsada;
    }
    private readonly List<Flecha> flechas = new List<Flecha>();
    private Flechas quiereFlechas;                                  // Las que ha pedido el mundo.
    private readonly HashSet<int> dedosFlecha = new HashSet<int>(); // Los dedos que han empezado en una flecha.
    private int dedoLibre = -1;                                     // El dedo que arrastra por el juego (-1: ninguno).
    private Vector2 sitioLibre;                                     // Dónde está, en píxeles de la pantalla.
    private bool quiereSalto, quiereAtaque, quiereVoltereta;   // Lo que ha pedido el mundo este fotograma.
    private bool quiereMano, manoBrilla;       // La mano en vez de la espada / hay algo que coger cerca.
    private Image dibujoSalto, dibujoAtaque, dibujoVoltereta;   // Para iluminarlos al pulsar (y cambiar espada por mano).
    private Sprite botonSalto, botonEspada, botonMano, botonVoltereta;
    private Sprite saltoLuz, espadaLuz, manoLuz, volteretaLuz;  // Los mismos, iluminados.
    private bool tocaVoltereta;                                 // Para iluminar el de la voltereta.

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
        instancia.quiereFlechas = Flechas.Ninguna;   // Con joystick.
        instancia.pedido = Time.frameCount;
    }

    // Lo mismo, pero con flechas en vez de joystick. Se leen igual, con Eje.
    public static void MostrarFlechas(Flechas cuales, bool conSalto = false, bool conAtaque = false)
    {
        Mostrar(conSalto, conAtaque);
        if (instancia != null) instancia.quiereFlechas = cuales;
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
        Soltar();
    }

    // Olvida todos los dedos.
    private void Soltar()
    {
        dedoStick = -1;
        dedoLibre = -1;
        dedosFlecha.Clear();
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
        aro = Pieza("Aro", Circulo(RadioAro, 3f, 0.45f, 0.12f, Color.white), Vector2.zero, CentroStick);
        bola = Pieza("Bola", Circulo(RadioBola, 0f, 0.55f, 0.55f, Color.white), Vector2.zero, CentroStick);
        Color verde = new Color32(159, 232, 184, 255), naranja = new Color32(255, 179, 107, 255);
        Color amarillo = new Color32(255, 226, 122, 255), azul = new Color32(122, 170, 255, 255);
        botonSalto = Boton_(verde, DibujoFlecha);
        saltoLuz = Boton_(verde, DibujoFlecha, RadioBoton, true);
        botonEspada = Boton_(naranja, DibujoEspada);
        espadaLuz = Boton_(naranja, DibujoEspada, RadioBoton, true);
        botonMano = Boton_(amarillo, DibujoMano);
        manoLuz = Boton_(amarillo, DibujoMano, RadioBoton, true);
        botonVoltereta = Boton_(azul, DibujoVoltereta);
        volteretaLuz = Boton_(azul, DibujoVoltereta, RadioBoton, true);
        salto = Pieza("Saltar", botonSalto, Vector2.right, CentroSalto);
        dibujoSalto = salto.GetComponent<Image>();
        ataque = Pieza("Espada", botonEspada, Vector2.right, CentroAtaque);
        dibujoAtaque = ataque.GetComponent<Image>();
        voltereta = Pieza("Voltereta", botonVoltereta, Vector2.right, CentroVoltereta);
        dibujoVoltereta = voltereta.GetComponent<Image>();
        MontarFlechas();
        brillo = Pieza("Brillo", Circulo(RadioBoton + 5f, 3f, 0.9f, 0f, new Color32(255, 226, 122, 255)), Vector2.right, CentroAtaque);
        Esconder();
    }

    // Todas las flechas de moverse. Los números son su centro, desde la
    // esquina de abajo a la izquierda (o a la derecha, si la x es negativa).
    private void MontarFlechas()
    {
        NuevaFlecha(Flechas.Juntas, Vector2.left, new Vector2(32f, 62f), RadioBoton);
        NuevaFlecha(Flechas.Juntas, Vector2.right, new Vector2(92f, 62f), RadioBoton);

        NuevaFlecha(Flechas.JuntasDerecha, Vector2.left, new Vector2(-92f, 62f), RadioBoton);
        NuevaFlecha(Flechas.JuntasDerecha, Vector2.right, new Vector2(-32f, 62f), RadioBoton);

        NuevaFlecha(Flechas.SubirBajar, Vector2.up, new Vector2(-32f, 122f), RadioBoton);
        NuevaFlecha(Flechas.SubirBajar, Vector2.down, new Vector2(-32f, 62f), RadioBoton);

        foreach (Vector2 d in new[] { Vector2.up, Vector2.right, Vector2.down, Vector2.left })
        {
            NuevaFlecha(Flechas.Cruceta, d, CentroCruceta + d * PasoCruceta, RadioCruceta);
        }
    }

    private void NuevaFlecha(Flechas grupo, Vector2 hacia, Vector2 centro, float radio)
    {
        // El dibujo es siempre la misma flecha, girada cuartos de vuelta.
        int giros = hacia == Vector2.up ? 0 : hacia == Vector2.right ? 1 : hacia == Vector2.down ? 2 : 3;
        string[] dibujo = DibujoFlecha;
        for (int i = 0; i < giros; i++) dibujo = GirarDibujo(dibujo);

        Color blanco = new Color32(226, 232, 255, 255);
        Flecha f = new Flecha { grupo = grupo, hacia = hacia, centro = centro, radio = radio, derecha = centro.x < 0f };
        f.normal = Boton_(blanco, dibujo, radio);
        f.pulsada = Boton_(blanco, dibujo, radio, true);
        f.dibujo = Pieza("Flecha" + grupo + giros, f.normal, f.derecha ? Vector2.right : Vector2.zero, centro).GetComponent<Image>();
        f.dibujo.gameObject.SetActive(false);
        flechas.Add(f);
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
        SaltoPulsado = SaltoSostenido = AtaquePulsado = AtaqueSostenido = VolteretaPulsado = tocaVoltereta = false;
        if (!ver)
        {
            Soltar();
            return;
        }

        bool conStick = quiereFlechas == Flechas.Ninguna;
        aro.gameObject.SetActive(conStick);
        bola.gameObject.SetActive(conStick);
        foreach (Flecha f in flechas)
        {
            f.dibujo.gameObject.SetActive(f.grupo == quiereFlechas);
        }

        salto.gameObject.SetActive(quiereSalto);
        voltereta.gameObject.SetActive(quiereVoltereta);
        ataque.gameObject.SetActive(quiereAtaque);
        ataque.anchoredPosition = CentroAtaque;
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
            OlvidarLevantados();
        }
        else if (Forzar && (Input.GetMouseButton(0) || Input.GetMouseButtonUp(0)))
        {
            if (!Dedo(0, Input.mousePosition, Input.GetMouseButtonDown(0), Input.GetMouseButtonUp(0))) dedoStick = -1;
        }
        else
        {
            Soltar();
        }

        // Se ilumina lo que estás tocando.
        dibujoSalto.sprite = SaltoSostenido ? saltoLuz : botonSalto;
        dibujoAtaque.sprite = quiereMano ? (AtaqueSostenido ? manoLuz : botonMano) : (AtaqueSostenido ? espadaLuz : botonEspada);
        dibujoVoltereta.sprite = tocaVoltereta ? volteretaLuz : botonVoltereta;
        foreach (Flecha f in flechas)
        {
            f.dibujo.sprite = Eje == f.hacia ? f.pulsada : f.normal;
        }

        // La bola sigue al joystick.
        bola.anchoredPosition = CentroStick + Eje * (RadioAro - RadioBola);
    }

    // Por si algún dedo se ha ido sin avisar: solo nos quedamos con los que
    // siguen en la pantalla.
    private void OlvidarLevantados()
    {
        dedosFlecha.RemoveWhere(id => !SigueTocando(id));
        if (dedoLibre >= 0 && !SigueTocando(dedoLibre)) dedoLibre = -1;
    }

    private static bool SigueTocando(int id)
    {
        foreach (Touch t in Input.touches)
        {
            if (t.fingerId == id) return true;
        }
        return false;
    }

    // La flecha que hay debajo del dedo, o null. Como en los botones, vale
    // tocar un poco fuera del dibujo.
    private Flecha FlechaEn(Vector2 p, float ancho)
    {
        if (quiereFlechas == Flechas.Cruceta)
        {
            // En la cruceta manda hacia dónde está el dedo desde el centro:
            // así se puede rodar el pulgar sin levantarlo.
            Vector2 d = p - CentroCruceta;
            if (d.magnitude > AlcanceCruceta || d.magnitude < 5f) return null;
            Vector2 hacia = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? new Vector2(Mathf.Sign(d.x), 0f) : new Vector2(0f, Mathf.Sign(d.y));
            return flechas.Find(f => f.grupo == Flechas.Cruceta && f.hacia == hacia);
        }

        Flecha mejor = null;
        float cerca = RadioBoton + Margen;
        foreach (Flecha f in flechas)
        {
            if (f.grupo != quiereFlechas) continue;
            float a = Vector2.Distance(f.derecha ? new Vector2(p.x - ancho, p.y) : p, f.centro);
            if (a < cerca)
            {
                cerca = a;
                mejor = f;
            }
        }
        return mejor;
    }

    // Un dedo cuando hay flechas. Devuelve true si el dedo ya está gastado
    // (mueve una flecha o arrastra), para que no cuente como otro botón.
    private bool DedoFlechas(int id, Vector2 pantalla, Vector2 p, float ancho, bool enBoton, bool acaba)
    {
        // ¿Dedo nuevo? Decidimos qué va a hacer hasta que se levante. No hace
        // falta que acabe de tocar: si ya tenías el pulgar puesto cuando
        // empieza el juego, también vale.
        if (!dedosFlecha.Contains(id) && id != dedoLibre)
        {
            if (enBoton) return false;
            if (FlechaEn(p, ancho) != null) dedosFlecha.Add(id);
            else if (dedoLibre < 0) dedoLibre = id;
            else return false;
        }

        if (acaba)
        {
            dedosFlecha.Remove(id);
            if (id == dedoLibre) dedoLibre = -1;
            return true;
        }

        if (id == dedoLibre)
        {
            sitioLibre = pantalla;
            return true;
        }

        // Puedes deslizar el pulgar de una flecha a otra sin levantarlo. Si
        // hay dos dedos en dos flechas, manda el último que llegó.
        Flecha f = FlechaEn(p, ancho);
        if (f != null) Eje = f.hacia;
        return true;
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

        // Con flechas no hay joystick.
        if (quiereFlechas != Flechas.Ninguna && DedoFlechas(id, pantalla, p, ancho, toca, acaba))
        {
            return false;
        }
        if (id != dedoStick)
        {
            if (enVoltereta)
            {
                VolteretaPulsado |= empieza;
                tocaVoltereta |= !acaba;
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

        if (quiereFlechas != Flechas.Ninguna)
        {
            return false;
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

    // Gira un dibujo un cuarto de vuelta hacia la derecha: lo que era la
    // columna de la izquierda, leída de abajo arriba, pasa a ser la primera fila.
    private static string[] GirarDibujo(string[] d)
    {
        string[] girado = new string[d.Length];
        for (int fila = 0; fila < d.Length; fila++)
        {
            char[] letras = new char[d.Length];
            for (int c = 0; c < d.Length; c++)
            {
                letras[c] = d[d.Length - 1 - c][fila];
            }
            girado[fila] = new string(letras);
        }
        return girado;
    }

    // Un botón redondo de color, con aro blanco y un dibujo en el centro.
    // "luz" es el mismo botón iluminado, para cuando lo estás pulsando.
    private static Sprite Boton_(Color col, string[] dibujo, float r = RadioBoton, bool luz = false)
    {
        float aBorde = luz ? 0.95f : 0.55f, aRelleno = luz ? 0.8f : 0.42f;
        int n = Mathf.CeilToInt(r * 2f);
        Texture2D tex = Textura(n);
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                Color c = d > r ? Color.clear : (d > r - 2f ? new Color(1f, 1f, 1f, aBorde) : new Color(col.r, col.g, col.b, aRelleno));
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
