using UnityEngine;  // MonoBehaviour, Vector2, Mathf...

// Lleva algo de la interfaz de un sitio a otro con suavidad:
// arranca despacio, acelera y frena al llegar.

public class Deslizar : MonoBehaviour
{
    [Tooltip("Posición a la que tiene que llegar.")]
    [SerializeField] private Vector2 destino;

    [Tooltip("Segundos que tarda en llegar.")]
    [SerializeField] private float duracion = 1.4f;

    private RectTransform rect;     // Su posición en la interfaz.
    private Vector2 origen;         // Desde dónde sale.
    private float tiempo;           // Segundos que lleva moviéndose.

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        origen = rect.anchoredPosition;
    }

    private void OnEnable()
    {
        tiempo = 0f;
        rect.anchoredPosition = origen;
    }

    private void Update()
    {
        tiempo += Time.deltaTime;

        // Cuánto camino llevamos: 0 es el principio y 1 el final.
        float avance = Mathf.Clamp01(tiempo / duracion);

        // SmoothStep convierte ese avance en uno suave, sin arranques bruscos.
        float suave = Mathf.SmoothStep(0f, 1f, avance);

        // Lerp busca un punto entre dos: con 0 da el origen, con 1 el destino
        // y con 0,5 la mitad del camino.
        Vector2 posicion = Vector2.Lerp(origen, destino, suave);

        // Redondeamos para movernos de píxel en píxel.
        rect.anchoredPosition = new Vector2(Mathf.Round(posicion.x), Mathf.Round(posicion.y));
    }
}
