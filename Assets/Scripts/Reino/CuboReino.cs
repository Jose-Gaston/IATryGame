using UnityEngine;  // Lo básico de Unity

// Tú en Reino: el cubo visto desde arriba. Anda en todas las direcciones y,
// cuando coge la espada, pega tajos. Aquí no se salta.
//
// Controles:
//   Teclado: flechas o WASD para andar; espacio o E para pegar.
//   Pantalla táctil (o ratón): en la mitad izquierda, arrastra el dedo
//   hacia donde quieras ir (como un joystick); toca la mitad derecha para pegar.
//
// En Reino por oleadas las mejoras cambian cómo pega y anda (Oleadas dice
// cuánto), y con la habilidad Voltereta, Shift te hace rodar: mientras giras
// no te pueden dar.

public class CuboReino : MonoBehaviour
{
    [SerializeField] private Reino reino;

    [Header("Dibujos: abajo 0 y 1, lado 0 y 1, arriba 0 y 1")]
    [SerializeField] private Sprite[] conEspada = new Sprite[6];
    [SerializeField] private Sprite[] sinEspada = new Sprite[6];
    [SerializeField] private Sprite tajo;

    [Header("Movimiento y golpes")]
    [SerializeField] private float velocidad = 82f;
    [Tooltip("Segundos que dura un tajo.")]
    [SerializeField] private float duracionTajo = 0.22f;
    [Tooltip("Segundos entre un tajo y el siguiente.")]
    [SerializeField] private float esperaTajo = 0.32f;
    [Tooltip("Segundos que no te pueden dar después de que te den.")]
    [SerializeField] private float inmunidad = 1.2f;

    private SpriteRenderer dibujo;
    private SpriteRenderer dibujoTajo;
    private Vector2 posicion;
    private Vector2 mira = Vector2.down;     // Hacia dónde mira: arriba, abajo, izquierda o derecha.
    private Vector2 empujon;                 // Cuando te dan, sales despedido un momento.
    private float tiempoEmpujon;
    private float inmune;
    private float andando;
    private float atacando;                  // Segundos que le quedan al tajo.
    private float recarga;
    private int golpe;                       // Número del tajo actual.
    private float rodando;                   // Segundos que le quedan a la voltereta.

    // ¿Tiene la voltereta? (Solo en las oleadas.) En el móvil saca el botón verde.
    private bool PuedeRodar => reino != null && reino.Oleadas != null && reino.Oleadas.TieneVoltereta;
    private float recargaRodar;
    private Vector2 dirRodar;

    // Joystick táctil: dónde empezó el dedo de la izquierda.
    private int dedoStick = -1;
    private Vector2 inicioStick;
    private bool ratonStick;

    public bool Controlable { get; set; }
    public bool TieneEspada { get; set; }
    public Vector2 Posicion => posicion;
    // La caja de choque es solo la base del cubo: así puede pasar "por detrás" de las cosas.
    public Vector2 Tam { get; } = new Vector2(10f, 6f);
    public bool Inmune => inmune > 0f || rodando > 0f;
    public bool Rodando => rodando > 0f;
    public Vector2 Mira => mira;
    // Lo que falta para poder rodar otra vez, de 0 (lista) a 1 (recién usada).
    public float CargaRodar { get; private set; }
    // ¿Ha pulsado atacar (espacio, E o la mitad derecha) en este fotograma?
    // Vale aunque no tenga espada: así es como se coge.
    public bool Pulso { get; private set; }
    // Para esconderlo (por ejemplo, dentro del tubo al empezar).
    public bool Visible { set { visible = value; Dibujar(); } }
    private bool visible = true;

    private void Awake()
    {
        Preparar();
    }

    // El dibujo puede hacer falta antes de nuestro Awake (si el nivel nos coloca antes).
    private void Preparar()
    {
        if (dibujo != null)
        {
            return;
        }
        dibujo = GetComponent<SpriteRenderer>();
        dibujoTajo = Piezas.Crear(tajo, Color.white, 0, transform, "Tajo");
        dibujoTajo.enabled = false;
    }

    public void Colocar(Vector2 p)
    {
        Preparar();
        posicion = p;
        empujon = Vector2.zero;
        Dibujar();
    }

    public void Mirar(Vector2 hacia)
    {
        mira = hacia;
        Dibujar();
    }

    // Te ha dado algo que está en "desde": pierdes una vida y sales despedido.
    public void Golpe(Vector2 desde)
    {
        if (Inmune || !Controlable)
        {
            return;
        }
        inmune = inmunidad;
        Vector2 lejos = posicion - desde;
        empujon = (lejos.sqrMagnitude > 0.01f ? lejos.normalized : -mira) * 150f;
        tiempoEmpujon = 0.15f;
        reino.Temblar(0.12f);
        // En las oleadas los corazones son de la partida (los cuenta Oleadas).
        if (reino.Oleadas != null)
        {
            reino.Oleadas.Golpeado(desde);
            return;
        }
        Vidas.Perder();
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (inmune > 0f) inmune -= dt;
        if (recarga > 0f) recarga -= dt;
        if (recargaRodar > 0f) recargaRodar -= dt;
        Oleadas ol = reino.Oleadas;

        Vector2 dir = Vector2.zero;
        bool pega = false;
        if (Controlable)
        {
            LeerControles(out dir, out pega);
        }

        // La voltereta (solo en las oleadas, cuando ya la tienes): Shift.
        float esperaRodar = ol != null ? ol.EsperaRodar : 1f;
        CargaRodar = Mathf.Clamp01(recargaRodar / esperaRodar);
        if (Controlable && ol != null && ol.TieneVoltereta && rodando <= 0f && recargaRodar <= 0f && !Pausa.Bloquea
            && (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift)
                || (ControlesMovil.Activo && ControlesMovil.VolteretaPulsado)))
        {
            rodando = 0.3f;
            recargaRodar = esperaRodar;
            dirRodar = dir.sqrMagnitude > 0.01f ? dir.normalized : mira;
            atacando = 0f;
            Sonido.Efecto("Salto", 0.7f, 1.3f);
        }

        // Andar. Mientras pegas vas más despacio; mientras te empujan, manda el empujón.
        float rapidez = velocidad * (ol != null ? ol.MultVelocidad : 1f);
        Vector2 vel = dir * rapidez * (atacando > 0f ? 0.4f : 1f);
        if (rodando > 0f)
        {
            rodando -= dt;
            vel = dirRodar * (ol != null ? ol.VelocidadRodar : 230f);
            pega = false;
        }
        else if (tiempoEmpujon > 0f)
        {
            tiempoEmpujon -= dt;
            vel = empujon;
        }
        posicion = reino.Mover(posicion, Tam, vel * dt, out _);

        // Mira hacia donde anda (no cambia de dirección en mitad de un tajo).
        if (dir.sqrMagnitude > 0.01f && atacando <= 0f)
        {
            mira = Mathf.Abs(dir.x) > Mathf.Abs(dir.y)
                ? new Vector2(Mathf.Sign(dir.x), 0f)
                : new Vector2(0f, Mathf.Sign(dir.y));
        }
        andando = dir.sqrMagnitude > 0.01f ? andando + dt : 0f;

        // Lo apuntamos para Reino: sin espada, la misma tecla sirve para cogerla.
        Pulso = pega;

        // Pegar.
        if (pega && TieneEspada && recarga <= 0f)
        {
            atacando = duracionTajo;
            Sonido.Efecto("Espada");
            recarga = esperaTajo * (ol != null ? ol.MultEsperaTajo : 1f);
            golpe = reino.NuevoGolpe();
            if (ol != null)
            {
                ol.TajoLanzado(CentroCuerpo, mira);   // Para la onda.
            }
        }
        if (atacando > 0f)
        {
            atacando -= dt;
            // El tajo hace daño solo en su parte central (no al empezar ni al acabar).
            if (atacando > 0.04f && atacando < duracionTajo - 0.02f)
            {
                float alcance = ol != null ? ol.MultAlcance : 1f;
                int dano = ol != null ? ol.DanoTajo : 1;
                reino.Golpear(CentroCuerpo + mira * 14f * alcance, new Vector2(22f, 22f) * alcance, golpe, dano);
                // Tajo doble: también detrás (y con nivel 3 o más, a los lados).
                if (ol != null && ol.Nivel("TajoDoble") > 0)
                {
                    reino.Golpear(CentroCuerpo - mira * 14f * alcance, new Vector2(22f, 22f) * alcance, golpe, dano);
                    if (ol.Nivel("TajoDoble") >= 3)
                    {
                        Vector2 lado = new Vector2(-mira.y, mira.x);
                        reino.Golpear(CentroCuerpo + lado * 14f * alcance, new Vector2(22f, 22f) * alcance, golpe, dano);
                        reino.Golpear(CentroCuerpo - lado * 14f * alcance, new Vector2(22f, 22f) * alcance, golpe, dano);
                    }
                }
            }
        }

        Dibujar();
    }

    private Vector2 CentroCuerpo => posicion + new Vector2(0f, 5f);

    private void LeerControles(out Vector2 dir, out bool pega)
    {
        // Con la pausa abierta (o con el dedo aún apoyado tras tocar su botón)
        // no hacemos caso a nada.
        if (Pausa.Bloquea)
        {
            dir = Vector2.zero;
            pega = false;
            dedoStick = -1;       // Al volver, el joystick empieza de cero.
            ratonStick = false;
            return;
        }

        dir = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        pega = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E);

        // En el móvil: joystick y un botón en pantalla (en Reino no se salta).
        // Sin espada, el botón es una mano, para poder cogerla. Con espada es
        // el de atacar, y vuelve a ser la mano si hay algo que coger al lado
        // (el pez). En las oleadas, con la voltereta, sale también el botón
        // azul de voltereta (Shift).
        bool algo = reino.AlgoQueCoger;
        ControlesMovil.Mostrar(false, TieneEspada, PuedeRodar, !TieneEspada || algo, algo);
        if (ControlesMovil.Activo)
        {
            dir += ControlesMovil.Eje;
            pega |= ControlesMovil.AtaquePulsado;
            if (dir.sqrMagnitude > 1f) dir.Normalize();
            return;
        }

        // Dedos: la mitad izquierda es el joystick y la derecha, el botón de pegar.
        if (Input.touchCount > 0)
        {
            bool sigue = false;
            foreach (Touch t in Input.touches)
            {
                bool izquierda = t.position.x < Screen.width * 0.5f;
                if (t.phase == TouchPhase.Began && izquierda && dedoStick < 0)
                {
                    dedoStick = t.fingerId;
                    inicioStick = t.position;
                }
                if (t.fingerId == dedoStick)
                {
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                    {
                        dedoStick = -1;
                    }
                    else
                    {
                        sigue = true;
                        dir = Stick(t.position);
                    }
                }
                else if (t.phase == TouchPhase.Began && !izquierda)
                {
                    pega = true;
                }
            }
            if (!sigue)
            {
                dedoStick = -1;
            }
        }
        else
        {
            // En el ordenador, el ratón hace de dedo.
            Vector2 m = Input.mousePosition;
            if (Input.GetMouseButtonDown(0))
            {
                if (m.x < Screen.width * 0.5f)
                {
                    ratonStick = true;
                    inicioStick = m;
                }
                else
                {
                    pega = true;
                }
            }
            if (!Input.GetMouseButton(0))
            {
                ratonStick = false;
            }
            if (ratonStick)
            {
                dir = Stick(m);
            }
        }

        // En diagonal no se va más deprisa.
        if (dir.sqrMagnitude > 1f)
        {
            dir.Normalize();
        }
    }

    // Dirección del joystick: desde donde pusiste el dedo hasta donde está ahora.
    private Vector2 Stick(Vector2 ahora)
    {
        Vector2 d = ahora - inicioStick;
        float muerto = Screen.height * 0.03f;   // Un poco de margen para que no ande solo.
        return d.magnitude < muerto ? Vector2.zero : d.normalized;
    }

    private void Dibujar()
    {
        Preparar();
        Sprite[] s = TieneEspada ? conEspada : sinEspada;
        int paso = andando > 0f ? (int)(andando / 0.14f) % 2 : 0;
        int fila = mira.y < -0.5f ? 0 : (mira.y > 0.5f ? 2 : 1);
        dibujo.sprite = s[fila * 2 + paso];
        dibujo.flipX = mira.x < -0.5f;

        // Parpadea mientras es inmune.
        dibujo.enabled = visible && (inmune <= 0f || (int)(inmune * 12f) % 2 == 0);
        int orden = Reino.Orden(posicion.y);
        dibujo.sortingOrder = orden;
        transform.position = Piezas.Ajustar(posicion + new Vector2(0f, 6f), new Vector2(24f, 24f));

        // La voltereta: da una vuelta entera y brilla (intocable).
        if (rodando > 0f)
        {
            float vuelta = (1f - rodando / 0.3f) * 360f * (dirRodar.x < 0f ? 1f : -1f);
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Round(vuelta / 45f) * 45f);
            dibujo.color = new Color(0.75f, 1f, 0.9f);
            dibujo.enabled = visible;
        }
        else
        {
            transform.rotation = Quaternion.identity;
            dibujo.color = Color.white;
        }

        // El tajo: un arco delante del cubo, girado hacia donde mira.
        dibujoTajo.enabled = atacando > 0f;
        if (atacando > 0f)
        {
            float angulo = Mathf.Atan2(mira.y, mira.x) * Mathf.Rad2Deg;
            dibujoTajo.transform.rotation = Quaternion.Euler(0f, 0f, angulo);
            // Con Espada larga el tajo se dibuja más grande (y llega más lejos).
            float alcance = reino.Oleadas != null ? reino.Oleadas.MultAlcance : 1f;
            dibujoTajo.transform.localScale = new Vector3(alcance, alcance, 1f);
            Vector2 tam = mira.x != 0f ? new Vector2(26f, 40f) : new Vector2(40f, 26f);
            dibujoTajo.transform.position = Piezas.Ajustar(CentroCuerpo + mira * 12f * alcance, tam * alcance);
            // Si pega hacia arriba, el tajo va detrás del cubo.
            dibujoTajo.sortingOrder = mira.y > 0.5f ? orden - 1 : orden + 1;
        }
    }
}
