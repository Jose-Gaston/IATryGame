using UnityEngine;  // Camera, Screen, Rect, Mathf...

// Hace con la cámara lo mismo que EscalaPixel con la interfaz: enseña 480 x 270
// ampliado y centrado. Como las dos usan Escala.cs, al pasar de la intro a un
// juego todo está en el mismo sitio y del mismo tamaño.

[RequireComponent(typeof(Camera))]
public class CamaraPixel : MonoBehaviour
{
    private Camera camara;
    private int ultimoAncho;    // Último tamaño de pantalla que vimos.
    private int ultimoAlto;

    private void Awake()
    {
        camara = GetComponent<Camera>();

        // Una cámara ortográfica no tiene perspectiva: ideal para 2D. Su tamaño es
        // LA MITAD del alto que enseña. Con 135 se ven 270 unidades, y como
        // 1 unidad es 1 píxel de dibujo, se ven justo nuestros 270 píxeles.
        camara.orthographic = true;
        camara.orthographicSize = Escala.AltoBase / 2f;
        Ajustar();
    }

    private void Update()
    {
        // Solo recalculamos si la ventana ha cambiado de tamaño.
        if (Screen.width != ultimoAncho || Screen.height != ultimoAlto)
        {
            Ajustar();
        }
    }

    // Calcula qué trozo de la pantalla ocupa la cámara.
    private void Ajustar()
    {
        ultimoAncho = Screen.width;
        ultimoAlto = Screen.height;

        float escala = Escala.Calcular();
        float ancho = Escala.AnchoBase * escala;
        float alto = Escala.AltoBase * escala;

        // pixelRect dice en qué parte de la pantalla se dibuja: posición x, posición y,
        // ancho y alto. Restar y dividir entre 2 sirve para centrarlo.
        camara.pixelRect = new Rect(
            Mathf.Floor((ultimoAncho - ancho) / 2f),
            Mathf.Floor((ultimoAlto - alto) / 2f),
            ancho,
            alto);
    }
}
