using UnityEngine;  // Lo básico de Unity

// Tú en la pelea final: un monitor de tubo con patitas y espada.
// Anda, salta (como en Salto) y da espadazos (como en Reino).
//
// Controles:
//   Teclado: flechas o A/D para andar; espacio, W, flecha arriba o Z para
//   saltar; E, X, J o Enter para el espadazo.
//   Pantalla táctil: el primer cuarto de la pantalla anda a la izquierda, el
//   segundo a la derecha, el tercero da el espadazo y el último salta.

public class MonitorJefe : MonoBehaviour
{
    [SerializeField] private Jefe jefe;

    [Header("Dibujos")]
    [SerializeField] private Sprite quieto;
    [SerializeField] private Sprite anda1;
    [SerializeField] private Sprite anda2;
    [SerializeField] private Sprite salta;
    [SerializeField] private Sprite golpeado;   // La pantalla en verde, con fallos.
    [SerializeField] private Sprite espada;
    [SerializeField] private Sprite tajo;

    [Header("Movimiento (píxeles y segundos)")]
    [SerializeField] private float velocidad = 100f;
    [SerializeField] private float gravedad = 900f;
    [SerializeField] private float fuerzaSalto = 300f;
    [SerializeField] private float caidaMaxima = 420f;
    [SerializeField] private float cortarSalto = 0.45f;
    [SerializeField] private float coyote = 0.1f;
    [SerializeField] private float guardarSalto = 0.12f;

    [Header("Golpes")]
    [Tooltip("Segundos que no te pueden dar después de que te den.")]
    [SerializeField] private float inmunidad = 1.5f;

    [Header("Espadazo")]
    [SerializeField] private float duracionTajo = 0.15f;
    [SerializeField] private float recargaTajo = 0.3f;

    private SpriteRenderer dibujo;
    private SpriteRenderer dibujoEspada;
    private SpriteRenderer dibujoTajo;
    private Vector2 posicion;
    private Vector2 vel;
    private bool enSuelo = true;
    private bool miraDerecha = true;
    private float tiempoEnAire;
    private float saltoPedido = -1f;
    private bool saltoSostenido;
    private float inmune;
    private float andando;
    private float tajoQueda;      // Segundos que se sigue viendo el tajo.
    private float recarga;        // Segundos hasta el siguiente espadazo.
    private int golpeTajo;        // Número de espadazo: cada uno solo da una vez.

    public bool Controlable { get; set; }
    public Vector2 Posicion => posicion;
    // La caja con la que te dan: un poco menor que el dibujo (18 x 21).
    public Vector2 Tam { get; } = new Vector2(12f, 19f);
    public bool Inmune => inmune > 0f;
    public bool CayendoSobre => vel.y < 0f;
    public bool MiraDerecha => miraDerecha;
    // ¿Llevas la bola gorda? Se ve encima de tu cabeza.
    public bool ConBola { get; set; }
    public bool Visible { get; set; } = true;

    private void Awake()
    {
        dibujo = GetComponent<SpriteRenderer>();

        // Con una skin de monitor puesta, sus cinco dibujos sustituyen a los de siempre.
        if (Skins.DibujoPuesto(GrupoSkin.Monitor, "Quieto") != null)
        {
            quieto = Skins.DibujoPuesto(GrupoSkin.Monitor, "Quieto");
            anda1 = Skins.DibujoPuesto(GrupoSkin.Monitor, "Anda1");
            anda2 = Skins.DibujoPuesto(GrupoSkin.Monitor, "Anda2");
            salta = Skins.DibujoPuesto(GrupoSkin.Monitor, "Salta");
            golpeado = Skins.DibujoPuesto(GrupoSkin.Monitor, "Golpe");
        }
        dibujo.sortingOrder = 20;
        dibujoEspada = Piezas.Crear(espada, Color.white, 21, transform, "Espada");
        dibujoTajo = Piezas.Crear(tajo, Color.white, 22, transform, "Tajo");
        dibujoTajo.enabled = false;
        posicion = transform.position;
    }

    // Te pone en un sitio, quieto.
    public void Colocar(Vector2 p)
    {
        posicion = p;
        vel = Vector2.zero;
        Dibujar();
    }

    // Te dan. "desdeX" es de dónde viene el golpe: sales despedido al otro
    // lado. Devuelve true si te ha quitado vida (si eras inmune, no).
    // Las vidas las lleva Vidas, como en todos los mundos: si te quedas sin
    // ninguna, Vidas decide qué pasa (repetir la fase, volver a la fase 1...).
    public bool Golpe(float desdeX)
    {
        if (Inmune || Vidas.Reiniciando)
        {
            return false;
        }
        inmune = inmunidad;
        vel = new Vector2(posicion.x < desdeX ? -120f : 120f, 180f);
        enSuelo = false;
        Vidas.Perder();
        return true;
    }

    // Has pisado algo (al perrillo): sales hacia arriba.
    public void Rebotar()
    {
        vel.y = 220f;
        enSuelo = false;
        tiempoEnAire = coyote;
        saltoSostenido = false;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (inmune > 0f) inmune -= dt;
        if (recarga > 0f) recarga -= dt;
        if (tajoQueda > 0f) tajoQueda -= dt;

        float h = 0f;
        bool pulsaSalto = false, sostieneSalto = false, pulsaTajo = false;
        if (Controlable)
        {
            LeerControles(out h, out pulsaSalto, out sostieneSalto, out pulsaTajo);
        }

        Fisica(dt, h, pulsaSalto, sostieneSalto);

        if (pulsaTajo && recarga <= 0f)
        {
            recarga = recargaTajo;
            tajoQueda = duracionTajo;
            Sonido.Efecto("Espada");
            golpeTajo++;
        }
        // Mientras se ve el tajo, va dando a lo que toque (cada cosa solo
        // recibe un golpe por espadazo: lo lleva la cuenta "golpeTajo").
        if (tajoQueda > 0f)
        {
            jefe.Espadazo(CentroTajo, new Vector2(18f, 24f), golpeTajo);
        }
        Dibujar();
    }

    // Dónde está el tajo: delante de ti, hacia donde miras.
    private Vector2 CentroTajo => posicion + new Vector2(miraDerecha ? 15f : -15f, 0f);

    private void LeerControles(out float h, out bool pulsa, out bool sostiene, out bool tajo)
    {
        // Con la pausa abierta (o con el dedo aún apoyado tras tocar su botón)
        // no hacemos caso a nada.
        if (Pausa.Bloquea)
        {
            h = 0f;
            pulsa = sostiene = tajo = false;
            return;
        }

        h = Input.GetAxisRaw("Horizontal");
        // Siempre igual en todo el juego: flecha arriba (o W) salta y
        // espacio da el espadazo. Antes el espacio también saltaba y en la
        // pelea la gente se liaba.
        pulsa = Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.Z);
        sostiene = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.Z);
        tajo = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.X)
            || Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.Return);

        // En el móvil: flechas de izquierda y derecha, botón de saltar y botón de espada.
        ControlesMovil.MostrarFlechas(ControlesMovil.Flechas.Juntas, conSalto: true, conAtaque: true);
        if (ControlesMovil.Activo)
        {
            if (ControlesMovil.Eje.x != 0f) h = ControlesMovil.Eje.x;
            pulsa |= ControlesMovil.SaltoPulsado;
            sostiene |= ControlesMovil.SaltoSostenido;
            tajo |= ControlesMovil.AtaquePulsado;
            return;
        }

        // Dedos (o el ratón, que en el ordenador hace de dedo).
        if (Input.touchCount > 0)
        {
            foreach (Touch t in Input.touches)
            {
                Zona(t.position.x, t.phase == TouchPhase.Began, ref h, ref pulsa, ref sostiene, ref tajo);
            }
        }
        else if (Input.GetMouseButton(0) || Input.GetMouseButtonDown(0))
        {
            Zona(Input.mousePosition.x, Input.GetMouseButtonDown(0), ref h, ref pulsa, ref sostiene, ref tajo);
        }
    }

    private static void Zona(float x, bool empieza, ref float h, ref bool pulsa, ref bool sostiene, ref bool tajo)
    {
        float parte = x / Screen.width;
        if (parte < 0.25f) h = -1f;
        else if (parte < 0.5f) h = 1f;
        else if (parte < 0.75f)
        {
            if (empieza) tajo = true;
        }
        else
        {
            sostiene = true;
            if (empieza) pulsa = true;
        }
    }

    private void Fisica(float dt, float h, bool pulsaSalto, bool sostieneSalto)
    {
        // Justo después de un golpe, el empujón manda un momento.
        bool empujado = inmune > inmunidad - 0.25f;
        if (!empujado)
        {
            vel.x = h * velocidad;
        }
        if (h > 0.1f) miraDerecha = true;
        else if (h < -0.1f) miraDerecha = false;

        // Saltar, con salto guardado y tiempo de coyote (igual que en Salto).
        if (pulsaSalto) saltoPedido = 0f;
        if (saltoPedido >= 0f)
        {
            saltoPedido += dt;
            if (saltoPedido > guardarSalto) saltoPedido = -1f;
        }
        if (saltoPedido >= 0f && (enSuelo || tiempoEnAire < coyote))
        {
            vel.y = fuerzaSalto;
            Sonido.Efecto("Salto");
            saltoPedido = -1f;
            tiempoEnAire = coyote;
            saltoSostenido = true;
            enSuelo = false;
        }
        if (!sostieneSalto && saltoSostenido && vel.y > 0f)
        {
            vel.y *= cortarSalto;
            saltoSostenido = false;
        }
        if (vel.y <= 0f) saltoSostenido = false;

        vel.y = Mathf.Max(vel.y - gravedad * dt, -caidaMaxima);

        // En horizontal: no pasas de la pared ni del caballo.
        posicion.x = Mathf.Clamp(posicion.x + vel.x * dt, Jefe.ParedX + Tam.x / 2f, Jefe.TopeDerecho);

        // En vertical: los chips se atraviesan desde abajo y se pisan desde
        // arriba. Jefe nos dice si al bajar hemos cruzado algún suelo.
        float pieAntes = posicion.y - Tam.y / 2f;
        float pieAhora = pieAntes + vel.y * dt;
        if (vel.y <= 0f && jefe.Aterriza(posicion.x, Tam.x / 2f, pieAntes, pieAhora, out float alto))
        {
            pieAhora = alto;
            vel.y = 0f;
            enSuelo = true;
            tiempoEnAire = 0f;
        }
        else
        {
            enSuelo = false;
            tiempoEnAire += dt;
        }
        posicion.y = pieAhora + Tam.y / 2f;

        andando = enSuelo && Mathf.Abs(vel.x) > 1f ? andando + dt : 0f;
    }

    private void Dibujar()
    {
        if (dibujo == null) return;

        if (inmune > inmunidad - 0.4f) dibujo.sprite = golpeado;
        else if (!enSuelo) dibujo.sprite = salta;
        else if (andando > 0f) dibujo.sprite = (int)(andando / 0.12f) % 2 == 0 ? anda1 : anda2;
        else dibujo.sprite = quieto;
        dibujo.flipX = !miraDerecha;

        // Parpadea mientras es inmune.
        bool ver = Visible && (inmune <= 0f || (int)(inmune * 10f) % 2 == 0);
        dibujo.enabled = ver;

        // El dibujo mide 18 x 21; la caja, 12 x 19 con los pies abajo.
        Vector2 centroDibujo = posicion + new Vector2(0f, 1f);
        transform.position = Piezas.Ajustar(centroDibujo, new Vector2(18f, 21f));

        // La espada va en la mano, hacia donde miras. Mientras dura el tajo
        // se esconde (el tajo ya es la espada moviéndose).
        float lado = miraDerecha ? 1f : -1f;
        dibujoEspada.enabled = ver && tajoQueda <= 0f;
        dibujoEspada.flipX = !miraDerecha;
        dibujoEspada.transform.position = Piezas.Ajustar(centroDibujo + new Vector2(lado * 15.5f, -1f), new Vector2(13f, 6f));

        dibujoTajo.enabled = Visible && tajoQueda > 0f;
        dibujoTajo.flipX = !miraDerecha;
        dibujoTajo.transform.position = Piezas.Ajustar(CentroTajo, new Vector2(16f, 26f));
    }
}
