using UnityEngine;  // Lo básico de Unity

// El fondo de estrellas: puntos de un píxel que bajan despacio, para que
// parezca que la nave avanza. Las rápidas brillan más (están más cerca),
// las lentas son más oscuras (están lejos). Al empezar no hay ninguna y
// van apareciendo poco a poco.

public class Estrellas : MonoBehaviour
{
    [SerializeField] private Sprite cuadrado;

    [SerializeField] private int cantidad = 50;

    [Tooltip("Píxeles por segundo de las estrellas más lentas y de las más rápidas.")]
    [SerializeField] private Vector2 velocidades = new Vector2(6f, 30f);

    private static readonly Color Fondo = new Color32(27, 26, 32, 255);
    private static readonly Color Crema = new Color32(240, 228, 200, 255);
    private static readonly Vector2 UnPixel = new Vector2(1f, 1f);

    // Una lista por cada dato: la estrella número i usa la casilla i de todas.
    private SpriteRenderer[] dibujos;
    private Vector2[] posiciones;
    private float[] velocidad;
    private float[] turno;        // Cuándo aparece (0 = la primera, 1 = la última).

    private float reloj = -1f;    // -1 = todavía no han empezado a salir.
    private float duracion = 1f;
    private float apagado = -1f;  // -1 = no se están apagando.
    private float duracionApagado = 1f;

    // Para la caída al Laberinto. Rapidez multiplica la velocidad: si es
    // negativa, las estrellas suben (parece que tú caes). Raya es el largo
    // de cada estrella en píxeles: con mucha velocidad se ven como rayas.
    public float Rapidez { get; set; } = 1f;
    public float Raya { get; set; } = 1f;

    private void Awake()
    {
        dibujos = new SpriteRenderer[cantidad];
        posiciones = new Vector2[cantidad];
        velocidad = new float[cantidad];
        turno = new float[cantidad];

        for (int i = 0; i < cantidad; i++)
        {
            // "cerca" va de 0 (muy lejos) a 1 (muy cerca).
            float cerca = Random.value;
            velocidad[i] = Mathf.Lerp(velocidades.x, velocidades.y, cerca);
            Color color = Color.Lerp(Fondo, Crema, 0.2f + 0.7f * cerca);

            dibujos[i] = Piezas.Crear(cuadrado, color, -10, transform, "Estrella");
            dibujos[i].transform.localScale = new Vector3(0.25f, 0.25f, 1f);
            dibujos[i].gameObject.SetActive(false);

            posiciones[i] = new Vector2(Random.Range(-240f, 240f), Random.Range(-135f, 135f));
            turno[i] = Random.value;
        }
    }

    // Empiezan a salir y tardan "segundos" en estar todas.
    public void Aparecer(float segundos)
    {
        reloj = 0f;
        duracion = segundos;
    }

    // Se van apagando una a una (en el mismo orden en que salieron).
    public void Desaparecer(float segundos)
    {
        apagado = 0f;
        duracionApagado = segundos;
    }

    private void Update()
    {
        if (reloj < 0f)
        {
            return;
        }

        reloj += Time.deltaTime;
        float salidas = reloj / duracion;
        float apagadas = -1f;
        if (apagado >= 0f)
        {
            apagado += Time.deltaTime;
            apagadas = apagado / duracionApagado;
        }

        int largo = Mathf.Max(1, Mathf.RoundToInt(Raya));
        Vector2 tam = new Vector2(1f, largo);

        for (int i = 0; i < cantidad; i++)
        {
            dibujos[i].gameObject.SetActive(turno[i] <= salidas && turno[i] > apagadas);

            // Bajan (o suben, si Rapidez es negativa). Al salir por un lado
            // vuelven a entrar por el otro en otra x.
            posiciones[i].y -= velocidad[i] * Rapidez * Time.deltaTime;
            if (posiciones[i].y < -136f)
            {
                posiciones[i] = new Vector2(Random.Range(-240f, 240f), posiciones[i].y + 272f);
            }
            else if (posiciones[i].y > 136f)
            {
                posiciones[i] = new Vector2(Random.Range(-240f, 240f), posiciones[i].y - 272f);
            }

            // Las rayas se estiran según la velocidad de cada estrella.
            dibujos[i].transform.localScale = new Vector3(0.25f, 0.25f * largo, 1f);
            dibujos[i].transform.position = Piezas.Ajustar(posiciones[i], tam);
        }
    }
}
