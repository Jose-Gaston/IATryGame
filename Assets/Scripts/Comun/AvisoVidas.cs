using System.Collections;              // IEnumerator, para las corrutinas
using UnityEngine;                     // Lo básico de Unity
using UnityEngine.SceneManagement;     // Para cargar la escena después del aviso
using UnityEngine.UI;                  // Image

// Lo que se ve de las vidas:
//   - Los corazones, arriba a la izquierda, en todos los mundos. Debajo,
//     unos puntitos: los golpes que aguanta todavía la vida que gastas.
//     Al lado, las monedas en Rebote, Muro y Enjambre (Salto y Reino ya
//     tienen su propio contador).
//   - Los avisos (fallar un reto, volver al menú): el juego se congela,
//     sale un terminal verde un momento y se carga la escena que toque.
//   - La pregunta al quedarte sin vidas: seguir desde el minijuego o
//     empezar de 0.
// Va en el molde "Pausa" (carpeta Resources), así que existe en todo el
// juego sin ponerlo en ninguna escena. Hereda de Terminal para usar sus
// ayudas de dibujo (textos, rectángulos y paneles).

public class AvisoVidas : Terminal
{
    [Header("Dibujos")]
    [SerializeField] private Sprite corazon;
    [SerializeField] private Sprite corazonVacio;
    [Tooltip("La moneda, para el contador de los mundos que no tienen uno propio.")]
    [SerializeField] private Sprite iconoMoneda;

    [Tooltip("Segundos que se queda el aviso antes de cargar la escena.")]
    [SerializeField] private float duracion = 2f;

    // El aviso que hay ahora en el juego (solo hay uno). Vidas lo usa.
    public static AvisoVidas Actual { get; private set; }


    private RectTransform corazones;   // Donde van los dibujos de los corazones.
    private bool preguntando;          // ¿Está la pregunta en pantalla?

    private void Awake()
    {
        Actual = this;

        corazones = new GameObject("Corazones", typeof(RectTransform)).GetComponent<RectTransform>();
        corazones.SetParent(lienzo, false);
        corazones.anchorMin = Vector2.zero;
        corazones.anchorMax = Vector2.one;
        corazones.offsetMin = corazones.offsetMax = Vector2.zero;
        corazones.SetAsFirstSibling();   // Por debajo de la pausa.

        CrearContenido();
        Vidas.Cambio += Dibujar;
        Progreso.CambioMonedas += Dibujar;
        Minijuegos.Cambio += Dibujar;
        Dibujar();
    }

    private void OnDestroy()
    {
        Vidas.Cambio -= Dibujar;
        Progreso.CambioMonedas -= Dibujar;
        Minijuegos.Cambio -= Dibujar;
    }

    // Para que un mundo pida redibujar (por ejemplo al poner su propio marcador).
    public static void Redibujar()
    {
        if (Actual != null)
        {
            Actual.Dibujar();
        }
    }

    // Vuelve a pintar los corazones: llenos los que te quedan, vacíos los demás.
    private void Dibujar()
    {
        for (int i = corazones.childCount - 1; i >= 0; i--)
        {
            Destroy(corazones.GetChild(i).gameObject);
        }
        if (!Vidas.EnJuego)
        {
            return;   // En el menú, la intro o el final no hay corazones.
        }
        // En el modo minijuegos no hay corazones (al primer fallo se acaba):
        // en su sitio van los puntos, la ronda y el récord.
        float finCorazones = 8f + Vidas.Maximas * 9f;
        if (Minijuegos.Activo && Minijuegos.MarcadorPropio)
        {
            return;   // Reino por oleadas pinta sus corazones y sus puntos.
        }
        if (Minijuegos.Activo)
        {
            Text marcador = Texto(Idioma.T("Puntos:") + " " + Minijuegos.Puntos + "  " + Idioma.T("Ronda") + " " + (Minijuegos.Ronda + 1)
                                  + "  " + Idioma.T("Récord:") + " " + Minijuegos.Record(Minijuegos.Actual), 8f, 4f, Verde);
            marcador.transform.SetParent(corazones, true);
            Shadow s = marcador.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, 0.6f);
            s.effectDistance = new Vector2(1f, -1f);
            finCorazones = 8f + Mathf.Ceil(marcador.preferredWidth);
        }
        for (int i = 0; i < Vidas.Maximas && !Minijuegos.Activo; i++)
        {
            Image c = Caja(8f + i * 9f, 6f, 7f, 6f, Color.white, corazones);
            c.sprite = i < Vidas.Quedan ? corazon : corazonVacio;

            // El corazón que estás gastando (el último lleno) se va rompiendo
            // a trozos: 5 trozos en fácil, 3 en medio (uno por golpe). Encima
            // del vacío pintamos solo la parte que queda sana.
            if (i == Vidas.Quedan - 1 && Vidas.GolpesPorVida > 1 && Vidas.Golpes < Vidas.GolpesPorVida)
            {
                c.sprite = corazonVacio;
                Image sano = Caja(8f + i * 9f, 6f, 7f, 6f, Color.white, corazones);
                sano.sprite = corazon;
                // "Filled" recorta el dibujo: con Horizontal se ve solo una parte
                // de izquierda a derecha. Redondeamos a columnas enteras de
                // píxel (el corazón mide 7) para que no salgan medios píxeles.
                sano.type = Image.Type.Filled;
                sano.fillMethod = Image.FillMethod.Horizontal;
                int columnas = Mathf.Max(1, Mathf.RoundToInt(7f * Vidas.Golpes / Vidas.GolpesPorVida));
                sano.fillAmount = columnas / 7f;
            }
        }

        // Las monedas, a la derecha de los corazones. En los mundos que no
        // las cuentan ellos mismos: Rebote, Muro, Enjambre, Laberinto y el jefe
        // (con sus retos). Salto y Reino ya tienen su propio contador.
        int mundo = Progreso.MundoDe(SceneManager.GetActiveScene().name);
        if (iconoMoneda != null && (mundo >= 0 && mundo <= 3 || mundo == 6) && (Reto.Mundo == 0 || Reto.Mundo <= 4) && Progreso.DaMonedas)
        {
            float x = finCorazones + 6f;
            Image icono = Caja(x, 5f, 6f, 8f, Color.white, corazones);
            icono.sprite = iconoMoneda;
            // Texto lo mete en "contenido"; lo pasamos a los corazones para
            // que no se borre al salir un aviso.
            Text cuenta = Texto("x" + Progreso.Monedas, x + 9f, 4f, Hex(0xf2c14e));
            cuenta.transform.SetParent(corazones, true);
            Shadow sombra = cuenta.gameObject.AddComponent<Shadow>();
            sombra.effectColor = new Color(0f, 0f, 0f, 0.6f);
            sombra.effectDistance = new Vector2(1f, -1f);
        }
    }

    // Con la pregunta en pantalla, se elige con teclado, ratón o dedo
    // (Terminal se encarga de todo eso).
    private void Update()
    {
        if (preguntando)
        {
            ManejarEntrada();
        }
    }

    // ------------------------------------------------------------------
    // El aviso
    // ------------------------------------------------------------------

    public void Mostrar(string titulo, string texto, string escena)
    {
        StartCoroutine(Aviso(titulo, texto, escena));
    }

    private IEnumerator Aviso(string titulo, string texto, string escena)
    {
        // Todo quieto mientras se lee.
        Time.timeScale = 0f;
        contenido.SetAsLastSibling();   // Por encima de todo, también de la pausa.

        Caja(0f, 0f, 480f, 270f, new Color(10f / 255f, 8f / 255f, 24f / 255f, 0.7f), contenido);
        Panel(140f, 108f, 200f, 46f);
        Texto(titulo, 146f, 113f, Verde);
        Texto(texto, 152f, 131f, Gris);

        // "Realtime": cuenta segundos de verdad aunque el tiempo del juego esté parado.
        yield return new WaitForSecondsRealtime(duracion);

        Limpiar();
        Time.timeScale = 1f;
        SceneManager.LoadScene(escena);
    }

    // ------------------------------------------------------------------
    // La pregunta
    // ------------------------------------------------------------------

    // Congela el juego y pregunta entre dos opciones. Al elegir una, se
    // descongela y se hace lo que toque.
    public void Preguntar(string titulo, string texto, string opcionA, System.Action hacerA, string opcionB, System.Action hacerB)
    {
        Time.timeScale = 0f;
        contenido.SetAsLastSibling();
        Limpiar();

        Caja(0f, 0f, 480f, 270f, new Color(10f / 255f, 8f / 255f, 24f / 255f, 0.7f), contenido);
        Panel(130f, 96f, 220f, 78f);
        bordeDerecho = 350f;
        Texto(titulo, 136f, 101f, Verde);
        Texto(texto, 142f, 118f, Gris);
        Nueva(opcionA, 151f, 140f, () => Responder(hacerA));
        Nueva(opcionB, 151f, 154f, () => Responder(hacerB));
        CrearOpciones(0);
        preguntando = true;
    }

    // Un aviso con una sola opción y dos líneas de texto (el final del infierno).
    public void Final(string titulo, string linea1, string linea2, string opcion, System.Action hacer)
    {
        Time.timeScale = 0f;
        contenido.SetAsLastSibling();
        Limpiar();

        Caja(0f, 0f, 480f, 270f, new Color(10f / 255f, 8f / 255f, 24f / 255f, 0.7f), contenido);
        Panel(130f, 96f, 220f, 78f);
        bordeDerecho = 350f;
        Texto(titulo, 136f, 101f, Verde);
        Texto(linea1, 142f, 116f, Gris);
        Texto(linea2, 142f, 128f, Hex(0xf2c14e));
        Nueva(opcion, 151f, 150f, () => Responder(hacer));
        CrearOpciones(0);
        preguntando = true;
    }

    private void Responder(System.Action hacer)
    {
        preguntando = false;
        Limpiar();
        Time.timeScale = 1f;
        hacer();
    }

    // Aquí no se puede volver atrás: Escape no hace nada.
    protected override void Volver()
    {
    }
}
