using UnityEngine;  // Lo básico de Unity

// Tú en el Laberinto: un cubo con boca. Va de casilla en casilla por los
// pasillos. Con las flechas (o WASD), o deslizando el dedo, eliges hacia
// dónde girar: el giro se guarda y se hace en cuanto se puede, así no hace
// falta pulsar justo en el cruce. Dar la vuelta se puede siempre.

public class Cubo : MonoBehaviour
{
    [SerializeField] private Laberinto laberinto;

    [Tooltip("Boca mirando a la derecha: cerrada, medio y abierta.")]
    [SerializeField] private Sprite[] derecha = new Sprite[3];
    [Tooltip("Boca mirando arriba: cerrada, medio y abierta.")]
    [SerializeField] private Sprite[] arriba = new Sprite[3];

    [Tooltip("Píxeles por segundo.")]
    [SerializeField] private float velocidad = 66f;

    [Tooltip("Píxeles que hay que arrastrar el dedo para que cuente como giro.")]
    [SerializeField] private float arrastre = 12f;

    [Tooltip("Segundos que no te pueden pillar después de que te pillen.")]
    [SerializeField] private float inmunidad = 2f;

    private SpriteRenderer dibujo;
    private Vector2 posicion;
    private Vector2Int casilla;                         // A la que vamos (o en la que estamos).
    private Vector2Int direccion = Vector2Int.right;    // En el mundo: arriba es (0, 1).
    private Vector2Int deseada = Vector2Int.zero;       // El giro que has pedido.
    private bool parado = true;
    private Vector3 inicioDedo;
    private float inmune;
    // Empieza en 1,2 para que la boca siga justo donde la dejó el paso desde
    // Enjambre (allí la boca empezó a moverse 1,2 segundos antes del final).
    private float animacion = 1.2f;

    public bool Controlable { get; set; } = true;
    public Vector2 Posicion => posicion;
    public bool Inmune => inmune > 0f;
    // Ya has pulsado algo: la partida (y el reloj) empieza de verdad.
    public bool EnMarcha => deseada != Vector2Int.zero;

    private void Awake()
    {
        dibujo = GetComponent<SpriteRenderer>();
        Colocar(Mapa.Salida);   // Abajo del todo, lejos de la casa.
    }

    public void Colocar(Vector2Int c)
    {
        casilla = c;
        posicion = Mapa.Centro(c);
        parado = true;
        Dibujar();
    }

    // Te ha pillado un Error: parpadeas y durante un rato no te pueden pillar.
    public void Golpe()
    {
        inmune = inmunidad;
    }

    private void Update()
    {
        animacion += Time.deltaTime;
        if (inmune > 0f)
        {
            inmune -= Time.deltaTime;
        }

        if (Controlable)
        {
            LeerControles();
            Mover(velocidad * Time.deltaTime);
        }
        Dibujar();
    }

    private void LeerControles()
    {
        // Teclado: la última flecha pulsada manda.
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        if (h > 0.5f) deseada = Vector2Int.right;
        else if (h < -0.5f) deseada = Vector2Int.left;
        else if (v > 0.5f) deseada = Vector2Int.up;
        else if (v < -0.5f) deseada = Vector2Int.down;

        // Dedo o ratón: cuenta la dirección en que lo arrastras. Cada vez que
        // pasa de "arrastre" píxeles empezamos a medir de nuevo, así puedes
        // encadenar giros sin levantar el dedo.
        if (Input.GetMouseButtonDown(0))
        {
            inicioDedo = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        }
        else if (Input.GetMouseButton(0))
        {
            Vector3 ahora = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            Vector2 d = ahora - inicioDedo;
            if (d.magnitude >= arrastre)
            {
                if (Mathf.Abs(d.x) > Mathf.Abs(d.y))
                    deseada = d.x > 0f ? Vector2Int.right : Vector2Int.left;
                else
                    deseada = d.y > 0f ? Vector2Int.up : Vector2Int.down;
                inicioDedo = ahora;
            }
        }

        // Dar la vuelta se hace al momento: el objetivo pasa a ser la casilla
        // de la que veníamos.
        if (!parado && deseada == -direccion)
        {
            casilla += Mapa.Paso(deseada);
            direccion = deseada;
        }
    }

    // Avanza "resto" píxeles por los pasillos, girando en los cruces.
    private void Mover(float resto)
    {
        // Hasta que no pulsas nada, el cubo se queda quieto en la salida.
        if (deseada == Vector2Int.zero)
        {
            return;
        }

        int vueltas = 0;
        while (resto > 0f && vueltas++ < 8)
        {
            if (posicion == Mapa.Centro(casilla))
            {
                // Estamos en el centro de una casilla: aquí se decide el giro.
                if (deseada != Vector2Int.zero && !Mapa.EsMuro(casilla + Mapa.Paso(deseada)))
                {
                    direccion = deseada;
                }
                if (Mapa.EsMuro(casilla + Mapa.Paso(direccion)))
                {
                    parado = true;      // Hay pared delante: nos quedamos aquí.
                    return;
                }
                parado = false;
                casilla += Mapa.Paso(direccion);
            }

            Vector2 objetivo = Mapa.Centro(casilla);
            float falta = Vector2.Distance(posicion, objetivo);
            if (falta <= resto)
            {
                posicion = objetivo;
                resto -= falta;
                laberinto.Llegar(casilla);   // Por si hay un punto aquí.
            }
            else
            {
                posicion = Vector2.MoveTowards(posicion, objetivo, resto);
                resto = 0f;
            }
        }
    }

    private void Dibujar()
    {
        // Abre y cierra la boca siempre, también parado: así parece vivo.
        int boca = PasoLaberinto.Boca(animacion);
        bool horizontal = direccion.x != 0;
        dibujo.sprite = horizontal ? derecha[boca] : arriba[boca];
        dibujo.flipX = direccion == Vector2Int.left;
        dibujo.flipY = direccion == Vector2Int.down;

        // Parpadea mientras es inmune.
        dibujo.enabled = inmune <= 0f || (int)(inmune * 10f) % 2 == 0;
        transform.position = Piezas.Ajustar(posicion, new Vector2(12f, 12f));
    }
}
