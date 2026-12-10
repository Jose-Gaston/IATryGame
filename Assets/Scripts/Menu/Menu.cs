using System.Collections;           // IEnumerator, para las corrutinas
using UnityEngine;                  // Lo básico de Unity
using UnityEngine.SceneManagement;  // Para cargar la intro o el mundo al jugar
using UnityEngine.UI;               // Text, Image y Shadow

// El menú de inicio. Se ve el cuarto de la intro y el menú sale en la pantalla
// del monitor, como si fuera un terminal viejo. Hay varias pantallas:
//   - Principal: Continuar (si hay partida a medias), Jugar o Nueva partida,
//     Opciones, Idioma, Controles y Créditos.
//   - Opciones: volumen de música y efectos, y pantalla completa.
//   - Idioma: español (los demás saldrán más adelante).
//   - Controles: eliges ordenador o móvil y se ve una lámina con todo.
//   - Créditos: quién ha hecho el juego y enlaces a su portfolio e itch.io.
//   - Tienda y Armario: las skins. Se entra con los dos botones con dibujo
//     de la derecha (la moneda y el armario). Están en MenuTienda.cs, la
//     otra mitad de esta clase ("partial" deja repartirla en varios archivos).
// Lo de moverse por las opciones (teclado, ratón y dedo) y las ayudas para
// dibujar están en Terminal, de la que hereda: la pausa usa lo mismo.

public partial class Menu : Terminal
{
    [Header("Dibujos")]
    [Tooltip("El cuarto con el monitor apagado en verde oscuro (480 x 270).")]
    [SerializeField] private Sprite fondo;
    [SerializeField] private Sprite controlesOrdenador;
    [SerializeField] private Sprite controlesMovil;
    [Tooltip("Iconos de los mundos, en orden: Rebote, Muro, Enjambre, Laberinto, Salto, Reino y Jefe. " +
             "Las láminas de controles traen un \"?\" en su sitio; el icono solo se pone si ya has llegado a ese mundo.")]
    [SerializeField] private Sprite[] iconos;
    [Tooltip("Banderas en este orden: español, catalán, inglés y sueco.")]
    [SerializeField] private Sprite[] banderas;
    [Tooltip("Iconos pequeños (12 x 11) delante de los enlaces de los créditos.")]
    [SerializeField] private Sprite iconoPortfolio;
    [SerializeField] private Sprite iconoItch;
    [Tooltip("La moneda que sale abajo a la izquierda, con todas las que llevas.")]
    [SerializeField] private Sprite iconoMoneda;
    [Tooltip("Los botones del menú para ir a la tienda (una moneda) y al armario.")]
    [SerializeField] private Sprite botonTienda;
    [SerializeField] private Sprite botonArmario;
    [Tooltip("La máquina de bolas de la tienda (40 x 58).")]
    [SerializeField] private Sprite maquinaGacha;

    [Header("Textos")]
    [Tooltip("El nombre corto, en grande.")]
    [SerializeField] private string nombreJuego = "PNG";
    [Tooltip("Lo que significa, debajo y más pequeño.")]
    [SerializeField] private string subtitulo = "Pony Not Genuine";
    [SerializeField] private string version = "v0.1";
    [Tooltip("El nombre partido en dos líneas: entero no cabe en el monitor.")]
    [SerializeField] private string autorLinea1 = "Josep Maria";
    [SerializeField] private string autorLinea2 = "Wänseth Rodriguez";

    [Header("Enlaces de los créditos")]
    [Tooltip("Dirección completa, con https://. Si se deja vacía, el botón no hace nada.")]
    [SerializeField] private string enlacePortfolio = "https://josepwanseth.portfoliobox.net/";
    [SerializeField] private string enlaceItch = "https://truesoul.itch.io/";

    [Header("Jugar")]
    [Tooltip("Escena con la que empieza una partida nueva.")]
    [SerializeField] private string escenaJugar = "00_Intro";

    // Las pantallas del menú. Un "enum" es una lista de nombres.
    private enum Pantalla { Principal, Dificultad, Opciones, Idioma, Controles, ControlesOrdenador, ControlesMovil, Creditos, Tienda, Armario, Modo, Minijuegos }

    private static readonly Color Naranja = Hex(0xf5a65b); // El nombre del juego.
    private static readonly Color Sombra = Hex(0x1d1622);

    // La pantalla del monitor dentro del dibujo: x, y, ancho y alto.
    private const float SX = 156f, SY = 49f, SW = 169f, SH = 93f;
    private const float Columna = SX + 12f;   // Donde empiezan las opciones.

    private Pantalla pantalla;
    private SpriteRenderer lamina;          // La lámina de controles, encima del cuarto.
    private SpriteRenderer[] dibujosIconos; // Los iconos de los mundos, encima de la lámina.
    private Image fundido;                  // Negro para entrar y salir.
    private bool saliendo;                  // Ya se eligió jugar: no hacemos caso a nada más.
    private int extra;                      // 1 si hay "Continuar" arriba (mueve las demás una línea).

    private void Start()
    {
        // El cuarto de fondo y la lámina de controles (oculta hasta que se pida).
        Piezas.Crear(fondo, Color.white, 0, transform, "Fondo");
        lamina = Piezas.Crear(null, Color.white, 10, transform, "Lamina");

        // Un icono por mundo, en la columna de la izquierda de la lámina.
        // En el dibujo, la fila i empieza en y = 30 + i * 28 y el icono mide
        // 30 x 26 a partir de x = 24. Aquí van por su centro y con la Y hacia
        // arriba (el centro de la pantalla es 0, 0).
        dibujosIconos = new SpriteRenderer[iconos.Length];
        for (int i = 0; i < iconos.Length; i++)
        {
            dibujosIconos[i] = Piezas.Crear(iconos[i], Color.white, 11, lamina.transform, "Icono" + i);
            dibujosIconos[i].transform.localPosition = new Vector3(24f + 15f - 240f, 135f - (30f + i * 28f + 13f), 0f);
        }

        CrearContenido();
        bordeDerecho = SX + SW;   // Cada opción se puede pulsar hasta el borde del monitor.

        // El fundido va el último para tapar todo lo demás.
        fundido = Caja(0f, 0f, 480f, 270f, Color.black, lienzo);
        fundido.name = "Fundido";

        // Si vienes de perder en un minijuego, vuelves directo a su lista.
        if (Minijuegos.VolverALaLista)
        {
            Minijuegos.VolverALaLista = false;
            Mostrar(Pantalla.Minijuegos);
        }
        else
        {
            Mostrar(Pantalla.Principal);
        }
        StartCoroutine(Fundir(1f, 0f, 0.6f));
        Progreso.CambioMonedas += AlCambiarMonedas;   // Se quita en OnDestroy (MenuTienda.cs).
    }

    // ------------------------------------------------------------------
    // Montar cada pantalla
    // ------------------------------------------------------------------

    // Borra lo que había y monta la pantalla pedida. "marcar" es la opción
    // que queda elegida (útil al volver de una subpantalla).
    private void Mostrar(Pantalla nueva, int marcar = 0)
    {
        pantalla = nueva;
        Limpiar();
        bordeDerecho = SX + SW;   // Hasta dónde se pueden pulsar las líneas (la principal lo cambia).

        lamina.sprite = null;
        bool conLamina = nueva == Pantalla.ControlesOrdenador || nueva == Pantalla.ControlesMovil;
        for (int i = 0; i < dibujosIconos.Length; i++)
        {
            // Sin spoilers: solo se ven los mundos a los que ya has llegado.
            dibujosIconos[i].gameObject.SetActive(conLamina && Progreso.Visto(i));
        }

        switch (nueva)
        {
            case Pantalla.Principal: MontarPrincipal(); break;
            case Pantalla.Dificultad: MontarDificultad(); break;
            case Pantalla.Opciones: MontarOpciones(); break;
            case Pantalla.Idioma: MontarIdioma(); break;
            case Pantalla.Controles: MontarControles(); break;
            case Pantalla.ControlesOrdenador: lamina.sprite = Idioma.Dibujo(controlesOrdenador); break;
            case Pantalla.ControlesMovil: lamina.sprite = Idioma.Dibujo(controlesMovil); break;
            case Pantalla.Creditos: MontarCreditos(); break;
            case Pantalla.Tienda:
            case Pantalla.Armario: EntrarTienda(); MontarTienda(); break;
            case Pantalla.Modo: MontarModo(); break;
            case Pantalla.Minijuegos: MontarMinijuegos(); break;
        }

        CrearOpciones(marcar);
    }

    private void MontarPrincipal()
    {
        // Una franja oscura arriba para que el nombre se lea bien sobre la pared.
        Caja(0f, 0f, 480f, 46f, new Color(8f / 255f, 6f / 255f, 16f / 255f, 0.55f), contenido);

        // El nombre del juego: "PNG" al triple de tamaño y, debajo, lo que
        // significa. Los dos con sombra.
        Text titulo = Texto(nombreJuego, 240f, 1f, Naranja, TextAnchor.UpperCenter);
        titulo.rectTransform.localScale = new Vector3(3f, 3f, 1f);
        Shadow sombra = titulo.gameObject.AddComponent<Shadow>();
        sombra.effectColor = Sombra;
        sombra.effectDistance = new Vector2(1f, -1f);   // Con la escala 3, son 3 píxeles.

        Text debajo = Texto(subtitulo, 240f, 33f, Hex(0xffd9a8), TextAnchor.UpperCenter);
        Shadow sombra2 = debajo.gameObject.AddComponent<Shadow>();
        sombra2.effectColor = Sombra;
        sombra2.effectDistance = new Vector2(1f, -1f);

        Texto(version, 452f, 256f, Hex(0x6a6080));

        // Abajo a la izquierda, las monedas que llevas en todo el juego
        // (no se pierden nunca; algún día habrá tienda).
        if (iconoMoneda != null)
        {
            Image icono = Caja(8f, 254f, 6f, 8f, Color.white, contenido);
            icono.sprite = iconoMoneda;
            Text monedas = Texto("x" + Progreso.Monedas, 17f, 254f, Hex(0xf2c14e));
            Shadow sombraMonedas = monedas.gameObject.AddComponent<Shadow>();
            sombraMonedas.effectColor = Sombra;
            sombraMonedas.effectDistance = new Vector2(1f, -1f);
        }

        // Si hay una partida a medias, arriba del todo sale "Continuar" y
        // "Jugar" pasa a llamarse "Nueva partida". Con seis líneas, van más juntas.
        int actual = Progreso.MundoActual;
        extra = actual >= 0 ? 1 : 0;
        float y = extra == 1 ? SY + 8f : SY + 10f;
        float paso = extra == 1 ? 14f : 16f;

        if (extra == 1)
        {
            Nueva("Continuar", Columna, y, () => StartCoroutine(Jugar(Progreso.EscenaDe(actual), false)));
            y += paso;
        }
        // Jugar: primero se elige entre la historia y los minijuegos.
        Nueva(extra == 1 ? "Nueva partida" : "Jugar", Columna, y, () => Mostrar(Pantalla.Modo));
        Nueva("Opciones", Columna, y + paso, () => Mostrar(Pantalla.Opciones));
        Nueva("Idioma", Columna, y + paso * 2f, () => Mostrar(Pantalla.Idioma));
        Nueva("Controles", Columna, y + paso * 3f, () => Mostrar(Pantalla.Controles));
        Nueva("Créditos", Columna, y + paso * 4f, () => Mostrar(Pantalla.Creditos));

        // A la derecha de la pantalla del PC, dos botones con dibujo: la
        // moneda (la tienda) y el armario. Van después de las líneas de texto.
        BotonesTienda();
    }

    // ------------------------------------------------------------------
    // Dificultad
    // ------------------------------------------------------------------

    // Lo que se explica debajo de cada dificultad (dos líneas).
    private static readonly string[,] ExplicaDificultad =
    {
        { "Para disfrutar de la", "historia sin agobios." },
        { "El que el desarrollador", "quiere que juegues." },
        { "Una vida.", "Cuídala bien." },
        { "Sin golpes. Un fallo", "y fuera. Todo más rápido." },
    };

    private Text explica1, explica2;   // Las dos líneas de la explicación.

    // Se elige al empezar partida y ya no se cambia hasta la siguiente.
    private void MontarDificultad()
    {
        Texto("> DIFICULTAD_", SX + 6f, SY + 5f, Oscuro);
        string[] nombres = { "Fácil", "Medio (Recomendado)", "Difícil", "Infierno" };
        for (int i = 0; i < 4; i++)
        {
            float y = SY + 16f + i * 11f;
            Dificultad cual = (Dificultad)i;
            Opcion o = Nueva(nombres[i], Columna, y, () => Empezar(cual));
        }
        explica1 = Texto("", Columna, SY + 61f, Gris);
        explica2 = Texto("", Columna, SY + 70f, Gris);
        Nueva("Volver", Columna, SY + 82f, () => Mostrar(Pantalla.Modo));
    }

    // Al moverte por las dificultades cambia la explicación de abajo.
    protected override void AlMarcar(int i)
    {
        if (pantalla == Pantalla.Principal)
        {
            AlMarcarPrincipal(i);
            return;
        }
        if (pantalla == Pantalla.Minijuegos)
        {
            AlMarcarMinijuego(i);
            return;
        }
        if (pantalla != Pantalla.Dificultad || explica1 == null)
        {
            return;
        }
        bool esDificultad = i < ExplicaDificultad.GetLength(0);
        explica1.text = esDificultad ? ExplicaDificultad[i, 0] : "";
        explica2.text = esDificultad ? ExplicaDificultad[i, 1] : "";
    }

    // Apunta la dificultad elegida y empieza una partida nueva.
    private void Empezar(Dificultad cual)
    {
        Vidas.Modo = cual;
        Vidas.Llenar();   // Partida nueva: todas las vidas.
        StartCoroutine(Jugar(escenaJugar, true));
    }

    private void MontarOpciones()
    {
        Texto("> OPCIONES_", SX + 6f, SY + 5f, Oscuro);
        System.Action<int> redibujar = i => { if (pantalla == Pantalla.Opciones) Mostrar(Pantalla.Opciones, i); };
        Volumen("Música", ClaveMusica, Columna, SY + 20f, SX + 92f, redibujar);
        Volumen("Efectos", ClaveEfectos, Columna, SY + 34f, SX + 92f, redibujar);
        Silenciar(Columna, SY + 48f, SX + 136f, redibujar);
        PantallaCompleta(Columna, SY + 62f, SX + 140f, redibujar);
        Nueva("Volver", Columna, SY + 78f, () => Mostrar(Pantalla.Principal, 1 + extra));
    }

    private void MontarIdioma()
    {
        Texto("> IDIOMA_", SX + 6f, SY + 5f, Oscuro);

        // Una línea por idioma, con su bandera. El elegido lleva un marco verde.
        string[] nombres = Idioma.Nombres;
        for (int i = 0; i < nombres.Length; i++)
        {
            float y = SY + 19f + i * 14f;
            if (i == Idioma.Actual)
            {
                Caja(SX + 11f, y, 18f, 13f, Verde, contenido);   // El marco.
            }
            Image bandera = Caja(SX + 12f, y + 1f, 16f, 11f, Color.white, contenido);
            bandera.sprite = banderas[i];

            int cual = i;   // Copia: la "i" del bucle cambia en cada vuelta.
            Opcion o = Nueva(nombres[i], SX + 33f, y, () =>
            {
                // Cambia el idioma y vuelve a montar la pantalla ya traducida.
                Idioma.Actual = cual;
                Mostrar(Pantalla.Idioma, cual);
            });
            o.xCursor = SX + 3f;
        }

        Nueva("Volver", SX + 33f, SY + 77f, () => Mostrar(Pantalla.Principal, 2 + extra));
    }

    private void MontarControles()
    {
        Texto("> CONTROLES_", SX + 6f, SY + 5f, Oscuro);
        Nueva("Ordenador", Columna, SY + 22f, () => Mostrar(Pantalla.ControlesOrdenador));
        Nueva("Móvil / táctil", Columna, SY + 38f, () => Mostrar(Pantalla.ControlesMovil));
        Nueva("Volver", Columna, SY + 70f, () => Mostrar(Pantalla.Principal, 3 + extra));
    }

    private void MontarCreditos()
    {
        Texto("> CRÉDITOS_", SX + 6f, SY + 5f, Oscuro);
        Texto("Un juego de", SX + 12f, SY + 17f, Oscuro);
        Texto(autorLinea1, SX + 12f, SY + 28f, Verde);
        Texto(autorLinea2, SX + 12f, SY + 38f, Verde);
        // Cada enlace con su iconito delante; el texto se corre a la derecha.
        Enlace("Portfolio", iconoPortfolio, SY + 54f, enlacePortfolio);
        Enlace("itch.io", iconoItch, SY + 66f, enlaceItch);
        Nueva("Volver", Columna, SY + 78f, () => Mostrar(Pantalla.Principal, 4 + extra));
    }

    // Una opción de los créditos que abre una web, con su icono delante.
    private void Enlace(string texto, Sprite icono, float y, string direccion)
    {
        Image dibujo = Caja(Columna, y, 12f, 11f, Color.white, contenido);
        dibujo.sprite = icono;
        Opcion o = Nueva(texto, Columna + 16f, y, () => Abrir(direccion));
        o.xCursor = Columna - 9f;   // El ">" sigue en su sitio, antes del icono.
    }

    // Abre una página web en el navegador (o en una pestaña nueva en la web).
    private static void Abrir(string enlace)
    {
        if (!string.IsNullOrEmpty(enlace))
        {
            Application.OpenURL(enlace);
        }
    }

    // ------------------------------------------------------------------
    // Manejo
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
            if ((Input.anyKeyDown || Input.GetMouseButtonDown(0)) && !Pausa.Bloquea && !Input.GetKeyDown(KeyCode.M))
            {
                Mostrar(Pantalla.Controles, pantalla == Pantalla.ControlesOrdenador ? 0 : 1);
            }
            return;
        }

        // La tienda y el armario tienen su propio manejo (MenuTienda.cs).
        if (pantalla == Pantalla.Tienda || pantalla == Pantalla.Armario)
        {
            ManejarTienda();
            return;
        }
        ManejarEntrada();
    }

    // Escape: vuelve a la pantalla anterior (en la principal no hace nada).
    protected override void Volver()
    {
        switch (pantalla)
        {
            case Pantalla.Dificultad: Mostrar(Pantalla.Modo); break;
            case Pantalla.Modo: Mostrar(Pantalla.Principal, extra); break;
            case Pantalla.Minijuegos: Mostrar(Pantalla.Modo, 1); break;
            case Pantalla.Tienda: if (!girando) Mostrar(Pantalla.Principal, 5 + extra); break;
            case Pantalla.Armario: Mostrar(Pantalla.Principal, 6 + extra); break;
            case Pantalla.Opciones: Mostrar(Pantalla.Principal, 1 + extra); break;
            case Pantalla.Idioma: Mostrar(Pantalla.Principal, 2 + extra); break;
            case Pantalla.Controles: Mostrar(Pantalla.Principal, 3 + extra); break;
            case Pantalla.Creditos: Mostrar(Pantalla.Principal, 4 + extra); break;
        }
    }

    // ------------------------------------------------------------------
    // Salir a jugar
    // ------------------------------------------------------------------

    // Funde a negro y carga la escena. Si es partida nueva, antes olvida la
    // que había a medias.
    private IEnumerator Jugar(string escena, bool nueva)
    {
        saliendo = true;
        if (nueva)
        {
            Progreso.BorrarPartida();
        }
        Reto.Olvidar();   // Por si veníamos de la pelea final: se empieza limpio.
        yield return Fundir(0f, 1f, 0.6f);
        SceneManager.LoadScene(escena);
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
        // Si ha quedado transparente lo apagamos, para que no tape nada.
        fundido.gameObject.SetActive(hasta > 0f);
    }
}
