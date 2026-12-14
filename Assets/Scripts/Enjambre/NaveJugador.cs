using UnityEngine;  // Lo básico de Unity

// Tu nave. Se mueve a izquierda y derecha como la pala del Muro (teclado,
// botones del móvil, o siguiendo el dedo o el ratón) y dispara sola cada 0,35 segundos.
// Si te dan, parpadea y durante 2 segundos no te pueden volver a dar.
// Cada golpe te quita una vida (Vidas).

public class NaveJugador : MonoBehaviour
{
    [SerializeField] private Enjambre enjambre;
    [SerializeField] private Sprite cuadrado;

    [Tooltip("Píxeles por segundo que se mueve con el teclado.")]
    [SerializeField] private float velocidad = 300f;

    [Tooltip("Píxeles por segundo como máximo al seguir el dedo.")]
    [SerializeField] private float velocidadDedo = 720f;

    [Tooltip("Hasta dónde puede ir el centro de la nave a cada lado.")]
    [SerializeField] private float limite = 226f;

    [Tooltip("Segundos entre disparo y disparo.")]
    [SerializeField] private float cadencia = 0.35f;

    [Tooltip("Segundos que no te pueden dar después de un golpe.")]
    [SerializeField] private float inmunidad = 2f;

    // Enjambre decide cuándo puedes moverte y cuándo dispara la nave.
    public bool Controlable { get; set; }
    public bool Disparando { get; set; }

    public Vector2 Posicion => posicion;

    private static readonly Vector2 Tam = new Vector2(24f, 16f);   // Lo que mide el dibujo.
    private static readonly Vector2 Caja = new Vector2(18f, 10f);  // Donde te pueden dar: solo el cuerpo.
    private static readonly Color Crema = new Color32(240, 228, 200, 255);
    private static readonly Color Naranja = new Color32(245, 166, 91, 255);

    private SpriteRenderer dibujo;
    private SpriteRenderer chispa1;   // Las chispas de los motores.
    private SpriteRenderer chispa2;
    private Vector2 posicion;
    private float reloj;              // Tiempo desde el último disparo.
    private float inmune;             // Segundos de inmunidad que quedan.

    private void Awake()
    {
        dibujo = GetComponent<SpriteRenderer>();
        posicion = transform.position;

        // La skin de la nave, si llevas una (mide lo mismo: 24 x 16).
        Sprite skin = Skins.DibujoPuesto(GrupoSkin.Nave);
        if (skin != null)
        {
            dibujo.sprite = skin;
        }

        // Las chispas van debajo de los motores, de 2 x 2 píxeles. Son hijas
        // de la nave: al moverla, se mueven con ella.
        chispa1 = Piezas.Crear(cuadrado, Crema, 3, transform, "Chispa");
        chispa2 = Piezas.Crear(cuadrado, Crema, 3, transform, "Chispa");
        chispa1.transform.localScale = new Vector3(0.5f, 0.5f, 1f);
        chispa2.transform.localScale = new Vector3(0.5f, 0.5f, 1f);
        chispa1.transform.localPosition = new Vector3(-3f, -9f, 0f);
        chispa2.transform.localPosition = new Vector3(3f, -9f, 0f);
    }

    // Pone la nave en un sitio concreto (lo usa Enjambre en la entrada).
    public void Colocar(Vector2 donde)
    {
        posicion = donde;
        transform.position = Piezas.Ajustar(posicion, Tam);
    }

    private void Update()
    {
        if (Time.timeScale == 0f || Pausa.Bloquea)
        {
            return;
        }

        // Parpadeo tras un golpe: invisible y visible cada 0,08 segundos.
        if (inmune > 0f)
        {
            inmune -= Time.deltaTime;
            dibujo.enabled = inmune <= 0f || (int)(inmune / 0.08f) % 2 == 0;
        }

        // Las chispas se encienden y se apagan 6 veces por segundo.
        bool chispa = dibujo.enabled && (int)(Time.time * 6f) % 2 == 1;
        chispa1.enabled = chispa;
        chispa2.enabled = chispa;

        if (!Controlable)
        {
            return;
        }

        Mover();

        // Disparo automático: cuando el reloj pasa de la cadencia, dispara
        // y le restamos la cadencia (así no se pierden trocitos de tiempo).
        if (Disparando)
        {
            reloj += Time.deltaTime;
            if (reloj >= cadencia)
            {
                reloj -= cadencia;
                enjambre.DispararJugador(posicion + new Vector2(0f, 10f));
            }
        }
        else
        {
            reloj = 0f;
        }
    }

    private void Mover()
    {
        float x = posicion.x;

        // En el móvil, dos flechas juntas a la derecha. También puedes
        // arrastrar el dedo (o el ratón) por fuera de los botones.
        ControlesMovil.MostrarFlechas(ControlesMovil.Flechas.JuntasDerecha);
        if (ControlesMovil.Eje.x == 0f && ControlesMovil.DedoLibre(out Vector2 dedo))
        {
            Vector3 punto = Camera.main.ScreenToWorldPoint(dedo);
            x = Mathf.MoveTowards(x, punto.x, velocidadDedo * Time.deltaTime);
        }
        else
        {
            float direccion = Mathf.Clamp(Input.GetAxisRaw("Horizontal") + ControlesMovil.Eje.x, -1f, 1f);
            x += direccion * velocidad * Time.deltaTime;
        }

        Colocar(new Vector2(Mathf.Clamp(x, -limite, limite), posicion.y));
    }

    // ¿Toca algo de este tamaño, en esta posición, a la nave?
    public bool Choca(Vector2 centro, Vector2 tam)
    {
        return Piezas.Choca(posicion, Caja, centro, tam);
    }

    // Te han dado. Devuelve false si no cuenta (eres inmune o no estás jugando).
    public bool Golpe()
    {
        if (inmune > 0f || !Controlable)
        {
            return false;
        }

        enjambre.Explotar(posicion, Naranja, 6);
        Vidas.Perder();

        inmune = inmunidad;
        return true;
    }
}
