using UnityEngine;  // MonoBehaviour, Random, Mathf...

// La pala del rival. Sigue a la pelota, pero no es perfecta: es algo más lenta
// que tú y, en cada jugada, decide al azar si va a fallar. Así la partida no se
// alarga y se le pueden meter puntos.

public class PalaRival : MonoBehaviour
{
    [Tooltip("La pelota a la que tiene que seguir.")]
    [SerializeField] private Pelota pelota;

    [Tooltip("Píxeles por segundo que se mueve. Si es muy alta, nunca falla.")]
    [SerializeField] private float velocidad = 120f;

    [Tooltip("Probabilidad de fallar cada pelota que le llega (0,125 = una de cada 8).")]
    [Range(0f, 1f)]
    [SerializeField] private float probabilidadFallo = 0.125f;

    // La pala alcanza la pelota hasta 24,5 píxeles de su centro (20 de media
    // pala más 4,5 de radio). Cuando decide fallar, apunta más lejos que eso.
    [Tooltip("Píxeles que se desvía cuando decide fallar (mínimo y máximo). Más de 24,5 = no llega.")]
    [SerializeField] private Vector2 desvioFallo = new Vector2(30f, 42f);

    [Tooltip("Píxeles que se desvía como mucho cuando acierta. Menos de 24,5 = siempre llega.")]
    [SerializeField] private float desvioAcierto = 14f;

    [Tooltip("Hasta dónde puede subir o bajar el centro de la pala.")]
    [SerializeField] private float limite = 99f;

    private float y;            // Altura exacta, con decimales.
    private float fallo;        // El error de esta jugada.
    private bool veniaHaciaMi;  // ¿La pelota venía hacia el rival el fotograma anterior?

    public float Y => y;

    private void Start()
    {
        y = transform.position.y;
    }

    private void Update()
    {
        float objetivo;

        if (pelota.VieneHaciaLaDerecha)
        {
            // Cada vez que la pelota empieza a venir, el rival decide si esta
            // la va a fallar. Random.value da un número al azar entre 0 y 1:
            // si sale por debajo de la probabilidad, falla.
            if (!veniaHaciaMi)
            {
                if (Random.value < probabilidadFallo)
                {
                    // Falla: apunta lejos, por encima o por debajo al azar.
                    float lado = Random.value < 0.5f ? -1f : 1f;
                    fallo = lado * Random.Range(desvioFallo.x, desvioFallo.y);
                }
                else
                {
                    // Acierta: apunta cerca del centro, con un poco de gracia.
                    fallo = Random.Range(-desvioAcierto, desvioAcierto);
                }
            }

            float bola = pelota.transform.position.y;
            objetivo = bola + fallo;

            // Si el objetivo se sale del campo, la pala se quedaría en el borde,
            // que es justo donde va la pelota, y la devolvería sin querer.
            // Entonces se desvía hacia el otro lado.
            if (Mathf.Abs(objetivo) > limite)
            {
                objetivo = bola - fallo;
            }
        }
        else
        {
            // Si la pelota se aleja, vuelve tranquilamente al centro.
            objetivo = 0f;
        }

        veniaHaciaMi = pelota.VieneHaciaLaDerecha;

        y = Mathf.MoveTowards(y, objetivo, velocidad * Time.deltaTime);
        y = Mathf.Clamp(y, -limite, limite);
        transform.position = new Vector3(transform.position.x, Mathf.Round(y), 0f);
    }
}
