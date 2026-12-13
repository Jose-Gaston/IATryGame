using System.Collections;           // IEnumerator, para las corrutinas
using System.Collections.Generic;   // List
using UnityEngine;                  // Lo básico de Unity
using UnityEngine.UI;               // Text

// Lo que tienen en común los dos niveles de Salto: el "mundo físico" (las
// cajas sólidas por las que se anda), la cámara que te sigue, las monedas,
// los enemigos, caerse a un agujero y el fundido a negro.
//
// Es "abstract": no se pone tal cual en una escena. Cada nivel es una clase
// hija (NivelIslas y NivelCuarto) que hereda todo esto y solo dice cómo es
// su mapa (Construir) y qué pasa al empezar y al llegar a la meta.
//
// Igual que en el resto del juego, no se usa la física de Unity: los choques
// son cuentas con rectángulos (Piezas.Choca).

public abstract class NivelSalto : MonoBehaviour
{
    // Una caja sólida: suelo, plataforma o pared. "Activa" = false cuando el
    // bug la ha borrado. "Dibujos" son sus piezas, para poder hacerlas parpadear.
    public class Solido
    {
        public Vector2 Centro;
        public Vector2 Tam;
        public bool Activa = true;
        public bool Borrable;          // Suelo que el bug puede borrar.
        public List<SpriteRenderer> Dibujos = new List<SpriteRenderer>();
        public float Borrando = -1f;   // Segundos que lleva parpadeando antes de irse.
    }

    [Header("Piezas comunes")]
    [SerializeField] protected CuboSalto jugador;
    [SerializeField] protected Sprite cuadrado;
    [SerializeField] protected Dialogo dialogo;
    [SerializeField] protected Text contador;
    [SerializeField] protected Sprite fondo;
    [SerializeField] protected Sprite[] moneda = new Sprite[4];

    [Header("Mapa")]
    [Tooltip("Borde izquierdo y derecho del nivel: la cámara no pasa de ahí.")]
    [SerializeField] protected float limiteIzquierdo = -240f;
    [SerializeField] protected float limiteDerecho = 2700f;
    [Tooltip("Si caes por debajo de esto, vuelves al último sitio seguro.")]
    [SerializeField] private float fondoAgujero = -160f;

    public List<Solido> Solidos { get; } = new List<Solido>();
    public CuboSalto Jugador => jugador;
    public float CamaraX { get; private set; }

    protected readonly List<EnemigoSalto> enemigos = new List<EnemigoSalto>();
    protected readonly List<Moneda> monedas = new List<Moneda>();

    // Píxeles que la cámara puede ir más a la izquierda de "limiteIzquierdo"
    // (para el rincón secreto de NivelIslas). Los decorados lejanos siguen
    // contando desde "limiteIzquierdo", así no se mueven de su sitio.
    protected float extraIzquierda;
    private readonly List<(Transform t, float x, float factor)> paralaje = new List<(Transform, float, float)>();
    private Camera camara;
    private SpriteRenderer fundido;

    // ------------------------------------------------------------ lo que pone cada nivel

    // Crea suelo, plataformas, enemigos, monedas y decorados.
    protected abstract void Construir();

    // Lo que pasa al empezar (frases, etc.). Por defecto, nada.
    protected virtual IEnumerator Empezar()
    {
        yield break;
    }

    // Se llama en cada fotograma mientras juegas: aquí cada nivel mira si has
    // llegado a la meta, si empieza el bug...
    protected virtual void Vigilar() { }

    // ------------------------------------------------------------ arranque

    protected virtual void Awake()
    {
        camara = Camera.main;

        // El fondo va pegado a la cámara: siempre se ve igual.
        SpriteRenderer f = Piezas.Crear(fondo, Color.white, -20, camara.transform, "Fondo");
        f.transform.localPosition = new Vector3(0f, 0f, 10f);

        // Un rectángulo negro delante de todo, para los fundidos.
        fundido = Piezas.Crear(cuadrado, new Color(0.08f, 0.07f, 0.11f, 0f), 50, camara.transform, "Fundido");
        fundido.transform.localScale = new Vector3(484f / 4f, 274f / 4f, 1f);
        fundido.transform.localPosition = new Vector3(0f, 0f, 10f);

        Construir();
        contador.gameObject.SetActive(false);
        ColocarCamara();
    }

    // true = este nivel pinta su propio marcador (Salto infinito) y no
    // enseña el contador de monedas de siempre.
    protected bool sinContador;

    private IEnumerator Start()
    {
        jugador.Controlable = false;
        yield return Empezar();
        jugador.Controlable = true;
        contador.gameObject.SetActive(!sinContador);
        EscribirContador();
    }

    // ------------------------------------------------------------ ayudas para construir

    // Añade una caja sólida (sin dibujo). Devuelve la caja por si hay que
    // guardarle sus dibujos.
    protected Solido Caja(Vector2 centro, Vector2 tam, bool borrable = false)
    {
        Solido s = new Solido { Centro = centro, Tam = tam, Borrable = borrable };
        Solidos.Add(s);
        return s;
    }

    // Caja sólida con un rectángulo de color encima.
    protected Solido CajaPintada(Vector2 centro, Vector2 tam, Color color, int orden = 1)
    {
        Solido s = Caja(centro, tam);
        s.Dibujos.Add(DibujoSalto.Rect(cuadrado, transform, centro, tam, color, orden, "Bloque"));
        return s;
    }

    // Un dibujo suelto (decorado, casa, tubo...). Su parte de abajo queda en "pie".
    protected SpriteRenderer Decorado(Sprite sprite, Vector2 pie, int orden)
    {
        SpriteRenderer r = Piezas.Crear(sprite, Color.white, orden, transform, sprite.name);
        Vector2 tam = sprite.rect.size;
        r.transform.position = Piezas.Ajustar(pie + new Vector2(0f, tam.y / 2f), tam);
        return r;
    }

    // Un dibujo del fondo que se mueve más despacio que el mapa: parece que
    // está lejos. factor 0 = pegado al mapa, 1 = pegado a la cámara.
    protected void Lejos(Sprite sprite, Vector2 centro, float factor, int orden)
    {
        SpriteRenderer r = Piezas.Crear(sprite, Color.white, orden, transform, sprite.name);
        r.transform.position = Piezas.Ajustar(centro, sprite.rect.size);
        paralaje.Add((r.transform, centro.x, factor));
    }

    protected Moneda PonerMoneda(Vector2 centro)
    {
        Moneda m = new GameObject("Moneda").AddComponent<Moneda>();
        m.transform.SetParent(transform, false);
        m.Preparar(this, moneda, centro);
        monedas.Add(m);
        return m;
    }

    // Unas monedas en fila encima de "centro" (las suelta un enemigo dorado).
    public void SoltarMonedas(Vector2 centro, int cuantas)
    {
        for (int i = 0; i < cuantas; i++)
        {
            PonerMoneda(centro + new Vector2((i - (cuantas - 1) / 2f) * 12f, 16f));
        }
    }

    // Crea un enemigo apoyado en el suelo (su parte de abajo en "pie").
    public EnemigoSalto PonerEnemigo(EnemigoSalto.Forma forma, Sprite[] dibujos, Vector2 pie, bool miraDerecha, Sprite bala = null)
    {
        EnemigoSalto e = new GameObject("Enemigo").AddComponent<EnemigoSalto>();
        e.transform.SetParent(transform, false);
        e.Preparar(this, forma, dibujos, pie, miraDerecha, bala);
        enemigos.Add(e);
        return e;
    }

    // ------------------------------------------------------------ choques

    // ¿Hay algo sólido en este rectángulo?
    public bool Choca(Vector2 centro, Vector2 tam)
    {
        foreach (Solido s in Solidos)
        {
            if (s.Activa && Piezas.Choca(centro, tam, s.Centro, s.Tam))
            {
                return true;
            }
        }
        return false;
    }

    // La caja sólida que hay justo debajo de un rectángulo (o null).
    public Solido Debajo(Vector2 centro, Vector2 tam)
    {
        Vector2 pie = centro + new Vector2(0f, -tam.y / 2f - 0.5f);
        foreach (Solido s in Solidos)
        {
            if (s.Activa && Piezas.Choca(pie, new Vector2(tam.x, 1f), s.Centro, s.Tam))
            {
                return s;
            }
        }
        return null;
    }

    // Mueve un rectángulo con su velocidad sin dejar que atraviese nada.
    // Avanza de píxel en píxel: primero en horizontal y luego en vertical.
    // Si choca, se para en ese eje. "suelo" = ha chocado cayendo; "pared" =
    // ha chocado de lado.
    public Vector2 Mover(Vector2 pos, Vector2 tam, ref Vector2 vel, float dt, out bool suelo, out bool pared)
    {
        suelo = false;
        pared = false;

        float resto = vel.x * dt;
        while (Mathf.Abs(resto) > 0.0001f)
        {
            float paso = Mathf.Clamp(resto, -1f, 1f);
            Vector2 prueba = pos + new Vector2(paso, 0f);
            if (Choca(prueba, tam))
            {
                vel.x = 0f;
                pared = true;
                break;
            }
            pos = prueba;
            resto -= paso;
        }

        resto = vel.y * dt;
        while (Mathf.Abs(resto) > 0.0001f)
        {
            float paso = Mathf.Clamp(resto, -1f, 1f);
            Vector2 prueba = pos + new Vector2(0f, paso);
            if (Choca(prueba, tam))
            {
                suelo = vel.y < 0f;
                vel.y = 0f;
                break;
            }
            pos = prueba;
            resto -= paso;
        }
        return pos;
    }

    // ------------------------------------------------------------ cada fotograma

    protected virtual void Update()
    {
        // Monedas.
        foreach (Moneda m in monedas)
        {
            if (m != null && Piezas.Choca(jugador.Posicion, jugador.Tam, m.Posicion, Moneda.Tam))
            {
                m.Coger();
                Progreso.SumarMoneda();   // Se guardan para siempre.
                Sonido.Efecto("Moneda");
                EscribirContador();
                AlCogerMoneda();
            }
        }
        monedas.RemoveAll(m => m == null);
        enemigos.RemoveAll(e => e == null);

        // ¿Has caído a un agujero? Vuelves al último sitio seguro.
        if (jugador.Posicion.y < fondoAgujero && jugador.Controlable)
        {
            jugador.Volver();
        }

        if (jugador.Controlable)
        {
            Vigilar();
        }
    }

    // Por si un nivel quiere hacer algo más al coger una moneda (sumar puntos...).
    protected virtual void AlCogerMoneda() { }

    // Se llama justo después de colocar la cámara: para lo que tiene que ir
    // pegado a ella sin temblar (las nubes del Salto infinito).
    protected virtual void TrasCamara() { }

    private void LateUpdate()
    {
        ColocarCamara();
        TrasCamara();
    }

    // La cámara sigue al jugador en horizontal, sin salirse del nivel.
    private void ColocarCamara()
    {
        float x = Mathf.Clamp(jugador.Posicion.x, limiteIzquierdo - extraIzquierda + 240f, limiteDerecho - 240f);
        CamaraX = Mathf.Round(x);
        camara.transform.position = new Vector3(CamaraX, 0f, -10f);
        foreach ((Transform t, float baseX, float factor) in paralaje)
        {
            Vector3 p = t.position;
            p.x = Mathf.Round(baseX + (CamaraX - limiteIzquierdo - 240f) * factor);
            t.position = p;
        }
    }

    // ¿Está esto cerca de la pantalla? Los enemigos lejanos no se mueven.
    public bool CercaDeLaPantalla(Vector2 punto, float margen = 60f)
    {
        return Mathf.Abs(punto.x - CamaraX) < 240f + margen;
    }

    private void EscribirContador()
    {
        contador.text = "x" + Progreso.Monedas;   // Todas las que llevas en el juego.
    }

    // ------------------------------------------------------------ fundidos

    protected IEnumerator Fundir(float desde, float hasta, float segundos)
    {
        for (float t = 0f; t < segundos; t += Time.deltaTime)
        {
            SetFundido(Mathf.Lerp(desde, hasta, t / segundos));
            yield return null;
        }
        SetFundido(hasta);
    }

    protected void SetFundido(float a)
    {
        Color c = fundido.color;
        c.a = a;
        fundido.color = c;
    }

    // Unos trocitos que salen volando (enemigo aplastado, moneda que cambia...).
    public void Trocitos(Vector2 centro, Color color, int cuantos)
    {
        for (int k = 0; k < cuantos; k++)
        {
            SpriteRenderer r = Piezas.Crear(cuadrado, color, 5, transform, "Trocito");
            r.transform.localScale = new Vector3(0.5f, 0.5f, 1f);
            float a = (k + 0.5f) * Mathf.PI * 2f / cuantos;
            Vector2 v = new Vector2(Mathf.Cos(a) * 70f, 60f + Mathf.Sin(a) * 50f);
            r.gameObject.AddComponent<Trozo>().Lanzar(centro, v, new Vector2(2f, 2f), 0.6f, -300f);
        }
    }

    public Sprite Cuadrado => cuadrado;
}
