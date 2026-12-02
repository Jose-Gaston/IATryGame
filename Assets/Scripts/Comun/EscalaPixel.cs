using UnityEngine;      // Cosas básicas de Unity: MonoBehaviour, Screen, Mathf...
using UnityEngine.UI;   // Cosas de interfaz: CanvasScaler

// Este script amplía la interfaz para que nuestro dibujo de 480 x 270 se vea
// lo más grande posible. Cuánto hay que ampliar lo decide Escala.cs.
// En PC es un número ENTERO (x1, x2, x3...): si fuera 1,5, unos píxeles saldrían
// más gordos que otros y el pixel art se vería deformado.

// Obliga a que el objeto tenga un CanvasScaler. Si no lo tiene, Unity lo añade.
[RequireComponent(typeof(CanvasScaler))]
public class EscalaPixel : MonoBehaviour
{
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

        escalador.scaleFactor = Escala.Calcular();
    }
}
