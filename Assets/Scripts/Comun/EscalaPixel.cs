using UnityEngine;      // Cosas básicas de Unity: MonoBehaviour, Screen, Mathf...
using UnityEngine.UI;   // Cosas de interfaz: CanvasScaler

// Este script hace que nuestro dibujo de 480 x 270 se amplíe por un número
// ENTERO (x1, x2, x3...). Si lo ampliáramos por 1,5, unos píxeles saldrían
// más gordos que otros y el pixel art se vería deformado.

// Obliga a que el objeto tenga un CanvasScaler. Si no lo tiene, Unity lo añade.
[RequireComponent(typeof(CanvasScaler))]
public class EscalaPixel : MonoBehaviour
{
    // "const" es un valor que nunca cambia. Es el tamaño de nuestro dibujo.
    private const float AnchoBase = 480f;
    private const float AltoBase = 270f;

    // El componente de Unity que amplía o reduce toda la interfaz.
    private CanvasScaler escalador;

    // Último tamaño de pantalla que vimos, para saber si ha cambiado.
    private int ultimoAncho;
    private int ultimoAlto;

    // Awake se ejecuta una vez, al crearse el objeto y antes que Start.
    private void Awake()
    {
        // Guardamos el componente para no tener que buscarlo continuamente.
        escalador = GetComponent<CanvasScaler>();
        Ajustar();
    }

    // Update se ejecuta en cada fotograma.
    private void Update()
    {
        // Solo recalculamos si la ventana ha cambiado de tamaño.
        if (Screen.width != ultimoAncho || Screen.height != ultimoAlto)
        {
            Ajustar();
        }
    }

    // Calcula cuánto hay que ampliar el dibujo y lo aplica.
    private void Ajustar()
    {
        // Apuntamos el tamaño actual para compararlo en el próximo fotograma.
        ultimoAncho = Screen.width;
        ultimoAlto = Screen.height;

        // Cuántas veces cabe el dibujo a lo ancho y a lo alto.
        // Nos quedamos con la menor (Min) para que no se salga por ningún lado.
        float escala = Mathf.Min(ultimoAncho / AnchoBase, ultimoAlto / AltoBase);

        // Si cabe al menos una vez, quitamos los decimales (Floor): 2,7 pasa a ser 2.
        // En pantallas más pequeñas que 480 x 270 dejamos los decimales,
        // porque si no el dibujo no cabría.
        if (escala >= 1f)
        {
            escala = Mathf.Floor(escala);
        }

        // Evita una escala de 0, por ejemplo con la ventana minimizada.
        escalador.scaleFactor = Mathf.Max(escala, 0.1f);
    }
}
