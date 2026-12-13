using UnityEngine;                     // Lo básico de Unity
using UnityEngine.SceneManagement;     // Para saber en qué escena estamos y volver al menú
using UnityEngine.UI;                  // Image

// La pausa. En cualquier mundo hay un botón "II" arriba a la derecha (en el
// ordenador también vale Escape o P). Al pulsarlo el juego se congela y sale
// un terminal verde con:
//   - Continuar: vuelve al juego.
//   - Controles: los del mundo en el que estás.
//   - Opciones: volumen de música y efectos, y pantalla completa.
//   - Volver al menú: pide confirmación y vuelve al menú de inicio.
//
// Al lado del "II" está el botón de silencio (una nota musical; tachada en
// rojo si está puesto). Ese sale siempre, también en el menú, la intro y el
// final; allí ocupa el sitio del "II". En el ordenador también vale la M.
//
// No está en ninguna escena: al arrancar el juego se crea solo a partir del
// molde "Pausa" de la carpeta Resources y sobrevive a los cambios de escena.
// Solo se ve en los mundos (no en el menú, la intro ni el final).
//
// [DefaultExecutionOrder(-100)] hace que su Update vaya ANTES que el de los
// demás scripts. Así, cuando tocas el botón, la pausa se entera primero y el
// mundo ya sabe que ese toque no es suyo (y no salta ni dispara).

[DefaultExecutionOrder(-100)]
public class Pausa : Terminal
{
    [Header("Dibujos")]
    [Tooltip("La tira de controles de cada mundo, en orden: Rebote, Muro, Enjambre, Laberinto, Salto, Reino y Jefe.")]
    [SerializeField] private Sprite[] tiras;

    [Tooltip("Escena del menú de inicio.")]
    [SerializeField] private string escenaMenu = "00_Menu";

    // ¿Está la pausa abierta? "static" para que cualquier script lo pueda
    // preguntar sin buscar este objeto: Pausa.Activa.
    public static bool Activa { get; private set; }

    // Después de tocar el botón o de cerrar la pausa con un clic, el dedo
    // sigue apoyado un momento. Hasta que lo levantas, los mundos no le hacen caso.
    private static bool esperandoSoltar;

    // Lo que preguntan los mundos antes de leer los controles: si es true,
    // no deben hacer caso a nada (ni teclado, ni ratón, ni dedos).
    public static bool Bloquea
    {
        get { return Activa || esperandoSoltar || Vidas.Reiniciando; }
    }

    private enum Pantalla { Principal, Controles, Opciones, Confirmar }

    private Pantalla pantalla;
    private int mundo = -1;            // El mundo de esta escena; -1 si no es un mundo.
    private GameObject boton;          // El "II".
    private Image silencio;            // El botón de la nota.

    // Dónde van los botones (x de la esquina de arriba a la izquierda).
    private const float XPausa = 461f;
    private const float XSilencio = 445f;
    private GameObject oscuro;         // Lo que oscurece el juego detrás del menú.
    private float tiempoAntes = 1f;    // Cómo iba el tiempo antes de pausar.

    // Unity llama a esto solo al arrancar el juego, antes de la primera escena.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Crear()
    {
        // Resources.Load busca el molde en cualquier carpeta llamada "Resources".
        GameObject molde = Resources.Load<GameObject>("Pausa");
        if (molde == null)
        {
            return;
        }
        GameObject pausa = Instantiate(molde);
        pausa.name = "Pausa";
        // DontDestroyOnLoad hace que sobreviva a los cambios de escena.
        DontDestroyOnLoad(pausa);
    }

    private void Awake()
    {
        // Primero lo oscuro, luego el botón y encima el menú: lo que se crea
        // después tapa a lo de antes.
        oscuro = Caja(0f, 0f, 480f, 270f, new Color(10f / 255f, 8f / 255f, 24f / 255f, 0.6f), lienzo).gameObject;
        oscuro.name = "Oscuro";
        oscuro.SetActive(false);

        boton = CrearBoton(XPausa, 5f);
        CrearContenido();

        // Para que un clic en la nota no llegue a los botones de debajo (por
        // ejemplo, a la zona de la intro que avanza el texto).
        if (lienzo.GetComponentInParent<GraphicRaycaster>() == null)
        {
            lienzo.GetComponentInParent<Canvas>().gameObject.AddComponent<GraphicRaycaster>();
        }

        SceneManager.sceneLoaded += AlCargar;
        Sonido.CambioSilencio += AlCambiarSilencio;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= AlCargar;
        Sonido.CambioSilencio -= AlCambiarSilencio;
    }

    // Dibuja (o redibuja) la nota: al lado del "II" si se ve, o en su sitio si no.
    private void DibujarSilencio()
    {
        if (silencio != null)
        {
            Destroy(silencio.gameObject);
        }
        float x = boton.activeSelf ? XSilencio : XPausa;
        silencio = Nota(x, 5f, Sonido.Silencio, lienzo);
        silencio.name = "BotonSilencio";
        silencio.raycastTarget = true;   // Se "traga" el clic (ver Awake).
        // Justo encima del "II": por debajo del menú de la pausa si está abierto.
        silencio.transform.SetSiblingIndex(boton.transform.GetSiblingIndex() + 1);
    }

    private void AlCambiarSilencio()
    {
        DibujarSilencio();
        if (Activa && pantalla == Pantalla.Opciones)
        {
            Mostrar(Pantalla.Opciones, 2);   // 2 = la línea "Silenciar todo".
        }
    }

    // El botón: un cuadradito oscuro de 14 x 14 con borde y dos rayas.
    private GameObject CrearBoton(float x, float y)
    {
        RectTransform b = Caja(x, y, 14f, 14f, new Color(8f / 255f, 6f / 255f, 16f / 255f, 0.6f), lienzo).rectTransform;
        b.name = "BotonPausa";
        // Las piezas van dentro del botón; Caja las coloca respecto al lienzo,
        // así que primero las ponemos en el lienzo y luego las metemos dentro.
        Image[] piezas =
        {
            Caja(x, y, 14f, 1f, Oscuro, lienzo),            // Borde de arriba.
            Caja(x, y + 13f, 14f, 1f, Oscuro, lienzo),      // Abajo.
            Caja(x, y, 1f, 14f, Oscuro, lienzo),            // Izquierda.
            Caja(x + 13f, y, 1f, 14f, Oscuro, lienzo),      // Derecha.
            Caja(x + 4f, y + 4f, 2f, 6f, Verde, lienzo),    // Raya 1.
            Caja(x + 8f, y + 4f, 2f, 6f, Verde, lienzo),    // Raya 2.
        };
        foreach (Image p in piezas)
        {
            p.transform.SetParent(b, true);   // true: no se mueve de donde está.
        }
        return b.gameObject;
    }

    // Cada vez que se carga una escena miramos si es un mundo.
    private void AlCargar(Scene escena, LoadSceneMode modo)
    {
        if (Activa)
        {
            Cerrar();
        }
        mundo = Progreso.MundoDe(escena.name);
        boton.SetActive(mundo >= 0);
        DibujarSilencio();
    }

    private void Update()
    {
        // ¿Ya ha levantado el dedo (o soltado el ratón)?
        if (esperandoSoltar && !Input.GetMouseButton(0) && Input.touchCount == 0)
        {
            esperandoSoltar = false;
        }

        // La nota funciona siempre, con la pausa abierta o cerrada.
        if (Input.GetKeyDown(KeyCode.M) || Toca(EnSilencio))
        {
            if (!Input.GetKeyDown(KeyCode.M))
            {
                esperandoSoltar = true;   // Ese clic no es para el juego.
            }
            Sonido.Silencio = !Sonido.Silencio;
            return;
        }

        if (mundo < 0 || Vidas.Reiniciando)
        {
            return;   // No es un mundo (o sale el aviso de sin vidas): aquí no hay pausa.
        }

        if (!Activa)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
            {
                Abrir();
            }
            else if (Toca(EnBoton))
            {
                esperandoSoltar = true;
                Abrir();
            }
            return;
        }

        // Con la pausa abierta: P o el botón la cierran; lo demás mueve el menú.
        if (Input.GetKeyDown(KeyCode.P) || Toca(EnBoton))
        {
            Cerrar();
            return;
        }
        ManejarEntrada();
    }

    // ¿Acaba de tocar un botón algún dedo (o el ratón)? "dentro" dice si un
    // punto de la pantalla cae en ese botón. El hueco que se puede tocar es
    // más grande que el dibujo, para que sea fácil acertar con el dedo.
    private bool Toca(System.Func<Vector2, bool> dentro)
    {
        if (Input.touchCount > 0)
        {
            foreach (Touch t in Input.touches)
            {
                if (t.phase == TouchPhase.Began && dentro(t.position))
                {
                    return true;
                }
            }
            return false;
        }
        return Input.GetMouseButtonDown(0) && dentro(Input.mousePosition);
    }

    // El "II" (solo si se ve).
    private bool EnBoton(Vector2 pantalla)
    {
        Vector2 p = EnDibujo(pantalla);
        return boton.activeSelf && p.x >= XPausa - 1f && p.y <= 26f;
    }

    // La nota: a la izquierda del "II", o en la esquina si no hay "II".
    private bool EnSilencio(Vector2 pantalla)
    {
        Vector2 p = EnDibujo(pantalla);
        if (p.y > 26f)
        {
            return false;
        }
        return boton.activeSelf ? (p.x >= XSilencio - 8f && p.x < XPausa - 1f) : p.x >= XPausa - 10f;
    }

    // ------------------------------------------------------------------
    // Abrir y cerrar
    // ------------------------------------------------------------------

    private void Abrir()
    {
        Activa = true;
        // timeScale = 0 congela todo lo que depende del tiempo: movimientos,
        // esperas, animaciones... Guardamos cómo estaba para dejarlo igual.
        tiempoAntes = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        AudioListener.pause = true;   // Y también los sonidos.
        oscuro.SetActive(true);
        Mostrar(Pantalla.Principal);
    }

    private void Cerrar()
    {
        Limpiar();
        oscuro.SetActive(false);
        Time.timeScale = tiempoAntes;
        AudioListener.pause = false;
        Activa = false;
        // Si se ha cerrado con un clic o un dedo, el mundo no debe tomarlo
        // como una jugada: esperamos a que lo suelte.
        if (Input.GetMouseButton(0) || Input.touchCount > 0)
        {
            esperandoSoltar = true;
        }
    }

    private void IrAlMenu()
    {
        Cerrar();
        Time.timeScale = 1f;
        Reto.Olvidar();   // Si estabas en un reto del jefe, se olvida.
        if (Minijuegos.Activo)
        {
            // Se guarda el récord (si lo has batido) y se vuelve a la lista de minijuegos.
            Minijuegos.Fallo(out bool _);
        }
        SceneManager.LoadScene(escenaMenu);
    }

    // ------------------------------------------------------------------
    // Pantallas
    // ------------------------------------------------------------------

    private void Mostrar(Pantalla nueva, int marcar = 0)
    {
        pantalla = nueva;
        Limpiar();
        switch (nueva)
        {
            case Pantalla.Principal: MontarPrincipal(); break;
            case Pantalla.Controles: MontarControles(); break;
            case Pantalla.Opciones: MontarOpciones(); break;
            case Pantalla.Confirmar: MontarConfirmar(); break;
        }
        CrearOpciones(marcar);
    }

    // En los minijuegos la pausa es distinta (ver MontarPrincipalMinijuego):
    // no tiene la línea "Controles", así que las demás suben una.
    private bool EnMinijuego => Minijuegos.Activo && mundo >= 0;
    private int LineaOpciones => EnMinijuego ? 1 : 2;
    private int LineaVolver => EnMinijuego ? 2 : 3;

    private void MontarPrincipal()
    {
        if (EnMinijuego)
        {
            MontarPrincipalMinijuego();
            return;
        }
        Panel(160f, 70f, 160f, 104f);
        bordeDerecho = 320f;
        Texto("> PAUSA_", 166f, 75f, Oscuro);
        Nueva("Continuar", 178f, 94f, Cerrar);
        Nueva("Controles", 178f, 112f, () => Mostrar(Pantalla.Controles));
        Nueva("Opciones", 178f, 130f, () => Mostrar(Pantalla.Opciones));
        Nueva("Volver al menú", 178f, 148f, () => Mostrar(Pantalla.Confirmar, 1));
    }

    // La pausa de los minijuegos: los controles a la vista nada más pausar
    // (sin submenú), con los puntos y el récord arriba, y debajo Continuar,
    // Opciones y Volver al menú.
    private void MontarPrincipalMinijuego()
    {
        Panel(65f, 56f, 350f, 156f);
        bordeDerecho = 415f;
        Sprite dibujo = TiraActual(out string nombre);
        Texto(Idioma.T("> PAUSA:") + " " + Idioma.T(nombre).ToUpper() + "_", 71f, 61f, Oscuro);
        Text marcador = Texto(Idioma.T("Puntos:") + " " + Minijuegos.Puntos + "   " + Idioma.T("Récord:") + " "
                              + Minijuegos.Record(Minijuegos.Actual), 409f, 61f, Gris);
        marcador.alignment = TextAnchor.UpperRight;
        marcador.rectTransform.pivot = new Vector2(1f, 1f);
        Colocar(marcador.rectTransform, 409f, 61f);
        Caja(71f, 75f, 338f, 1f, Hex(0x2a3a30), contenido);   // Rayita de separación.
        Image tira = Caja(75f, 82f, 330f, 58f, Color.white, contenido);
        tira.sprite = Idioma.Dibujo(dibujo);   // En el idioma elegido.
        Caja(71f, 146f, 338f, 1f, Hex(0x2a3a30), contenido);
        Nueva("Continuar", 83f, 156f, Cerrar);
        Nueva("Opciones", 83f, 174f, () => Mostrar(Pantalla.Opciones));
        Nueva("Volver al menú", 83f, 192f, () => Mostrar(Pantalla.Confirmar, 1));
    }

    // La tira de controles de este mundo y su nombre. Los minijuegos que
    // cambian los controles tienen su propia tira (en Resources/Controles):
    // las oleadas (con la voltereta), Pesca y Burbujas.
    private Sprite TiraActual(out string nombre)
    {
        nombre = Progreso.Nombres[mundo];
        Sprite dibujo = tiras[mundo];
        string propia = null;
        if (Minijuegos.Modo("Pesca")) { propia = "pesca"; }
        else if (Minijuegos.Modo("Burbujas")) { propia = "burbujas"; }
        if (EnMinijuego) nombre = Minijuegos.Lista[Minijuegos.Actual].nombre;   // Fisher, Bubbles...
        else if (Minijuegos.En(5)) { propia = "oleadas"; }
        if (propia != null)
        {
            Sprite s = Resources.Load<Sprite>("Controles/Pausa_" + propia);
            if (s != null) dibujo = s;
        }
        return dibujo;
    }

    // Solo los controles del mundo en el que estás: así no hay spoilers.
    private void MontarControles()
    {
        Panel(65f, 80f, 350f, 100f);
        bordeDerecho = 415f;
        Sprite dibujo = TiraActual(out string nombre);
        Texto(Idioma.T("> CONTROLES:") + " " + Idioma.T(nombre).ToUpper() + "_", 71f, 85f, Oscuro);
        Image tira = Caja(75f, 100f, 330f, 58f, Color.white, contenido);
        tira.sprite = Idioma.Dibujo(dibujo);   // En el idioma elegido.
        Nueva("Volver", 365f, 162f, () => Mostrar(Pantalla.Principal, 1));
    }

    private void MontarOpciones()
    {
        Panel(140f, 74f, 200f, 116f);
        bordeDerecho = 340f;
        Texto("> OPCIONES_", 146f, 79f, Oscuro);
        System.Action<int> redibujar = i => { if (Activa && pantalla == Pantalla.Opciones) Mostrar(Pantalla.Opciones, i); };
        Volumen("Música", ClaveMusica, 158f, 96f, 250f, redibujar);
        Volumen("Efectos", ClaveEfectos, 158f, 112f, 250f, redibujar);
        Silenciar(158f, 128f, 314f, redibujar);
        PantallaCompleta(158f, 144f, 318f, redibujar);
        Nueva("Volver", 158f, 168f, () => Mostrar(Pantalla.Principal, LineaOpciones));
    }

    private void MontarConfirmar()
    {
        Panel(130f, 90f, 220f, 76f);
        bordeDerecho = 350f;
        Texto("> ¿VOLVER AL MENÚ?_", 136f, 95f, Oscuro);
        if (EnMinijuego)
        {
            // En los minijuegos se acaba la partida (el récord sí se guarda).
            Texto("Se acaba la partida,", 142f, 112f, Gris);
            Texto("pero se guarda el récord.", 142f, 123f, Gris);
        }
        else
        {
            Texto("Empezarás este mundo", 142f, 112f, Gris);
            Texto("desde el principio.", 142f, 123f, Gris);
        }
        Nueva("Sí", 160f, 144f, IrAlMenu);
        Nueva("No", 240f, 144f, () => Mostrar(Pantalla.Principal, LineaVolver));
    }

    // Escape: en el menú de la pausa la cierra; en lo demás, vuelve atrás.
    protected override void Volver()
    {
        switch (pantalla)
        {
            case Pantalla.Principal: Cerrar(); break;
            case Pantalla.Controles: Mostrar(Pantalla.Principal, 1); break;
            case Pantalla.Opciones: Mostrar(Pantalla.Principal, LineaOpciones); break;
            case Pantalla.Confirmar: Mostrar(Pantalla.Principal, LineaVolver); break;
        }
    }
}
