using System;                       // [Serializable] y Array
using System.Collections;           // IEnumerator, necesario para las corrutinas
using UnityEngine;                  // Lo básico de Unity
using UnityEngine.SceneManagement;  // Para cambiar de escena
using UnityEngine.UI;               // Text, Button, Image

// Controla toda la intro. En vez de tener un script por escena, la intro es
// una LISTA DE PASOS que se rellena en el Inspector. Hay cuatro tipos:
//   - Con texto: el protagonista habla y se avanza pulsando en cualquier sitio.
//   - Con botón: una flecha señala un botón y el jugador tiene que pulsarlo.
//   - Que avanza solo: enseña unas pantallas unos segundos y sigue.
//   - Del virus: escribe en verde, sin caja, y sigue solo.
// La X de arriba a la izquierda permite saltar la intro en cualquier momento.

public class ControlIntro : MonoBehaviour
{
    // [Serializable] permite que esta clase se vea y se rellene en el Inspector.
    // Es la "ficha" de cada paso de la intro.
    [Serializable]
    private class Paso
    {
        [Tooltip("Solo sirve para reconocer el paso en la lista.")]
        public string nombre;

        [Tooltip("Qué pantallas se ven en este paso. Las demás se ocultan.")]
        public GameObject[] pantallas;

        [Tooltip("Segundos de espera antes de que empiece.")]
        public float espera;

        // [TextArea] da una caja grande para escribir.
        [Tooltip("Lo que dice el protagonista. Vacío si el paso es de botón.")]
        [TextArea(2, 4)]
        public string texto;

        [Tooltip("Botón que hay que pulsar. Vacío si el paso es de texto.")]
        public Button boton;

        [Tooltip("Flecha que señala el botón.")]
        public GameObject flecha;

        // Un "bool" solo puede valer dos cosas: true (sí) o false (no).
        // En el Inspector se ve como una casilla para marcar.
        [Tooltip("Si se marca, pasa solo al siguiente cuando acaba la espera.")]
        public bool avanzaSolo;

        [Tooltip("Si se rellena, el texto lo escribe el virus aquí en vez de en el diálogo.")]
        public Text textoVirus;
    }

    // Un "enum" es una lista de opciones con nombre. Sirve para saber
    // qué está pasando ahora mismo en la intro.
    private enum Estado
    {
        Esperando,          // Pequeña pausa antes de empezar el paso.
        Escribiendo,        // El texto está saliendo letra a letra.
        EsperandoAvanzar,   // El texto ha salido entero y esperamos al jugador.
        EsperandoBoton,     // Esperamos a que pulse el botón de este paso.
        Terminada           // La intro ha acabado: ya no hacemos caso a nada.
    }

    // [Header] pone un título en el Inspector para tenerlo ordenado.
    [Header("Guion")]
    // Los corchetes vacíos significan que es una lista: hay varios pasos.
    [SerializeField] private Paso[] pasos;

    [Tooltip("Todas las pantallas de la intro, para poder ocultarlas.")]
    [SerializeField] private GameObject[] todasLasPantallas;

    [Header("Diálogo")]
    [Tooltip("Cuántas letras aparecen por segundo.")]
    [SerializeField] private float letrasPorSegundo = 20f;
    [SerializeField] private GameObject cajaDialogo;
    [SerializeField] private Text textoDialogo;
    [SerializeField] private GameObject flechaDialogo;
    [SerializeField] private Button zonaAvanzar;    // Botón invisible que ocupa la pantalla.

    [Header("Virus")]
    [Tooltip("Cuántas letras escribe por segundo. Más lento que el protagonista: da más miedo.")]
    [SerializeField] private float letrasVirusPorSegundo = 9f;

    [Tooltip("Segundos que se queda su mensaje en pantalla.")]
    [SerializeField] private float pausaVirus = 3f;

    [Header("Saltar la intro")]
    [SerializeField] private Button botonSaltar;    // La X.
    [SerializeField] private GameObject panelSaltar;
    [SerializeField] private Button botonSi;
    [SerializeField] private Button botonNo;

    [Header("Final")]
    [Tooltip("Escena que se carga al acabar la intro o al saltarla.")]
    [SerializeField] private string escenaSiguiente = "01_Rebote";

    private Estado estado;      // Qué está pasando ahora.
    private int pasoActual;     // Por qué paso vamos. Las listas empiezan en 0.

    // Awake: preparamos los botones. AddListener significa
    // "cuando pulsen este botón, ejecuta esta función".
    private void Awake()
    {
        // Las frases de los pasos, al idioma elegido.
        foreach (Paso p in pasos)
        {
            p.texto = Idioma.T(p.texto);
        }
        zonaAvanzar.onClick.AddListener(Avanzar);
        botonSaltar.onClick.AddListener(AbrirPanelSaltar);
        botonSi.onClick.AddListener(SaltarIntro);
        botonNo.onClick.AddListener(CerrarPanelSaltar);

        // "foreach" repite lo mismo con cada elemento de una lista.
        foreach (Paso paso in pasos)
        {
            // "!=" significa "distinto de" y "null" significa "nada".
            // O sea: si este paso tiene botón...
            if (paso.boton != null)
            {
                paso.boton.onClick.AddListener(PulsarBoton);
                paso.boton.interactable = false;    // Aún no se puede pulsar.
            }

            if (paso.flecha != null)
            {
                paso.flecha.SetActive(false);
            }
        }
    }

    // Start: se ejecuta una vez, justo antes del primer fotograma.
    private void Start()
    {
        panelSaltar.SetActive(false);
        EmpezarPaso(0);
    }

    // Update: cada fotograma miramos el teclado.
    private void Update()
    {
        // "return" sale de la función: si ha terminado, no hacemos nada más.
        if (estado == Estado.Terminada)
        {
            return;
        }

        // Escape abre la pregunta o la cierra si ya estaba abierta.
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (panelSaltar.activeSelf)
            {
                CerrarPanelSaltar();
            }
            else
            {
                AbrirPanelSaltar();
            }

            return;
        }

        // El símbolo || significa "o": vale cualquiera de las dos teclas.
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
        {
            if (estado == Estado.EsperandoBoton)
            {
                PulsarBoton();
            }
            else
            {
                Avanzar();
            }
        }
    }

    // ------------------------------------------------------------------ Pasos

    // Empieza el paso con ese número.
    private void EmpezarPaso(int numero)
    {
        // Si ya no quedan pasos, la intro ha terminado.
        if (numero >= pasos.Length)
        {
            Terminar();
            return;
        }

        pasoActual = numero;
        estado = Estado.Esperando;
        cajaDialogo.SetActive(false);
        MostrarPantallas(pasos[numero]);

        // Sonido de los pasos clave (por su nombre en la lista): con los ojos
        // rojos se apaga la música, y el PC se rompe y salta la chispa con un chispazo.
        string paso = pasos[numero].nombre;
        if (paso.StartsWith("6 Ojos rojos"))
        {
            Sonido.Parar();
        }
        else if (paso.StartsWith("6 Empieza a romperse") || paso.StartsWith("8 Chispa"))
        {
            Sonido.Efecto("Chispazo");
        }

        // Una corrutina es una función que puede esperar sin congelar el juego.
        // Si hubiera otra en marcha, la paramos para que no se mezclen.
        StopAllCoroutines();
        StartCoroutine(HacerPaso(pasos[numero]));
    }

    // Oculta todas las pantallas y enseña solo las de este paso.
    private void MostrarPantallas(Paso paso)
    {
        foreach (GameObject pantalla in todasLasPantallas)
        {
            // Array.IndexOf busca en la lista y devuelve -1 si no lo encuentra.
            bool seVe = Array.IndexOf(paso.pantallas, pantalla) >= 0;
            pantalla.SetActive(seVe);
        }
    }

    // Hace la espera del paso y después muestra su texto o su botón.
    private IEnumerator HacerPaso(Paso paso)
    {
        if (paso.espera > 0f)
        {
            // Espera esos segundos y luego sigue por aquí.
            yield return new WaitForSeconds(paso.espera);
        }

        if (paso.textoVirus != null)
        {
            // Esperamos a que el virus acabe de escribir y pasamos al siguiente.
            yield return EscribirVirus(paso);
            EmpezarPaso(pasoActual + 1);
        }
        else if (paso.avanzaSolo)
        {
            // Ya ha pasado el tiempo: vamos al siguiente sin esperar al jugador.
            // Mientras tanto el estado era "Esperando", así que pulsar no hacía nada.
            EmpezarPaso(pasoActual + 1);
        }
        else if (paso.boton != null)
        {
            PrepararBoton(paso);
        }
        else
        {
            // Esperamos a que la corrutina de escribir termine del todo.
            yield return Escribir(paso.texto);
        }
    }

    // ---------------------------------------------------------------- Diálogo

    // Escribe una frase poco a poco, letra a letra.
    private IEnumerator Escribir(string frase)
    {
        estado = Estado.Escribiendo;
        textoDialogo.text = "";
        flechaDialogo.SetActive(false);
        cajaDialogo.SetActive(true);

        float letras = 0f;  // Cuántas letras deberían verse ya.

        // Mientras queden letras por mostrar, seguimos.
        while (letras < frase.Length)
        {
            letras += letrasPorSegundo * Time.deltaTime;

            // Pasamos a número entero y evitamos pasarnos del final de la frase.
            int visibles = Mathf.Min((int)letras, frase.Length);

            // Substring(0, n) coge las n primeras letras.
            textoDialogo.text = frase.Substring(0, visibles);

            // "yield return null" espera hasta el siguiente fotograma.
            yield return null;
        }

        TerminarFrase();
    }

    // El virus escribe letra a letra, con un cursor detrás como en un terminal.
    // El estado sigue siendo "Esperando", así que no se puede adelantar.
    private IEnumerator EscribirVirus(Paso paso)
    {
        float letras = 0f;

        while (letras < paso.texto.Length)
        {
            letras += letrasVirusPorSegundo * Time.deltaTime;
            int visibles = Mathf.Min((int)letras, paso.texto.Length);

            // El + junta dos textos: las letras que tocan y el cursor.
            paso.textoVirus.text = paso.texto.Substring(0, visibles) + "_";
            yield return null;
        }

        yield return new WaitForSeconds(pausaVirus);
        paso.textoVirus.text = "";
    }

    // Muestra la frase entera y enseña la flecha.
    private void TerminarFrase()
    {
        textoDialogo.text = pasos[pasoActual].texto;
        estado = Estado.EsperandoAvanzar;
        flechaDialogo.SetActive(true);
    }

    // El jugador ha pulsado la pantalla, el espacio o Enter.
    private void Avanzar()
    {
        // Con la pregunta de saltar abierta no se puede avanzar por detrás.
        if (panelSaltar.activeSelf)
        {
            return;
        }

        if (estado == Estado.Escribiendo)
        {
            // Si la frase aún se escribía, la completamos de golpe.
            StopAllCoroutines();
            TerminarFrase();
        }
        else if (estado == Estado.EsperandoAvanzar)
        {
            EmpezarPaso(pasoActual + 1);
        }
    }

    // ---------------------------------------------------------------- Botones

    // Activa el botón de este paso y enseña su flecha.
    // El color más oscuro al pasar el cursor no está aquí: lo hace Unity solo,
    // con la opción "Color Tint" del componente Button.
    private void PrepararBoton(Paso paso)
    {
        estado = Estado.EsperandoBoton;
        paso.boton.interactable = true;

        if (paso.flecha != null)
        {
            paso.flecha.SetActive(true);
        }
    }

    // El jugador ha pulsado el botón de este paso.
    private void PulsarBoton()
    {
        // Solo vale si lo estábamos esperando y la pregunta está cerrada.
        if (estado != Estado.EsperandoBoton || panelSaltar.activeSelf)
        {
            return;
        }

        Paso paso = pasos[pasoActual];
        paso.boton.interactable = false;

        if (paso.flecha != null)
        {
            paso.flecha.SetActive(false);
        }

        EmpezarPaso(pasoActual + 1);
    }

    // ------------------------------------------------------------------ Final

    // No quedan pasos: empieza el primer juego. Rebote se abre con el mismo fondo
    // y la pala en el mismo sitio, y por eso no se nota el cambio de escena.
    private void Terminar()
    {
        estado = Estado.Terminada;
        StopAllCoroutines();
        SceneManager.LoadScene(escenaSiguiente);
    }

    // ----------------------------------------------------------------- Saltar

    // Muestra la pregunta "¿Quieres saltar la intro?".
    private void AbrirPanelSaltar()
    {
        // Si la intro ya ha terminado, no tiene sentido preguntar.
        if (estado == Estado.Terminada)
        {
            return;
        }

        panelSaltar.SetActive(true);

        // timeScale en 0 congela el tiempo: el texto y la flecha se detienen.
        Time.timeScale = 0f;
    }

    // Cierra la pregunta y sigue por donde íbamos.
    private void CerrarPanelSaltar()
    {
        panelSaltar.SetActive(false);
        Time.timeScale = 1f;
    }

    // El jugador ha dicho que sí: vamos directos al juego.
    private void SaltarIntro()
    {
        estado = Estado.Terminada;

        // Muy importante: si no lo devolvemos a 1, el juego empezaría congelado.
        Time.timeScale = 1f;
        SceneManager.LoadScene(escenaSiguiente);
    }

    // OnDestroy se ejecuta al cerrar la escena. Es una red de seguridad
    // para no dejar nunca el tiempo congelado.
    private void OnDestroy()
    {
        Time.timeScale = 1f;
    }
}
