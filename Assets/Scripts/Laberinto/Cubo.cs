using UnityEngine;  // Lo básico de Unity

// Tú en el Laberinto: un cubo con boca. Va de casilla en casilla por los
// pasillos. Con las flechas (o WASD), la cruceta del móvil, o deslizando el dedo, eliges hacia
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
    private Vector3 inicioDedo;                         // Desde dónde medimos el arrastre.
    private bool arrastrando;                           // ¿Ya había un dedo puesto el fotograma anterior?
    private float inmune;
    // Empieza en 1,2 para que la boca siga justo donde la dejó el paso desde
    // Enjambre (allí la boca empezó a moverse 1,2 segundos antes del final).
    private float animacion = 1.2f;

    public bool Controlable { get; set; } = true;
    public Vector2 Posicion => posicion;
    public bool Inmune => inmune > 0f;
    // Ya has pulsado algo: la partida (y el reloj) empieza de verdad.
    public bool EnMarcha => deseada != Vector2Int.zero;

    // ¿Lleva skin? Las skins tienen cara: en vez de dibujos de subir y
    // bajar, giramos el dibujo de lado para que la boca mire a donde va.
    private bool conSkin;

    private void Awake()
    {
        dibujo = GetComponent<SpriteRenderer>();

        // Con una skin de cubo puesta, cambiamos los seis dibujos (tres de
        // lado y tres de arriba: boca cerrada, entreabierta y abierta).
        if (Skins.DibujoPuesto(GrupoSkin.Cubo, "Derecha_0") != null)
        {
            for (int i = 0; i < 3; i++)
            {
                derecha[i] = Skins.DibujoPuesto(GrupoSkin.Cubo, "Derecha_" + i);
                arriba[i] = Skins.DibujoPuesto(GrupoSkin.Cubo, "Arriba_" + i);
            }
            conSkin = true;
        }
        Colocar(Mapa.Salida);   // Abajo del todo, lejos de la casa.
    }

    public void Colocar(Vector2Int c)
    {
        casilla = c;
        posicion = Mapa.Centro(c);
        parado = true;
        Dibujar();
    }

    // Te ha pillado un Error: pierdes una vida, parpadeas y durante un rato
    // no te pueden pillar.
    public void Golpe()
    {
        inmune = inmunidad;
        Vidas.Perder();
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
        // Con la pausa abierta (o con el dedo aún apoyado tras tocar su botón)
        // no hacemos caso a nada.
        if (Pausa.Bloquea)
        {
            arrastrando = false;
            return;
        }

        // Teclado, o la cruceta del móvil: la última flecha pulsada manda.
        ControlesMovil.MostrarFlechas(ControlesMovil.Flechas.Cruceta);
        float h = Input.GetAxisRaw("Horizontal") + ControlesMovil.Eje.x;
        float v = Input.GetAxisRaw("Vertical") + ControlesMovil.Eje.y;
        if (h > 0.5f) deseada = Vector2Int.right;
        else if (h < -0.5f) deseada = Vector2Int.left;
        else if (v > 0.5f) deseada = Vector2Int.up;
        else if (v < -0.5f) deseada = Vector2Int.down;

        // Dedo o ratón: cuenta la dirección en que lo arrastras. Cada vez que
        // pasa de "arrastre" píxeles empezamos a medir de nuevo, así puedes
        // encadenar giros sin levantar el dedo.
        // (Los dedos que están en la cruceta no cuentan: DedoLibre los quita.)
        bool hayDedo = ControlesMovil.DedoLibre(out Vector2 dedo);
        if (hayDedo && !arrastrando)
        {
            inicioDedo = Camera.main.ScreenToWorldPoint(dedo);
        }
        else if (hayDedo)
        {
            Vector3 ahora = Camera.main.ScreenToWorldPoint(dedo);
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
        arrastrando = hayDedo;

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
        if (conSkin)
        {
            // Siempre el dibujo de lado (boca a la derecha), girado: 90° para
            // subir, -90° para bajar. A la izquierda, espejo sin girar.
            dibujo.sprite = derecha[boca];
            dibujo.flipY = false;
            dibujo.flipX = direccion == Vector2Int.left;
            float giro = direccion == Vector2Int.up ? 90f : direccion == Vector2Int.down ? -90f : 0f;
            transform.localRotation = Quaternion.Euler(0f, 0f, giro);
        }
        else
        {
            dibujo.sprite = horizontal ? derecha[boca] : arriba[boca];
            dibujo.flipX = direccion == Vector2Int.left;
            dibujo.flipY = direccion == Vector2Int.down;
        }

        // Parpadea mientras es inmune.
        dibujo.enabled = inmune <= 0f || (int)(inmune * 10f) % 2 == 0;
        transform.position = Piezas.Ajustar(posicion, new Vector2(12f, 12f));
    }
}
