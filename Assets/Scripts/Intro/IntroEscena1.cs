using System.Collections;           // IEnumerator, necesario para las corrutinas
using UnityEngine;                  // Lo básico de Unity
using UnityEngine.SceneManagement;  // Para cambiar de escena
using UnityEngine.UI;               // Text, Button, Image

// Controla la primera escena de la intro:
//   1. El protagonista habla y el texto sale letra a letra.
//   2. Al acabar, la flecha amarilla avisa de que se puede continuar.
//   3. Después, la flecha señala el botón COMPRAR, que pulsa el jugador.
//   4. La pantalla se oscurece. (Aquí empezará la escena 2.)
// La X de arriba a la izquierda permite saltar la intro en cualquier momento.

public class IntroEscena1 : MonoBehaviour
{
    // Un "enum" es una lista de opciones con nombre. Sirve para saber
    // en qué momento de la escena estamos.
    private enum Paso
    {
        Escribiendo,        // El texto está saliendo letra a letra.
        EsperandoAvanzar,   // El texto ha salido entero y esperamos al jugador.
        EsperandoCompra,    // Esperamos a que pulse COMPRAR.
        Terminada           // La escena ha acabado: ya no hacemos caso a nada.
    }

    // [Header] pone un título en el Inspector para tenerlo ordenado.
    [Header("Textos")]
    // [TextArea] da una caja grande para escribir. Los corchetes vacíos de
    // "string[]" significan que es una lista: puede haber varias frases.
    [TextArea(2, 4)]
    [SerializeField] private string[] frases;

    [Tooltip("Cuántas letras aparecen por segundo.")]
    [SerializeField] private float letrasPorSegundo = 40f;

    [Header("Diálogo")]
    [SerializeField] private GameObject cajaDialogo;
    [SerializeField] private Text textoDialogo;
    [SerializeField] private Button zonaAvanzar;    // Botón invisible que ocupa la pantalla.

    [Header("Flechas")]
    [SerializeField] private GameObject flechaDialogo;
    [SerializeField] private GameObject flechaCompra;

    [Header("Tienda")]
    [SerializeField] private Button botonComprar;

    [Header("Saltar la intro")]
    [SerializeField] private Button botonSaltar;    // La X.
    [SerializeField] private GameObject panelSaltar;
    [SerializeField] private Button botonSi;
    [SerializeField] private Button botonNo;

    [Tooltip("Escena que se carga al saltar la intro.")]
    [SerializeField] private string escenaAlSaltar = "Principal";

    [Header("Final")]
    [SerializeField] private Image fundido;         // Imagen que tapa toda la pantalla.
    [SerializeField] private float segundosFundido = 0.8f;

    private Paso paso;          // Momento actual de la escena.
    private int fraseActual;    // Qué frase toca. Las listas empiezan a contar en 0.

    // Awake: preparamos los botones. AddListener significa
    // "cuando pulsen este botón, ejecuta esta función".
    private void Awake()
    {
        zonaAvanzar.onClick.AddListener(Avanzar);
        botonComprar.onClick.AddListener(Comprar);
        botonSaltar.onClick.AddListener(AbrirPanelSaltar);
        botonSi.onClick.AddListener(SaltarIntro);
        botonNo.onClick.AddListener(CerrarPanelSaltar);
    }

    // Start: se ejecuta una vez, justo antes del primer fotograma.
    private void Start()
    {
        // Dejamos todo como debe estar al empezar.
        panelSaltar.SetActive(false);
        flechaCompra.SetActive(false);
        botonComprar.interactable = false;  // Aún no se puede comprar.
        fundido.gameObject.SetActive(false);

        fraseActual = 0;
        MostrarFrase();
    }

    // Update: cada fotograma miramos el teclado.
    private void Update()
    {
        // "return" sale de la función: si ha terminado, no hacemos nada más.
        if (paso == Paso.Terminada)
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

        // Con la pregunta abierta, el resto de teclas no hacen nada.
        if (panelSaltar.activeSelf)
        {
            return;
        }

        // El símbolo || significa "o": vale cualquiera de las dos teclas.
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
        {
            if (paso == Paso.EsperandoCompra)
            {
                Comprar();
            }
            else
            {
                Avanzar();
            }
        }
    }

    // ---------------------------------------------------------------- Diálogo

    // Empieza a escribir la frase que toca.
    private void MostrarFrase()
    {
        paso = Paso.Escribiendo;
        cajaDialogo.SetActive(true);
        flechaDialogo.SetActive(false);

        // Una corrutina es una función que puede esperar sin congelar el juego.
        // Si hubiera otra en marcha, la paramos para que no escriban las dos.
        StopAllCoroutines();
        StartCoroutine(Escribir(frases[fraseActual]));
    }

    // Escribe una frase poco a poco, letra a letra.
    private IEnumerator Escribir(string frase)
    {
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

    // Muestra la frase entera y enseña la flecha.
    private void TerminarFrase()
    {
        textoDialogo.text = frases[fraseActual];
        paso = Paso.EsperandoAvanzar;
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

        // Si la frase aún se escribía, la completamos de golpe.
        if (paso == Paso.Escribiendo)
        {
            StopAllCoroutines();
            TerminarFrase();
            return;
        }

        // Si no estábamos esperando para avanzar, no hacemos nada.
        if (paso != Paso.EsperandoAvanzar)
        {
            return;
        }

        fraseActual++;  // "++" suma 1.

        // ¿Quedan frases? Length es cuántas hay en la lista.
        if (fraseActual < frases.Length)
        {
            MostrarFrase();
        }
        else
        {
            PrepararCompra();
        }
    }

    // ----------------------------------------------------------------- Compra

    // Quita el diálogo y señala el botón COMPRAR.
    private void PrepararCompra()
    {
        paso = Paso.EsperandoCompra;
        cajaDialogo.SetActive(false);
        flechaCompra.SetActive(true);
        botonComprar.interactable = true;
    }

    // El jugador compra el caballo: ¡acaba de dejar entrar al virus!
    private void Comprar()
    {
        // Con la pregunta de saltar abierta no se puede comprar por detrás.
        if (panelSaltar.activeSelf)
        {
            return;
        }

        if (paso != Paso.EsperandoCompra)
        {
            return;
        }

        paso = Paso.Terminada;
        botonComprar.interactable = false;
        flechaCompra.SetActive(false);
        StartCoroutine(Oscurecer());
    }

    // Oscurece la pantalla poco a poco.
    private IEnumerator Oscurecer()
    {
        fundido.gameObject.SetActive(true);
        Color color = fundido.color;
        float tiempo = 0f;

        while (tiempo < segundosFundido)
        {
            tiempo += Time.deltaTime;

            // Clamp01 mantiene el valor entre 0 (transparente) y 1 (opaco).
            color.a = Mathf.Clamp01(tiempo / segundosFundido);
            fundido.color = color;
            yield return null;
        }

        // Aquí empezará la escena 2 de la intro cuando la hagamos.
    }

    // ---------------------------------------------------------------- Saltar

    // Muestra la pregunta "¿Quieres saltar la intro?".
    private void AbrirPanelSaltar()
    {
        // Si la escena ya ha terminado, no tiene sentido preguntar.
        if (paso == Paso.Terminada)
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
        paso = Paso.Terminada;

        // Muy importante: si no lo devolvemos a 1, el juego empezaría congelado.
        Time.timeScale = 1f;
        SceneManager.LoadScene(escenaAlSaltar);
    }

    // OnDestroy se ejecuta al cerrar la escena. Es una red de seguridad
    // para no dejar nunca el tiempo congelado.
    private void OnDestroy()
    {
        Time.timeScale = 1f;
    }
}
