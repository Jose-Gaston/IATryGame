using UnityEngine;  // MonoBehaviour, Time, Mathf...

// Hace que algo de la interfaz suba y baje suavemente, como si flotara.
// Aquí no hay dibujos: el movimiento se calcula con matemáticas.

public class Flotar : MonoBehaviour
{
    [Tooltip("Cuántos píxeles sube y baja desde su sitio.")]
    [SerializeField] private float altura = 4f;

    [Tooltip("Cuántos segundos tarda en subir, bajar y volver a su sitio.")]
    [SerializeField] private float duracion = 2.4f;

    private RectTransform rect;         // Su posición dentro de la interfaz.
    private Vector2 posicionInicial;    // Dónde estaba colocado al principio.
    private float tiempo;               // Segundos que lleva flotando.

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        posicionInicial = rect.anchoredPosition;
    }

    // Al encenderse empieza desde su sitio.
    private void OnEnable()
    {
        tiempo = 0f;
        rect.anchoredPosition = posicionInicial;
    }

    private void Update()
    {
        tiempo += Time.deltaTime;

        // El seno (Sin) es una onda: 0, sube a 1, vuelve a 0, baja a -1 y otra vez 0.
        // Una vuelta completa mide 2 x PI, así que repartimos esa vuelta
        // entre los segundos que queremos que dure.
        float onda = Mathf.Sin(tiempo / duracion * 2f * Mathf.PI);

        // Round redondea a un número entero: así se mueve de píxel en píxel
        // y el dibujo no se ve borroso entre medias.
        float subida = Mathf.Round(onda * altura);

        rect.anchoredPosition = posicionInicial + new Vector2(0f, subida);
    }
}
