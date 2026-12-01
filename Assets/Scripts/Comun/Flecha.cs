using UnityEngine;      // MonoBehaviour, Time, Vector2...
using UnityEngine.UI;   // Image

// Hace que la flecha amarilla parpadee y dé saltitos, para que
// el jugador entienda que tiene que pulsar ahí.

[RequireComponent(typeof(Image))]
public class Flecha : MonoBehaviour
{
    // [SerializeField] permite cambiar una variable privada desde el Inspector.
    // [Tooltip] es la ayuda que sale al pasar el ratón por encima.
    [Tooltip("Segundos que tarda en cambiar de posición y de brillo.")]
    [SerializeField] private float ritmo = 0.35f;

    [Tooltip("Cuánto se mueve en cada saltito, en píxeles del dibujo.")]
    [SerializeField] private Vector2 salto = new Vector2(0f, 2f);

    private Image imagen;               // El dibujo de la flecha.
    private RectTransform rect;         // Su posición dentro de la interfaz.
    private Vector2 posicionInicial;    // Dónde estaba colocada al principio.
    private float contador;             // Segundos desde que apareció.

    private void Awake()
    {
        imagen = GetComponent<Image>();
        rect = GetComponent<RectTransform>();
        posicionInicial = rect.anchoredPosition;
    }

    // OnEnable se ejecuta cada vez que el objeto se activa.
    // Así la flecha empieza siempre visible y en su sitio.
    private void OnEnable()
    {
        contador = 0f;
        Colocar(false);
    }

    private void Update()
    {
        // Time.deltaTime son los segundos desde el fotograma anterior. Al sumarlo
        // medimos el tiempo real, vaya rápido o lento el ordenador.
        contador += Time.deltaTime;

        // Dividimos el tiempo en trozos de "ritmo" segundos y miramos si el trozo
        // es par o impar. El % da el resto de dividir: 0 es par y 1 es impar.
        bool arriba = (int)(contador / ritmo) % 2 == 1;
        Colocar(arriba);
    }

    // Pone la flecha en una de sus dos posiciones.
    private void Colocar(bool arriba)
    {
        // "condición ? a : b" significa: si se cumple usa "a", y si no usa "b".
        rect.anchoredPosition = arriba ? posicionInicial + salto : posicionInicial;

        // El cuarto número es la transparencia: 1 se ve del todo y 0 es invisible.
        imagen.color = new Color(1f, 1f, 1f, arriba ? 0.55f : 1f);
    }
}
