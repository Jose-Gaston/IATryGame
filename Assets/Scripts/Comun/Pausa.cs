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

        boton = CrearBoton(461f, 5f);
        CrearContenido();

        SceneManager.sceneLoaded += AlCargar;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= AlCargar;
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
    }

    private void Update()
    {
        // ¿Ya ha levantado el dedo (o soltado el ratón)?
        if (esperandoSoltar && !Input.GetMouseButton(0) && Input.touchCount == 0)
        {
            esperandoSoltar = false;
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
            else if (TocaBoton())
            {
                esperandoSoltar = true;
                Abrir();
            }
            return;
        }

        // Con la pausa abierta: P o el botón la cierran; lo demás mueve el menú.
        if (Input.GetKeyDown(KeyCode.P) || TocaBoton())
        {
            Cerrar();
            return;
        }
        ManejarEntrada();
    }

    // ¿Acaba de tocar el botón algún dedo (o el ratón)? El hueco que se puede
    // tocar es más grande que el dibujo, para que sea fácil acertar con el dedo.
    private bool TocaBoton()
    {
        if (Input.touchCount > 0)
        {
            foreach (Touch t in Input.touches)
            {
                if (t.phase == TouchPhase.Began && EnBoton(t.position))
                {
                    return true;
                }
            }
            return false;
        }
        return Input.GetMouseButtonDown(0) && EnBoton(Input.mousePosition);
    }

    private bool EnBoton(Vector2 pantalla)
    {
        Vector2 p = EnDibujo(pantalla);
        return p.x >= 450f && p.y <= 26f;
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

    private void MontarPrincipal()
    {
        Panel(160f, 70f, 160f, 104f);
        bordeDerecho = 320f;
        Texto("> PAUSA_", 166f, 75f, Oscuro);
        Nueva("Continuar", 178f, 94f, Cerrar);
        Nueva("Controles", 178f, 112f, () => Mostrar(Pantalla.Controles));
        Nueva("Opciones", 178f, 130f, () => Mostrar(Pantalla.Opciones));
        Nueva("Volver al menú", 178f, 148f, () => Mostrar(Pantalla.Confirmar, 1));
    }

    // Solo los controles del mundo en el que estás: así no hay spoilers.
    private void MontarControles()
    {
        Panel(65f, 80f, 350f, 100f);
        bordeDerecho = 415f;
        Texto(Idioma.T("> CONTROLES:") + " " + Idioma.T(Progreso.Nombres[mundo]).ToUpper() + "_", 71f, 85f, Oscuro);
        Image tira = Caja(75f, 100f, 330f, 58f, Color.white, contenido);
        tira.sprite = Idioma.Dibujo(tiras[mundo]);   // En el idioma elegido.
        Nueva("Volver", 365f, 162f, () => Mostrar(Pantalla.Principal, 1));
    }

    private void MontarOpciones()
    {
        Panel(140f, 78f, 200f, 100f);
        bordeDerecho = 340f;
        Texto("> OPCIONES_", 146f, 83f, Oscuro);
        System.Action<int> redibujar = i => { if (Activa && pantalla == Pantalla.Opciones) Mostrar(Pantalla.Opciones, i); };
        Volumen("Música", ClaveMusica, 158f, 100f, 250f, redibujar);
        Volumen("Efectos", ClaveEfectos, 158f, 116f, 250f, redibujar);
        PantallaCompleta(158f, 132f, 318f, redibujar);
        Nueva("Volver", 158f, 156f, () => Mostrar(Pantalla.Principal, 2));
    }

    private void MontarConfirmar()
    {
        Panel(130f, 90f, 220f, 76f);
        bordeDerecho = 350f;
        Texto("> ¿VOLVER AL MENÚ?_", 136f, 95f, Oscuro);
        Texto("Empezarás este mundo", 142f, 112f, Gris);
        Texto("desde el principio.", 142f, 123f, Gris);
        Nueva("Sí", 160f, 144f, IrAlMenu);
        Nueva("No", 240f, 144f, () => Mostrar(Pantalla.Principal, 3));
    }

    // Escape: en el menú de la pausa la cierra; en lo demás, vuelve atrás.
    protected override void Volver()
    {
        switch (pantalla)
        {
            case Pantalla.Principal: Cerrar(); break;
            case Pantalla.Controles: Mostrar(Pantalla.Principal, 1); break;
            case Pantalla.Opciones: Mostrar(Pantalla.Principal, 2); break;
            case Pantalla.Confirmar: Mostrar(Pantalla.Principal, 3); break;
        }
    }
}
