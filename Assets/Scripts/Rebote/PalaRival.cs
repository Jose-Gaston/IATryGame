using UnityEngine;  // MonoBehaviour, Random, Mathf...

// La pala del rival. Sigue a la pelota, pero no es perfecta: es algo más lenta
// que tú y apunta con un pequeño error. Así se le pueden meter puntos.

public class PalaRival : MonoBehaviour
{
    [Tooltip("La pelota a la que tiene que seguir.")]
    [SerializeField] private Pelota pelota;

    [Tooltip("Píxeles por segundo que se mueve. Si es muy alta, nunca falla.")]
    [SerializeField] private float velocidad = 120f;

    // Ojo: la pala alcanza la pelota hasta 24,5 píxeles de su centro (20 de media
    // pala más 4,5 de radio). Si el error máximo fuera menor, no fallaría nunca.
    [Tooltip("Cuántos píxeles puede equivocarse al apuntar, como máximo. Por encima de 24,5 a veces falla.")]
    [SerializeField] private float error = 31f;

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
            // Cada vez que la pelota empieza a venir, decidimos un error nuevo.
            // Random.Range da un número al azar entre los dos que le damos.
            if (!veniaHaciaMi)
            {
                fallo = Random.Range(-error, error);
            }

            objetivo = pelota.transform.position.y + fallo;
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
