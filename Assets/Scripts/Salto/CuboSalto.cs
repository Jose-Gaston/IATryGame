using UnityEngine;  // Lo básico de Unity

// Tú en Salto: el cubo con patitas. Anda a los lados y salta.
//
// Controles:
//   Teclado: flechas o A/D para andar; espacio, W, flecha arriba o Z para saltar.
//   Pantalla táctil (o ratón): el cuarto izquierdo de la pantalla anda a la
//   izquierda, el segundo cuarto a la derecha y la mitad derecha salta.
//   Así se juega con un pulgar en cada lado.
//
// Tres trucos que hacen que saltar se sienta bien:
//   - Salto variable: si sueltas pronto el botón, el salto es más bajo.
//   - "Tiempo de coyote": puedes saltar un momento después de salirte del borde.
//   - Salto guardado: si pulsas justo antes de tocar el suelo, salta al tocarlo.

public class CuboSalto : MonoBehaviour
{
    [SerializeField] private NivelSalto nivel;

    [Header("Dibujos")]
    [SerializeField] private Sprite quieto;
    [SerializeField] private Sprite anda1;
    [SerializeField] private Sprite anda2;
    [SerializeField] private Sprite salta;

    [Header("Movimiento (píxeles y segundos)")]
    [SerializeField] private float velocidad = 92f;
    [SerializeField] private float gravedad = 900f;
    [SerializeField] private float fuerzaSalto = 300f;
    [SerializeField] private float caidaMaxima = 420f;
    [Tooltip("Al soltar el botón subiendo, la velocidad se multiplica por esto.")]
    [SerializeField] private float cortarSalto = 0.45f;
    [SerializeField] private float coyote = 0.1f;
    [SerializeField] private float guardarSalto = 0.12f;
    [Tooltip("Segundos que no te pueden dar después de que te den.")]
    [SerializeField] private float inmunidad = 2f;

    private SpriteRenderer dibujo;
    private Vector2 posicion;
    private Vector2 vel;
    private bool enSuelo = true;   // Empieza de pie: así el primer fotograma no sale saltando.
    private bool miraDerecha = true;
    private float tiempoEnAire;
    private float saltoPedido = -1f;   // Hace cuánto pulsaste saltar (-1 = no).
    private float inmune;
    private float andando;
    private Vector2 sitioSeguro;
    private bool saltoSostenido;

    public bool Controlable { get; set; } = true;

    // Salto infinito: con el power-up verde se puede saltar otra vez en el aire.
    public bool DobleSalto { get; set; }
    private bool dobleGastado;

    // Salto infinito: antes de quitarte una vida pregunta aquí. Si devuelve
    // true, el escudo te ha salvado y no pasa nada.
    public System.Func<bool> Salvar { get; set; }
    public Vector2 Posicion => posicion;
    public Vector2 Velocidad => vel;
    public Vector2 Tam { get; } = new Vector2(10f, 14f);
    public bool Inmune => inmune > 0f;
    public bool EnSuelo => enSuelo;
    public Vector2 SitioSeguro => sitioSeguro;   // Donde vuelves si te caes.
    // Para que otros (el nivel, la transición) puedan colocarlo o pararlo.
    public bool Quieto { get; set; }

    private void Awake()
    {
        dibujo = GetComponent<SpriteRenderer>();
        posicion = transform.position;
        sitioSeguro = posicion;

        // Con una skin de cubo puesta, sus cuatro dibujos sustituyen a los de siempre.
        if (Skins.DibujoPuesto(GrupoSkin.Cubo, "Quieto") != null)
        {
            quieto = Skins.DibujoPuesto(GrupoSkin.Cubo, "Quieto");
            anda1 = Skins.DibujoPuesto(GrupoSkin.Cubo, "Anda1");
            anda2 = Skins.DibujoPuesto(GrupoSkin.Cubo, "Anda2");
            salta = Skins.DibujoPuesto(GrupoSkin.Cubo, "Salta");
        }
        Dibujar();
    }

    public void Colocar(Vector2 p)
    {
        posicion = p;
        vel = Vector2.zero;
        Dibujar();
    }

    // Te ha dado un enemigo: pierdes una vida, sales despedido un poco y parpadeas.
    public void Golpe(Vector2 desde)
    {
        if (Inmune)
        {
            return;
        }
        inmune = inmunidad;
        vel = new Vector2(posicion.x < desde.x ? -110f : 110f, 170f);
        if (Salvar != null && Salvar())
        {
            return;   // El escudo se ha llevado el golpe.
        }
        Vidas.Perder();
    }

    // Rebote al pisar un enemigo o el pingüino. Si "cortable" es true, al
    // soltar saltar el rebote se corta (como un salto normal); el pingüino
    // pasa false: siempre te lanza igual de alto.
    public void Rebotar(float fuerza, bool cortable = true)
    {
        vel.y = fuerza;
        enSuelo = false;
        tiempoEnAire = coyote;   // Ya no vale el coyote: estamos en el aire.
        saltoSostenido = cortable;
    }

    // Has caído a un agujero: pierdes una vida y vuelves al último sitio
    // donde pisabas firme.
    public void Volver()
    {
        posicion = sitioSeguro + new Vector2(0f, 4f);
        vel = Vector2.zero;
        inmune = inmunidad;
        if (Salvar != null && Salvar())
        {
            return;   // El escudo te ha sacado del agujero.
        }
        Vidas.Perder();
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (inmune > 0f)
        {
            inmune -= dt;
        }

        float h = 0f;
        bool pulsaSalto = false;
        bool sostieneSalto = false;
        if (Controlable)
        {
            LeerControles(out h, out pulsaSalto, out sostieneSalto);
        }

        if (!Quieto)
        {
            Fisica(dt, h, pulsaSalto, sostieneSalto);
        }
        Dibujar();
    }

    private void LeerControles(out float h, out bool pulsa, out bool sostiene)
    {
        // Con la pausa abierta (o con el dedo aún apoyado tras tocar su botón)
        // no hacemos caso a nada.
        if (Pausa.Bloquea)
        {
            h = 0f;
            pulsa = sostiene = false;
            return;
        }

        h = Input.GetAxisRaw("Horizontal");
        pulsa = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W)
             || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.Z);
        sostiene = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.W)
                || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.Z);

        // En el móvil: joystick (solo cuenta izquierda/derecha) y botón de saltar.
        ControlesMovil.Mostrar(true, false);
        if (ControlesMovil.Activo)
        {
            // Un poco de margen: con el dedo casi en el centro no se mueve.
            if (Mathf.Abs(ControlesMovil.Eje.x) > 0.3f) h = Mathf.Sign(ControlesMovil.Eje.x);
            pulsa |= ControlesMovil.SaltoPulsado;
            sostiene |= ControlesMovil.SaltoSostenido;
            return;
        }

        // Dedos: cada dedo que toca cuenta según en qué zona está.
        if (Input.touchCount > 0)
        {
            foreach (Touch t in Input.touches)
            {
                Zona(t.position.x, t.phase == TouchPhase.Began, ref h, ref pulsa, ref sostiene);
            }
        }
        else if (Input.GetMouseButton(0) || Input.GetMouseButtonDown(0))
        {
            // En el ordenador, el ratón hace de dedo.
            Zona(Input.mousePosition.x, Input.GetMouseButtonDown(0), ref h, ref pulsa, ref sostiene);
        }
    }

    private static void Zona(float x, bool empieza, ref float h, ref bool pulsa, ref bool sostiene)
    {
        float parte = x / Screen.width;
        if (parte < 0.25f) h = -1f;
        else if (parte < 0.5f) h = 1f;
        else
        {
            sostiene = true;
            if (empieza) pulsa = true;
        }
    }

    private void Fisica(float dt, float h, bool pulsaSalto, bool sostieneSalto)
    {
        // Andar: al momento, sin resbalar (en el aire también se puede girar).
        // Mientras te están empujando por un golpe, el empujón manda un rato.
        bool empujado = inmune > inmunidad - 0.25f;
        if (!empujado)
        {
            vel.x = h * velocidad;
        }
        if (h > 0.1f) miraDerecha = true;
        else if (h < -0.1f) miraDerecha = false;

        // Saltar.
        if (pulsaSalto) saltoPedido = 0f;
        if (saltoPedido >= 0f)
        {
            saltoPedido += dt;
            if (saltoPedido > guardarSalto) saltoPedido = -1f;
        }
        bool puedeSaltar = enSuelo || tiempoEnAire < coyote;
        if (saltoPedido >= 0f && puedeSaltar)
        {
            vel.y = fuerzaSalto;
            Sonido.Efecto("Salto");
            saltoPedido = -1f;
            tiempoEnAire = coyote;
            saltoSostenido = true;
        }
        else if (saltoPedido >= 0f && DobleSalto && !dobleGastado)
        {
            // El segundo salto, en el aire (un poco más agudo, para notarlo).
            vel.y = fuerzaSalto;
            Sonido.Efecto("Salto", 1f, 1.3f);
            saltoPedido = -1f;
            saltoSostenido = true;
            dobleGastado = true;
        }
        // Soltar el botón mientras subes corta el salto.
        if (!sostieneSalto && saltoSostenido && vel.y > 0f)
        {
            vel.y *= cortarSalto;
            saltoSostenido = false;
        }
        if (vel.y <= 0f) saltoSostenido = false;

        // Gravedad.
        vel.y = Mathf.Max(vel.y - gravedad * dt, -caidaMaxima);

        posicion = nivel.Mover(posicion, Tam, ref vel, dt, out bool suelo, out _);
        enSuelo = suelo;
        if (enSuelo)
        {
            tiempoEnAire = 0f;
            dobleGastado = false;
            // Apuntamos dónde pisamos firme, por si luego caes a un agujero.
            NivelSalto.Solido s = nivel.Debajo(posicion, Tam);
            if (s != null && s.Borrando < 0f)
            {
                sitioSeguro = posicion;
            }
        }
        else
        {
            tiempoEnAire += dt;
        }
        andando = enSuelo && Mathf.Abs(vel.x) > 1f ? andando + dt : 0f;
    }

    private void Dibujar()
    {
        // El nivel puede colocarnos antes de nuestro Awake: cogemos el dibujo aquí también.
        if (dibujo == null) dibujo = GetComponent<SpriteRenderer>();
        if (!enSuelo && !Quieto) dibujo.sprite = salta;
        else if (andando > 0f) dibujo.sprite = (int)(andando / 0.12f) % 2 == 0 ? anda1 : anda2;
        else dibujo.sprite = quieto;
        dibujo.flipX = !miraDerecha;

        // Parpadea mientras es inmune.
        dibujo.enabled = inmune <= 0f || (int)(inmune * 10f) % 2 == 0;
        transform.position = Piezas.Ajustar(posicion, new Vector2(12f, 14f));
    }
}
