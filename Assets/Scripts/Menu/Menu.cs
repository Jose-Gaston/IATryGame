using System;                       // Action: una función guardada en una variable
using System.Collections;           // IEnumerator, para las corrutinas
using System.Collections.Generic;   // List, listas que pueden crecer
using UnityEngine;                  // Lo básico de Unity
using UnityEngine.SceneManagement;  // Para cargar la intro al pulsar "Jugar"
using UnityEngine.UI;               // Text e Image, la interfaz

// El menú de inicio. Se ve el cuarto de la intro y el menú sale en la pantalla
// del monitor, como si fuera un terminal viejo. Hay varias pantallas:
//   - Principal: Jugar, Opciones, Idioma, Controles y Créditos.
//   - Opciones: volumen de música y efectos, y pantalla completa.
//   - Idioma: español (los demás saldrán más adelante).
//   - Controles: eliges ordenador o móvil y se ve una lámina con todo.
//   - Créditos: quién ha hecho el juego y enlaces a su portfolio e itch.io.
// Se maneja con ratón, con el dedo o con el teclado (flechas o W/S, Enter o
// Espacio para elegir, Escape para volver).
//
// Todo lo que se escribe se crea desde aquí con código. Las posiciones están
// en píxeles del dibujo (480 x 270), contando desde ARRIBA a la izquierda,
// igual que en las maquetas: así es fácil comparar.

public class Menu : MonoBehaviour
{
    [Header("Dibujos")]
    [Tooltip("El cuarto con el monitor apagado en verde oscuro (480 x 270).")]
    [SerializeField] private Sprite fondo;
    [SerializeField] private Sprite controlesOrdenador;
    [SerializeField] private Sprite controlesMovil;
    [Tooltip("Banderas en este orden: español, catalán, inglés y sueco.")]
    [SerializeField] private Sprite[] banderas;

    [Header("Interfaz")]
    [Tooltip("El Canvas donde se escriben los textos.")]
    [SerializeField] private RectTransform lienzo;
    [SerializeField] private Font fuente;

    [Header("Textos")]
    [SerializeField] private string nombreJuego = "GAMING ACROSS TIME";
    [SerializeField] private string version = "v0.1";
    [Tooltip("El nombre partido en dos líneas: entero no cabe en el monitor.")]
    [SerializeField] private string autorLinea1 = "Josep Maria";
    [SerializeField] private string autorLinea2 = "Wänseth Rodriguez";

    [Header("Enlaces de los créditos")]
    [Tooltip("Dirección completa, con https://. Si se deja vacía, el botón no hace nada.")]
    [SerializeField] private string enlacePortfolio = "";
    [SerializeField] private string enlaceItch = "";

    [Header("Jugar")]
    [SerializeField] private string escenaJugar = "Intro";

    // Las pantallas del menú. Un "enum" es una lista de nombres.
    private enum Pantalla { Principal, Opciones, Idioma, Controles, ControlesOrdenador, ControlesMovil, Creditos }

    // Cada línea del menú que se puede elegir.
    private class Opcion
    {
        public string texto;
        public float x, y;          // Arriba a la izquierda del texto, en píxeles del dibujo.
        public float xCursor;       // Dónde va el ">" cuando está elegida.
        public bool gris;           // Se ve, pero no se puede elegir.
        public Action elegir;       // Lo que pasa al pulsarla.
        public Action<int> cambiar; // Lo que pasa con izquierda (-1) y derecha (+1). Puede no tener.
        public Text etiqueta;       // El texto ya creado en pantalla.
    }

    // Colores del terminal, los mismos de las maquetas.
    private static readonly Color Verde = Hex(0x9fe8b8);   // Opción elegida.
    private static readonly Color Oscuro = Hex(0x3f7a55);  // Opción normal y títulos.
    private static readonly Color Gris = Hex(0x5c6e63);    // Lo que aún no se puede usar.
    private static readonly Color Pantallita = Hex(0x0d1a12);
    private static readonly Color Naranja = Hex(0xf5a65b); // El nombre del juego.
    private static readonly Color Sombra = Hex(0x1d1622);

    // La pantalla del monitor dentro del dibujo: x, y, ancho y alto.
    private const float SX = 156f, SY = 49f, SW = 169f, SH = 93f;

    // Claves con las que se guardan las opciones en el ordenador del jugador.
    public const string ClaveMusica = "VolumenMusica";
    public const string ClaveEfectos = "VolumenEfectos";

    private Pantalla pantalla;
    private readonly List<Opcion> opciones = new List<Opcion>();
    private int elegida;                  // Qué opción está marcada ahora.
    private RectTransform contenido;      // Padre de todo lo que se dibuja: se borra al cambiar de pantalla.
    private Text cursor;                  // El ">".
    private SpriteRenderer lamina;        // La lámina de controles, encima del cuarto.
    private Image fundido;                // Negro para entrar y salir.
    private Vector3 ultimoRaton;          // Para saber si el ratón se ha movido.
    private bool saliendo;                // Ya se pulsó Jugar: no hacemos caso a nada más.

    private void Start()
    {
        // El cuarto de fondo y la lámina de controles (oculta hasta que se pida).
        Piezas.Crear(fondo, Color.white, 0, transform, "Fondo");
        lamina = Piezas.Crear(null, Color.white, 10, transform, "Lamina");

        // Un hueco que ocupa todo el lienzo. Todo lo de cada pantalla va dentro.
        contenido = new GameObject("Contenido", typeof(RectTransform)).GetComponent<RectTransform>();
        contenido.SetParent(lienzo, false);
        contenido.anchorMin = Vector2.zero;
        contenido.anchorMax = Vector2.one;
        contenido.offsetMin = contenido.offsetMax = Vector2.zero;

        // El fundido va el último para tapar todo lo demás.
        fundido = Caja(0f, 0f, 480f, 270f, Color.black, lienzo);
        fundido.name = "Fundido";

        ultimoRaton = Input.mousePosition;
        Mostrar(Pantalla.Principal);
        StartCoroutine(Fundir(1f, 0f, 0.6f));
    }

    // ------------------------------------------------------------------
    // Montar cada pantalla
    // ------------------------------------------------------------------

    // Borra lo que había y monta la pantalla pedida. "marcar" es la opción
    // que queda elegida (útil al volver de una subpantalla).
    private void Mostrar(Pantalla nueva, int marcar = 0)
    {
        pantalla = nueva;
        opciones.Clear();
        // Destroy borra al final del fotograma; antes lo sacamos del padre
        // para que no estorbe al crear lo nuevo.
        for (int i = contenido.childCount - 1; i >= 0; i--)
        {
            Transform hijo = contenido.GetChild(i);
            hijo.SetParent(null, false);
            Destroy(hijo.gameObject);
        }
        lamina.sprite = null;

        switch (nueva)
        {
            case Pantalla.Principal: MontarPrincipal(); break;
            case Pantalla.Opciones: MontarOpciones(); break;
            case Pantalla.Idioma: MontarIdioma(); break;
            case Pantalla.Controles: MontarControles(); break;
            case Pantalla.ControlesOrdenador: lamina.sprite = controlesOrdenador; break;
            case Pantalla.ControlesMovil: lamina.sprite = controlesMovil; break;
            case Pantalla.Creditos: MontarCreditos(); break;
        }

        // Creamos los textos de las opciones y el cursor.
        foreach (Opcion o in opciones)
        {
            o.etiqueta = Texto(o.texto, o.x, o.y, Oscuro);
        }
        cursor = Texto(">", 0f, 0f, Verde);
        cursor.gameObject.SetActive(false);

        elegida = -1;
        if (opciones.Count > 0)
        {
            Marcar(Mathf.Clamp(marcar, 0, opciones.Count - 1));
        }
    }

    private void MontarPrincipal()
    {
        // Una franja oscura arriba para que el nombre se lea bien sobre la pared.
        Caja(0f, 0f, 480f, 44f, new Color(8f / 255f, 6f / 255f, 16f / 255f, 0.55f), contenido);

        // El nombre del juego, al doble de tamaño y con sombra.
        Text titulo = Texto(nombreJuego, 240f, 8f, Naranja, TextAnchor.UpperCenter);
        titulo.rectTransform.localScale = new Vector3(2f, 2f, 1f);
        Shadow sombra = titulo.gameObject.AddComponent<Shadow>();
        sombra.effectColor = Sombra;
        sombra.effectDistance = new Vector2(1f, -1f);   // Con la escala 2, son 2 píxeles.

        Texto(version, 452f, 256f, Hex(0x6a6080));

        Nueva("Jugar", SY + 10f, () => StartCoroutine(Jugar()));
        Nueva("Opciones", SY + 26f, () => Mostrar(Pantalla.Opciones));
        Nueva("Idioma", SY + 42f, () => Mostrar(Pantalla.Idioma));
        Nueva("Controles", SY + 58f, () => Mostrar(Pantalla.Controles));
        Nueva("Créditos", SY + 74f, () => Mostrar(Pantalla.Creditos));
    }

    private void MontarOpciones()
    {
        Texto("> OPCIONES_", SX + 6f, SY + 5f, Oscuro);

        Volumen("Música", ClaveMusica, SY + 22f);
        Volumen("Efectos", ClaveEfectos, SY + 38f);

        // En el móvil no hay ventana que agrandar, así que no la enseñamos.
        float yVolver = SY + 74f;
        if (!Application.isMobilePlatform)
        {
            float y = SY + 54f;
            Opcion completa = Nueva("Pantalla completa", y, CambiarPantallaCompleta);
            completa.cambiar = d => CambiarPantallaCompleta();
            // La casilla: un cuadro con un punto dentro si está activada.
            Caja(SX + 140f, y + 2f, 8f, 8f, Oscuro, contenido);
            Caja(SX + 141f, y + 3f, 6f, 6f, Pantallita, contenido);
            if (Screen.fullScreen)
            {
                Caja(SX + 142f, y + 4f, 4f, 4f, Verde, contenido);
            }
        }

        Nueva("Volver", yVolver, () => Mostrar(Pantalla.Principal, 1));
    }

    // Una línea de volumen con 5 rayitas. Se cambia con izquierda/derecha, o
    // pulsando (cada pulsación sube una y después de 5 vuelve a 0).
    private void Volumen(string nombre, string clave, float y)
    {
        int nivel = PlayerPrefs.GetInt(clave, 4);
        int indice = opciones.Count;   // Para volver a marcarla al redibujar.

        Opcion o = Nueva(nombre, y, null);
        o.cambiar = d =>
        {
            PlayerPrefs.SetInt(clave, Mathf.Clamp(PlayerPrefs.GetInt(clave, 4) + d, 0, 5));
            Mostrar(Pantalla.Opciones, indice);
        };
        o.elegir = () =>
        {
            PlayerPrefs.SetInt(clave, (PlayerPrefs.GetInt(clave, 4) + 1) % 6);
            Mostrar(Pantalla.Opciones, indice);
        };

        for (int k = 0; k < 5; k++)
        {
            Caja(SX + 92f + k * 9f, y + 3f, 7f, 6f, k < nivel ? Verde : Oscuro, contenido);
        }
    }

    private void CambiarPantallaCompleta()
    {
        // En la web, el navegador solo deja ponerla justo después de un clic o
        // una tecla, y Unity se encarga de eso. El cambio llega en el
        // fotograma siguiente, así que esperamos un poco antes de redibujar.
        Screen.fullScreen = !Screen.fullScreen;
        StartCoroutine(RedibujarLuego(Pantalla.Opciones, 2));
    }

    private IEnumerator RedibujarLuego(Pantalla p, int marcar)
    {
        yield return new WaitForSecondsRealtime(0.15f);
        if (pantalla == p)
        {
            Mostrar(p, marcar);
        }
    }

    private void MontarIdioma()
    {
        Texto("> IDIOMA_", SX + 6f, SY + 5f, Oscuro);

        string[] nombres = { "Español", "Català", "English", "Svenska" };
        for (int i = 0; i < nombres.Length; i++)
        {
            float y = SY + 19f + i * 14f;
            bool proximamente = i > 0;

            Image bandera = Caja(SX + 12f, y + 1f, 16f, 11f, Color.white, contenido);
            bandera.sprite = banderas[i];
            if (proximamente)
            {
                bandera.color = new Color(0.45f, 0.45f, 0.45f);   // Apagada.
                Texto("próximamente", SX + 92f, y, Gris);
            }

            Opcion o = Nueva(nombres[i], y, () => { }, SX + 33f);
            o.xCursor = SX + 3f;
            o.gris = proximamente;
        }

        Nueva("Volver", SY + 77f, () => Mostrar(Pantalla.Principal, 2), SX + 33f);
    }

    private void MontarControles()
    {
        Texto("> CONTROLES_", SX + 6f, SY + 5f, Oscuro);
        Nueva("Ordenador", SY + 22f, () => Mostrar(Pantalla.ControlesOrdenador));
        Nueva("Móvil / táctil", SY + 38f, () => Mostrar(Pantalla.ControlesMovil));
        Nueva("Volver", SY + 70f, () => Mostrar(Pantalla.Principal, 3));
    }

    private void MontarCreditos()
    {
        Texto("> CRÉDITOS_", SX + 6f, SY + 5f, Oscuro);
        Texto("Un juego de", SX + 12f, SY + 17f, Oscuro);
        Texto(autorLinea1, SX + 12f, SY + 28f, Verde);
        Texto(autorLinea2, SX + 12f, SY + 38f, Verde);
        Nueva("Portfolio", SY + 54f, () => Abrir(enlacePortfolio));
        Nueva("itch.io", SY + 66f, () => Abrir(enlaceItch));
        Nueva("Volver", SY + 78f, () => Mostrar(Pantalla.Principal, 4));
    }

    // Abre una página web en el navegador (o en una pestaña nueva en la web).
    private static void Abrir(string enlace)
    {
        if (!string.IsNullOrEmpty(enlace))
        {
            Application.OpenURL(enlace);
        }
    }

    // Apunta una opción nueva en la lista. Por defecto va en la columna de
    // las opciones del monitor.
    private Opcion Nueva(string texto, float y, Action elegir, float x = SX + 12f)
    {
        Opcion o = new Opcion { texto = texto, x = x, y = y, xCursor = x - 9f, elegir = elegir };
        opciones.Add(o);
        return o;
    }

    // ------------------------------------------------------------------
    // Manejo: teclado, ratón y dedo
    // ------------------------------------------------------------------

    private void Update()
    {
        if (saliendo)
        {
            return;
        }

        // Las láminas de controles se cierran con cualquier pulsación.
        if (pantalla == Pantalla.ControlesOrdenador || pantalla == Pantalla.ControlesMovil)
        {
            if (Input.anyKeyDown || Input.GetMouseButtonDown(0))
            {
                Mostrar(Pantalla.Controles, pantalla == Pantalla.ControlesOrdenador ? 0 : 1);
            }
            return;
        }

        // Teclado: arriba, abajo, izquierda, derecha, elegir y volver.
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) Mover(-1);
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) Mover(1);
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) Cambiar(-1);
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) Cambiar(1);
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)
            || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Z))
        {
            Elegir();
            return;
        }
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace))
        {
            Volver();
            return;
        }

        // Ratón: si se ha movido, marca la opción que tiene debajo.
        // Al hacer clic (o tocar con el dedo), la elige.
        int debajo = OpcionBajoRaton();
        if (Input.mousePosition != ultimoRaton)
        {
            ultimoRaton = Input.mousePosition;
            if (debajo >= 0)
            {
                Marcar(debajo);
            }
        }
        if (Input.GetMouseButtonDown(0) && debajo >= 0)
        {
            Marcar(debajo);
            Elegir();
        }
    }

    // Sube o baja por la lista saltándose las opciones grises.
    private void Mover(int paso)
    {
        if (opciones.Count == 0) return;
        int i = elegida;
        for (int vueltas = 0; vueltas < opciones.Count; vueltas++)
        {
            // El "+ opciones.Count" evita números negativos al subir desde la primera.
            i = (i + paso + opciones.Count) % opciones.Count;
            if (!opciones[i].gris)
            {
                Marcar(i);
                return;
            }
        }
    }

    private void Cambiar(int d)
    {
        if (elegida >= 0 && opciones[elegida].cambiar != null)
        {
            opciones[elegida].cambiar(d);
        }
    }

    private void Elegir()
    {
        if (elegida >= 0 && !opciones[elegida].gris && opciones[elegida].elegir != null)
        {
            opciones[elegida].elegir();
        }
    }

    // Escape: vuelve a la pantalla anterior (en la principal no hace nada).
    private void Volver()
    {
        switch (pantalla)
        {
            case Pantalla.Opciones: Mostrar(Pantalla.Principal, 1); break;
            case Pantalla.Idioma: Mostrar(Pantalla.Principal, 2); break;
            case Pantalla.Controles: Mostrar(Pantalla.Principal, 3); break;
            case Pantalla.Creditos: Mostrar(Pantalla.Principal, 4); break;
        }
    }

    // Pinta la opción i como elegida: verde y con el ">" delante.
    private void Marcar(int i)
    {
        if (i == elegida || opciones[i].gris) return;
        elegida = i;
        for (int k = 0; k < opciones.Count; k++)
        {
            Opcion o = opciones[k];
            o.etiqueta.color = o.gris ? Gris : (k == elegida ? Verde : Oscuro);
        }
        cursor.gameObject.SetActive(true);
        Colocar(cursor.rectTransform, opciones[i].xCursor, opciones[i].y);
    }

    // ¿Qué opción hay debajo del ratón? -1 si ninguna.
    private int OpcionBajoRaton()
    {
        // Pasamos la posición del ratón (en píxeles de la pantalla real) a
        // la del lienzo, que mide 480 x 270 y tiene el 0, 0 en el centro.
        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(lienzo, Input.mousePosition, null, out local))
        {
            return -1;
        }
        // Y de ahí a píxeles del dibujo contando desde arriba a la izquierda.
        float mx = local.x + 240f;
        float my = 135f - local.y;

        for (int i = 0; i < opciones.Count; i++)
        {
            Opcion o = opciones[i];
            // Cada opción ocupa una franja de 13 píxeles de alto, desde el
            // cursor hasta el borde derecho del monitor.
            if (mx >= o.xCursor - 2f && mx <= SX + SW && my >= o.y - 1f && my <= o.y + 12f)
            {
                return i;
            }
        }
        return -1;
    }

    // ------------------------------------------------------------------
    // Salir a jugar
    // ------------------------------------------------------------------

    private IEnumerator Jugar()
    {
        saliendo = true;
        yield return Fundir(0f, 1f, 0.6f);
        SceneManager.LoadScene(escenaJugar);
    }

    private IEnumerator Fundir(float desde, float hasta, float segundos)
    {
        fundido.gameObject.SetActive(true);
        for (float t = 0f; t < segundos; t += Time.deltaTime)
        {
            fundido.color = new Color(0f, 0f, 0f, Mathf.Lerp(desde, hasta, t / segundos));
            yield return null;
        }
        fundido.color = new Color(0f, 0f, 0f, hasta);
        // Si ha quedado transparente lo apagamos, para que no tape los clics.
        fundido.gameObject.SetActive(hasta > 0f);
    }

    // ------------------------------------------------------------------
    // Ayudas para crear cosas en el lienzo
    // ------------------------------------------------------------------

    // Escribe un texto con la fuente del juego. (x, y) es su esquina de
    // arriba a la izquierda (o el centro de arriba, si va centrado).
    private Text Texto(string s, float x, float y, Color color, TextAnchor alineado = TextAnchor.UpperLeft)
    {
        Text t = new GameObject("Texto", typeof(RectTransform)).AddComponent<Text>();
        t.transform.SetParent(contenido, false);
        t.font = fuente;
        t.fontSize = 11;
        t.color = color;
        t.text = s;
        t.alignment = alineado;
        // Overflow: el texto no se corta ni salta de línea aunque no quepa en su caja.
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        RectTransform rt = t.rectTransform;
        rt.sizeDelta = new Vector2(0f, 11f);
        rt.pivot = alineado == TextAnchor.UpperCenter ? new Vector2(0.5f, 1f) : new Vector2(0f, 1f);
        Colocar(rt, x, y);
        return t;
    }

    // Un rectángulo de color (o un dibujo, si luego se le pone sprite).
    private static Image Caja(float x, float y, float w, float h, Color color, RectTransform padre)
    {
        Image img = new GameObject("Caja", typeof(RectTransform)).AddComponent<Image>();
        img.transform.SetParent(padre, false);
        img.color = color;
        img.raycastTarget = false;
        RectTransform rt = img.rectTransform;
        rt.pivot = new Vector2(0f, 1f);
        rt.sizeDelta = new Vector2(w, h);
        Colocar(rt, x, y);
        return img;
    }

    // Pone algo en (x, y) del dibujo. El lienzo tiene el 0, 0 en el centro y
    // la Y hacia arriba; el dibujo, en la esquina de arriba y la Y hacia abajo.
    private static void Colocar(RectTransform rt, float x, float y)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x - 240f, 135f - y);
    }

    // Convierte un color escrito como 0xRRGGBB en un Color de Unity.
    private static Color Hex(int rgb)
    {
        return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
    }
}
