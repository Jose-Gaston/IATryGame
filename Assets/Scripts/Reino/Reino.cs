using System.Collections;              // IEnumerator, para las corrutinas
using System.Collections.Generic;      // List
using UnityEngine;                     // Lo básico de Unity
using UnityEngine.SceneManagement;     // SceneManager, para cambiar de escena
using UnityEngine.UI;                  // Text

// Reino: la aventura vista desde arriba. Es una sola escena con 4 salas que
// caben cada una en la pantalla (480 x 270):
//   1. La espada (fuera): el pingüino y la espada clavada en la piedra.
//   2. El prado (fuera): los primeros monstruos y la entrada a la cueva.
//   3. La cueva (dentro): enemigos con bugs. Al vencerlos sale una llave
//      que abre la puerta del fondo.
//   4. El miniboss: un gólem de piedra que con media vida se llena de bugs.
//
// Cada sala tiene un fondo dibujado (Fondo_SalaN.png) y un texto con sus
// rectángulos sólidos (Choques_SalaN.txt). Como en el resto del juego, no se
// usa la física de Unity: los choques son cuentas con rectángulos.
//
// Las coordenadas de los dibujos están en píxeles de la imagen (0,0 arriba a la
// izquierda). Img(x, y) las pasa al mundo (0,0 en el centro y la y hacia arriba).
//
// En el modo minijuegos, Reino es "por oleadas": una sola sala, el prado libre,
// y el script Oleadas se encarga de todo lo demás (ver Oleadas.cs).

public class Reino : MonoBehaviour
{
    // Un rectángulo sólido. "Que" dice qué es (borde, roca, puerta...).
    public class Caja
    {
        public Vector2 Centro;
        public Vector2 Tam;
        public string Que;
    }

    [Header("Piezas comunes")]
    [SerializeField] private CuboReino jugador;
    [SerializeField] private Sprite cuadrado;
    [SerializeField] private Dialogo dialogo;
    [SerializeField] private Text contador;

    [Header("Salas (1 a 4)")]
    [SerializeField] private Sprite[] fondos = new Sprite[4];
    [SerializeField] private TextAsset[] choques = new TextAsset[4];

    [Header("Sala 1")]
    [SerializeField] private Sprite pinguino;
    [SerializeField] private Sprite espadaClavada;

    [Header("Sala 2: enemigos de Salto")]
    [SerializeField] private Sprite[] gominola = new Sprite[2];
    [SerializeField] private Sprite[] escarabajo = new Sprite[2];
    [SerializeField] private Sprite[] caracol = new Sprite[2];
    [SerializeField] private Sprite perla;
    [SerializeField] private Sprite arbusto;

    [Header("Sala 3: enemigos del Laberinto y de Enjambre")]
    [SerializeField] private Sprite[] errorRojo = new Sprite[4];
    [SerializeField] private Sprite[] errorAzul = new Sprite[4];
    [SerializeField] private Sprite[] errorOcre = new Sprite[4];
    [SerializeField] private Sprite[] polillaVerde = new Sprite[2];
    [SerializeField] private Sprite[] polillaRoja = new Sprite[2];
    [SerializeField] private Sprite[] escarabajoAzul = new Sprite[2];
    [SerializeField] private Sprite aviso;
    [SerializeField] private Sprite puerta;
    [SerializeField] private Sprite llave;

    [Header("Sala 4: el gólem")]
    [SerializeField] private Sprite[] golem = new Sprite[2];
    [SerializeField] private Sprite[] golemBug = new Sprite[2];
    [SerializeField] private Sprite marcaGrande;
    [SerializeField] private Sprite marcaPiedra;
    [SerializeField] private Sprite piedra;

    [Header("Secreto: el pez del estanque")]
    [Tooltip("El pez escondido en el estanque de la sala 1 (sin brillo: es secreto).")]
    [SerializeField] private Sprite pez;
    [Tooltip("Lo que te da el pingüino por el pez (una sola vez para siempre).")]
    [SerializeField] private int premioPez = 500;

    [Header("Interfaz")]
    [SerializeField] private Sprite[] moneda = new Sprite[4];

    [Header("Frases")]
    [TextArea] [SerializeField] private string frasePinguino =
        "No me preguntes qué hago aquí, yo tampoco lo sé. ¿Has visto esa espada? ¡Está guapa!";
    [TextArea] [SerializeField] private string frasePinguino2 =
        "Oye, ¿no tendrás un pescaíto por ahí para mí que te sobre, no?";
    [TextArea] [SerializeField] private string fraseSinEspada =
        "¿Dónde vas, tronqui? ¡Pilla la espada con ESPACIO!";
    [TextArea] [SerializeField] private string fraseEspada = "¡Epa! ¡Siento el poder!";
    [TextArea] [SerializeField] private string fraseUsaEspada = "¡Dale con ESPACIO para usarla!";
    // En el móvil no hay tecla espacio: las mismas frases, sin nombrarla.
    [TextArea] [SerializeField] private string fraseSinEspadaMovil = "¿Dónde vas, tronqui? ¡Pilla la espada!";
    [TextArea] [SerializeField] private string fraseUsaEspadaMovil = "¡Dale al botón para usarla!";
    [TextArea] [SerializeField] private string frasePez = "Gracias colega, toma esto";
    [TextArea] [SerializeField] private string fraseVirus =
        "Esta es la última prueba. Si la superas, te las verás conmigo, y te aseguro que no quieres eso.";
    [TextArea] [SerializeField] private string fraseProtagonista = "¿Pero tengo algún tipo de opción?";

    [SerializeField] private string escenaSiguiente = "08_Jefe";

    [Header("Enemigos")]
    [Tooltip("Si ningún enemigo te persigue, cada cuántos segundos (mín. y máx.) uno te elige.")]
    [SerializeField] private Vector2 esperaElegir = new Vector2(2f, 4f);
    [Tooltip("Cada cuántos segundos salta un enemigo de la cueva (el bug).")]
    [SerializeField] private float esperaSalto = 3f;
    [Tooltip("Cada cuántos segundos aparece una copia falsa en la cueva.")]
    [SerializeField] private float esperaFantasma = 5f;
    [Tooltip("Un enemigo nunca salta a menos de esta distancia de ti.")]
    [SerializeField] private float zonaSegura = 60f;

    // ---- Lo que hay en la sala actual
    public List<Caja> Solidos { get; } = new List<Caja>();
    public CuboReino Jugador => jugador;
    public Sprite Cuadrado => cuadrado;
    public bool Jugando => jugador.Controlable;
    public int Sala { get; private set; }
    // El modo por oleadas (solo en minijuegos; null en la historia).
    public Oleadas Oleadas { get; private set; }
    // Un jefe nuevo de las oleadas (Rey Slime, Espantapájaros...), si hay uno.
    public JefeOleada JefeOleada { get; set; }
    public List<EnemigoReino> Enemigos => enemigos;
    public List<MonedaReino> Monedas => monedas;
    public Transform Raiz => raiz;
    public Sprite MarcaGrande => marcaGrande;
    public Sprite MarcaPiedra => marcaPiedra;
    public Sprite Piedra => piedra;
    public Sprite Aviso => aviso;
    public Sprite Perla => perla;
    public Text Contador => contador;
    public Dialogo Dialogo => dialogo;

    // Cada golpe (tajo, flecha, rayo...) lleva un número distinto: así a cada
    // enemigo solo le da una vez cada golpe.
    private static int golpes;
    public int NuevoGolpe() { return ++golpes; }

    private readonly List<EnemigoReino> enemigos = new List<EnemigoReino>();
    private readonly List<MonedaReino> monedas = new List<MonedaReino>();
    private readonly List<SpriteRenderer> arbustos = new List<SpriteRenderer>();
    private readonly List<BalaReino> balas = new List<BalaReino>();
    private Transform raiz;            // Todo lo de la sala cuelga de aquí: al cambiar, se borra entero.
    private Camera camara;
    private SpriteRenderer fondo;
    private SpriteRenderer fundido;
    private Bocadillo bocadillo;
    private Vector2 entrada;           // Dónde apareces en esta sala (para volver si te vencen).
    private float elegir, salto, fantasma, temblor;
    private bool cambiando;

    // Sala 1
    private SpriteRenderer espada;
    private Caja salidaCerrada;
    private SpriteRenderer dibujoPinguino;
    private bool pinguinoHablo;
    private float avisoUsar;           // Segundos que le quedan al consejo de "dale con ESPACIO".
    private float avisoPez;            // Segundos que le quedan al "gracias" por el pez.
    private SpriteRenderer dibujoPez;  // El pez en el agua (null si ya lo has cogido).
    private bool llevasPez;            // ¿Lo llevas encima para dárselo al pingüino?
    private float avisoSalida;         // Segundos que le quedan al aviso de "pilla la espada".
    // Sala 3
    private SpriteRenderer dibujoPuerta, dibujoLlave;
    private Caja cajaPuerta;
    private Vector2 posLlave;
    // Sala 4
    private GolemReino jefe;
    private bool frasesJefeDichas;

    // Pasa de coordenadas de la imagen de la sala a coordenadas del mundo.
    public static Vector2 Img(float x, float y)
    {
        return new Vector2(x - 240f, 135f - y);
    }

    // Orden de dibujo según la altura: lo que está más abajo tapa a lo de arriba.
    public static int Orden(float y)
    {
        return 200 - Mathf.RoundToInt(y);
    }

    // ------------------------------------------------------------ arranque

    private void Awake()
    {
        camara = Camera.main;

        // El fondo de la sala va pegado a la cámara.
        fondo = Piezas.Crear(fondos[0], Color.white, -20, camara.transform, "Fondo");
        fondo.transform.localPosition = new Vector3(0f, 0f, 10f);

        fundido = Piezas.Crear(cuadrado, new Color(0.08f, 0.07f, 0.11f, 1f), 500, camara.transform, "Fundido");
        fundido.transform.localScale = new Vector3(484f / 4f, 274f / 4f, 1f);
        fundido.transform.localPosition = new Vector3(0f, 0f, 10f);

        // Los corazones, arriba a la izquierda, los dibuja AvisoVidas (como en
        // todos los mundos). Debajo va el contador de monedas.
        icono = Piezas.Crear(moneda[0], Color.white, 400, camara.transform, "IconoMoneda");
        icono.transform.localPosition = new Vector3(-240f + 8f + 3f, 135f - 18f - 4f, 10f);

        // El contador de monedas, al lado del icono.
        RectTransform rt = contador.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(17f, -16f);
        rt.sizeDelta = new Vector2(60f, 14f);
        contador.alignment = TextAnchor.UpperLeft;
        EscribirContador();

        bocadillo = Bocadillo.Crear(contador.transform.parent, contador.font);

        // La frase del virus es larga: arriba, en dos líneas, sin tapar al gólem.
        dialogo.VirusArriba(300f);
        jugador.Controlable = false;
    }

    private SpriteRenderer icono;   // El icono de la moneda, junto al contador.

    private IEnumerator Start()
    {
        // Modo minijuegos: Pesca (en un estanque grande, Pesca.cs) y Burbujas
        // (bajo el cielo de Salto, Burbujas.cs). Aquí no se mueve el cubo ni
        // se ve el contador de monedas de siempre: cada uno pinta lo suyo.
        if (Minijuegos.Modo("Pesca") || Minijuegos.Modo("Burbujas"))
        {
            jugador.Visible = false;
            contador.gameObject.SetActive(false);
            icono.enabled = false;
            if (Minijuegos.Modo("Pesca"))
            {
                Pesca pesca = gameObject.AddComponent<Pesca>();
                pesca.Preparar(this);
                yield return Fundir(1f, 0f, 0.6f);
                pesca.Empezar();
            }
            else
            {
                Burbujas burbujas = gameObject.AddComponent<Burbujas>();
                burbujas.Preparar(this);
                yield return Fundir(1f, 0f, 0.6f);
                burbujas.Empezar();
            }
            yield break;
        }

        // Modo minijuegos: Reino por oleadas en el prado libre.
        if (Minijuegos.En(5))
        {
            jugador.TieneEspada = true;
            CargarPrado();
            Oleadas = gameObject.AddComponent<Oleadas>();
            Oleadas.Preparar(this);
            yield return Fundir(1f, 0f, 0.6f);
            jugador.Controlable = true;
            Oleadas.Empezar();
            yield break;
        }

        // En el reto del jefe final empiezas directamente en la cueva, con la
        // espada y sin frases: el gólem ya viene con todos sus bugs.
        if (Reto.En(6))
        {
            jugador.TieneEspada = true;
            frasesJefeDichas = true;
            CargarSala(4, Img(240f, 236f));
            yield return Fundir(1f, 0f, 0.6f);
            yield break;
        }

        // Sales del tubo de Salto, abajo a la izquierda de la sala 1.
        Vector2 tubo = Img(70f, 230f);
        CargarSala(1, tubo);
        jugador.Visible = false;
        yield return Fundir(1f, 0f, 0.8f);
        jugador.Visible = true;
        for (float t = 0f; t < 0.5f; t += Time.deltaTime)
        {
            jugador.Colocar(tubo + new Vector2(0f, 18f * Piezas.Suave(t / 0.5f)));
            yield return null;
        }
        jugador.Colocar(tubo + new Vector2(0f, 18f));
        entrada = jugador.Posicion;
        jugador.Controlable = true;
    }

    // ------------------------------------------------------------ salas

    private void CargarSala(int n, Vector2 donde)
    {
        // Borramos todo lo de la sala anterior.
        if (raiz != null)
        {
            Destroy(raiz.gameObject);
        }
        raiz = new GameObject("Sala" + n).transform;
        raiz.SetParent(transform, false);
        Solidos.Clear();
        enemigos.Clear();
        monedas.Clear();
        arbustos.Clear();
        balas.Clear();
        bocadillo.Ocultar();
        jefe = null;

        Sala = n;
        entrada = donde;
        fondo.sprite = fondos[n - 1];
        LeerChoques(choques[n - 1]);
        jugador.Colocar(donde);
        jugador.Mirar(n == 1 ? Vector2.up : (n == 2 ? Vector2.right : Vector2.up));
        elegir = Random.Range(esperaElegir.x, esperaElegir.y);
        salto = esperaSalto;
        fantasma = esperaFantasma;

        if (n == 1) Sala1();
        else if (n == 2) Sala2();
        else if (n == 3) Sala3();
        else Sala4();
    }

    // El prado de las oleadas: sin árboles, piedras ni agua. Solo el muro de
    // arriba (por su arco entran los enemigos) y los bordes de la pantalla.
    private void CargarPrado()
    {
        raiz = new GameObject("Prado").transform;
        raiz.SetParent(transform, false);
        Solidos.Clear();
        Sala = 5;
        Sprite prado = Resources.Load<Sprite>("ReinoOleadas/Fondo");
        if (prado != null)
        {
            fondo.sprite = prado;
        }
        PonerCaja(Img(240f, 37f), new Vector2(480f, 76f), "muro");
        PonerCaja(Img(-10f, 135f), new Vector2(20f, 300f), "borde");
        PonerCaja(Img(490f, 135f), new Vector2(20f, 300f), "borde");
        PonerCaja(Img(240f, 278f), new Vector2(520f, 20f), "borde");
        entrada = Img(240f, 180f);
        jugador.Colocar(entrada);
        jugador.Mirar(Vector2.up);
    }

    // Un gólem para las oleadas, con sus dibujos de color y su vida.
    public GolemReino PonerGolem(Sprite[] dibujos, Sprite[] conBug, Vector2 pos, int vida)
    {
        GolemReino g = new GameObject("Golem").AddComponent<GolemReino>();
        g.transform.SetParent(raiz, false);
        g.Preparar(this, dibujos, conBug, marcaGrande, marcaPiedra, piedra, pos, vida);
        jefe = g;
        return g;
    }

    // Lee "x y ancho alto qué" por línea, en píxeles de la imagen.
    private void LeerChoques(TextAsset texto)
    {
        foreach (string linea in texto.text.Split('\n'))
        {
            string l = linea.Trim();
            if (l.Length == 0 || l.StartsWith("#"))
            {
                continue;
            }
            string[] p = l.Split(' ');
            float x = float.Parse(p[0]), y = float.Parse(p[1]);
            float w = float.Parse(p[2]), h = float.Parse(p[3]);
            PonerCaja(Img(x + w / 2f, y + h / 2f), new Vector2(w, h), p.Length > 4 ? p[4] : "");
        }
    }

    private Caja PonerCaja(Vector2 centro, Vector2 tam, string que)
    {
        Caja c = new Caja { Centro = centro, Tam = tam, Que = que };
        Solidos.Add(c);
        return c;
    }

    // Un dibujo de la sala colocado por su centro.
    private SpriteRenderer Dibujo(Sprite s, Vector2 centro, int orden, string nombre)
    {
        SpriteRenderer r = Piezas.Crear(s, Color.white, orden, raiz, nombre);
        r.transform.position = Piezas.Ajustar(centro, s.rect.size);
        return r;
    }

    private void Sala1()
    {
        // El pingüino de tu habitación (el peluche de Salto), al lado de la piedra.
        Vector2 centroPinguino = Img(291f, 128f);
        dibujoPinguino = Dibujo(pinguino, centroPinguino, Orden(Img(0f, 146f).y), "Pinguino");

        // El pez secreto, quieto en el estanque. Sin brillo ni nada: si no lo
        // buscas, no lo ves. Solo una vez para siempre (PlayerPrefs).
        if (pez != null && !llevasPez && PlayerPrefs.GetInt(ClavePez, 0) == 0)
        {
            dibujoPez = Dibujo(pez, Img(400.5f, 220.5f), Orden(Img(0f, 199f).y), "Pez");
        }

        // La espada clavada: su punta queda dentro de la piedra.
        if (!jugador.TieneEspada)
        {
            espada = Dibujo(espadaClavada, Img(240.5f, 115.5f), Orden(Img(0f, 141f).y), "Espada");
            // Sin espada no se sale: hay un "muro" invisible en la salida.
            salidaCerrada = PonerCaja(Img(470f, 143f), new Vector2(30f, 80f), "salida");
        }
    }

    private void Sala2()
    {
        PonerEnemigo(EnemigoReino.Tipo.Andante, gominola, Img(190f, 150f), 1, 34f, new Color32(255, 143, 196, 255));
        PonerEnemigo(EnemigoReino.Tipo.Andante, gominola, Img(250f, 200f), 1, 34f, new Color32(255, 143, 196, 255));
        PonerEnemigo(EnemigoReino.Tipo.Andante, escarabajo, Img(370f, 205f), 2, 30f, new Color32(111, 214, 176, 255));
        PonerEnemigo(EnemigoReino.Tipo.Andante, gominola, Img(300f, 225f), 1, 34f, new Color32(255, 143, 196, 255));
        PonerEnemigo(EnemigoReino.Tipo.Tirador, caracol, Img(430f, 170f), 2, 24f, new Color32(155, 127, 196, 255));

        // Matas de hierba que se cortan con la espada (a veces sueltan una moneda).
        Random.State antes = Random.state;
        Random.InitState(7);
        for (int i = 0; i < 16; i++)
        {
            Vector2 p = Img(Random.Range(330f, 460f), Random.Range(140f, 250f));
            if (Choca(p, new Vector2(12f, 8f)))
            {
                continue;
            }
            arbustos.Add(Dibujo(arbusto, p + new Vector2(0f, 4f), Orden(p.y), "Arbusto"));
        }
        Random.state = antes;
    }

    private void Sala3()
    {
        PonerEnemigo(EnemigoReino.Tipo.Andante, errorRojo, Img(150f, 130f), 2, 36f, new Color32(196, 90, 74, 255));
        PonerEnemigo(EnemigoReino.Tipo.Andante, errorAzul, Img(320f, 190f), 2, 36f, new Color32(90, 134, 160, 255));
        PonerEnemigo(EnemigoReino.Tipo.Andante, errorOcre, Img(260f, 110f), 2, 36f, new Color32(201, 138, 63, 255));
        PonerEnemigo(EnemigoReino.Tipo.Volador, polillaVerde, Img(190f, 90f), 1, 46f, new Color32(111, 154, 90, 255));
        PonerEnemigo(EnemigoReino.Tipo.Volador, polillaRoja, Img(380f, 140f), 1, 46f, new Color32(196, 90, 74, 255));
        PonerEnemigo(EnemigoReino.Tipo.Andante, escarabajoAzul, Img(100f, 180f), 3, 26f, new Color32(90, 134, 160, 255));

        // La puerta del fondo, cerrada con candado hasta que tengas la llave.
        dibujoPuerta = Dibujo(puerta, Img(240f, 36f), Orden(Img(0f, 54f).y), "Puerta");
        cajaPuerta = PonerCaja(Img(240f, 36f), new Vector2(36f, 40f), "puerta");
        dibujoLlave = null;
    }

    private void Sala4()
    {
        jefe = new GameObject("Golem").AddComponent<GolemReino>();
        jefe.transform.SetParent(raiz, false);
        jefe.Preparar(this, golem, golemBug, marcaGrande, marcaPiedra, piedra, Img(240f, 118f));
        StartCoroutine(EmpezarJefe());
    }

    private IEnumerator EmpezarJefe()
    {
        jugador.Controlable = false;
        if (!frasesJefeDichas)
        {
            yield return new WaitForSeconds(0.6f);
            yield return dialogo.Virus(fraseVirus);
            yield return dialogo.Protagonista(fraseProtagonista);
            frasesJefeDichas = true;
        }
        else
        {
            yield return new WaitForSeconds(0.4f);
        }
        jugador.Controlable = true;
        jefe.Empezar();
    }

    public EnemigoReino PonerEnemigo(EnemigoReino.Tipo tipo, Sprite[] dibujos, Vector2 pos, int vida, float velocidad, Color color, bool falso = false)
    {
        EnemigoReino e = new GameObject(falso ? "Copia" : "Enemigo").AddComponent<EnemigoReino>();
        e.transform.SetParent(raiz, false);
        e.Preparar(this, tipo, dibujos, pos, vida, velocidad, color, falso, perla);
        enemigos.Add(e);
        return e;
    }

    // ------------------------------------------------------------ cada fotograma

    private void Update()
    {
        enemigos.RemoveAll(e => e == null);
        monedas.RemoveAll(m => m == null);
        balas.RemoveAll(b => b == null);

        // Monedas.
        foreach (MonedaReino m in monedas)
        {
            if (Piezas.Choca(jugador.Posicion, jugador.Tam + new Vector2(4f, 8f), m.Posicion, new Vector2(6f, 8f)))
            {
                Trocitos(m.Posicion + new Vector2(0f, 6f), MonedaReino.ColorBrillo, 4);
                m.Coger();
                Progreso.SumarMoneda();   // Se guardan para siempre.
                Sonido.Efecto("Moneda");
                EscribirContador();
            }
        }

        if (!Jugando || cambiando)
        {
            return;
        }

        Elegir();
        if (Sala == 1) VigilarSala1();
        else if (Sala == 2) VigilarSala2();
        else if (Sala == 3) VigilarSala3();
    }

    // Los enemigos solo te persiguen si estás cerca. Si ninguno te persigue,
    // de vez en cuando uno al azar te "elige" y va a por ti.
    private void Elegir()
    {
        bool alguno = false;
        List<EnemigoReino> reales = new List<EnemigoReino>();
        foreach (EnemigoReino e in enemigos)
        {
            if (e.Falso)
            {
                continue;
            }
            reales.Add(e);
            if (e.Persigue)
            {
                alguno = true;
            }
        }
        if (alguno || reales.Count == 0)
        {
            return;
        }
        elegir -= Time.deltaTime;
        if (elegir <= 0f)
        {
            elegir = Random.Range(esperaElegir.x, esperaElegir.y);
            reales[Random.Range(0, reales.Count)].Elegir();
        }
    }

    // ¿Tienes al alcance de la mano el pez o la espada clavada?
    // El pez, desde cualquier punto de la orilla (la de la izquierda queda a 54).
    private bool PezCerca => dibujoPez != null && Vector2.Distance(jugador.Posicion, Img(400f, 220f)) < 62f;
    private bool EspadaCerca => espada != null && Vector2.Distance(jugador.Posicion, Img(240f, 140f)) < 30f;

    // En el móvil, la mano parpadea cuando hay algo que coger (la sala 1 es la
    // única con cosas para coger).
    public bool AlgoQueCoger => Sala == 1 && (PezCerca || EspadaCerca);

    private void VigilarSala1()
    {
        Vector2 yo = jugador.Posicion;

        // El pingüino habla cuando te acercas. Lo que dice depende de si ya
        // tienes la espada.
        // Si intentas irte sin la espada, la salida está cerrada y el pingüino
        // te lo dice durante unos segundos, estés donde estés.
        if (!jugador.TieneEspada && yo.x > Img(440f, 0f).x)
        {
            avisoSalida = 3.5f;
        }
        if (avisoSalida > 0f)
        {
            avisoSalida -= Time.deltaTime;
        }

        if (avisoUsar > 0f) avisoUsar -= Time.deltaTime;
        if (avisoPez > 0f) avisoPez -= Time.deltaTime;

        // ¿Estás en la orilla, junto al pez, y pulsas? Lo pescas.
        if (jugador.Pulso && PezCerca)
        {
            Trocitos(dibujoPez.transform.position, new Color32(255, 154, 60, 255), 6);
            Destroy(dibujoPez.gameObject);
            dibujoPez = null;
            llevasPez = true;
        }

        float aPinguino = Vector2.Distance(yo, Img(291f, 140f));

        // ¿Le llevas el pez al pingüino? Te lo cambia por un buen puñado de monedas.
        if (llevasPez && aPinguino < 45f)
        {
            llevasPez = false;
            PlayerPrefs.SetInt(ClavePez, 1);
            PlayerPrefs.Save();
            Progreso.SumarMonedas(premioPez);   // Un regalo fijo: no depende de la dificultad.
            Sonido.Efecto("PowerUp");
            EscribirContador();
            avisoPez = 4f;
            StartCoroutine(TextoFlotante("+" + premioPez + "gold", yo + new Vector2(0f, 18f)));
        }

        if (avisoPez > 0f)
        {
            bocadillo.Decir(frasePez, Img(291f, 104f));
        }
        else if (avisoUsar > 0f)
        {
            bocadillo.Decir(ControlesMovil.Activo ? fraseUsaEspadaMovil : fraseUsaEspada, Img(291f, 104f));
        }
        else if (avisoSalida > 0f)
        {
            bocadillo.Decir(ControlesMovil.Activo ? fraseSinEspadaMovil : fraseSinEspada, Img(291f, 104f));
        }
        else if (aPinguino < 90f)
        {
            bocadillo.Decir(jugador.TieneEspada ? frasePinguino2 : frasePinguino, Img(291f, 104f));
        }
        else
        {
            bocadillo.Ocultar();
        }

        // ¿Estás junto a la espada y pulsas? Es tuya.
        if (jugador.Pulso && EspadaCerca)
        {
            avisoSalida = 0f;
            StartCoroutine(CogerEspada());
        }

        // ¿Sales por la derecha? Al prado.
        if (yo.x > 232f)
        {
            StartCoroutine(Cambiar(2, Img(14f, 198f)));
        }
    }

    private IEnumerator CogerEspada()
    {
        jugador.Controlable = false;
        bocadillo.Ocultar();
        Vector2 donde = espada.transform.position;
        // La espada sube y brilla antes de ser tuya.
        for (float t = 0f; t < 0.6f; t += Time.deltaTime)
        {
            espada.transform.position = Piezas.Ajustar(donde + new Vector2(0f, 14f * Piezas.Suave(t / 0.6f)), espada.sprite.rect.size);
            yield return null;
        }
        Trocitos(espada.transform.position, new Color32(255, 240, 160, 255), 12);
        Destroy(espada.gameObject);
        espada = null;
        jugador.TieneEspada = true;
        jugador.Mirar(Vector2.down);
        Solidos.Remove(salidaCerrada);
        yield return dialogo.Protagonista(fraseEspada);
        jugador.Controlable = true;

        // El pingüino te explica cómo se usa (y en el móvil se ilumina el botón).
        avisoUsar = 5f;
        ControlesMovil.Resaltar(ControlesMovil.Boton.Ataque, 5f);
    }

    private const string ClavePez = "PezPinguino";

    // Un texto que sube un poco y se desvanece (el "+500gold" encima de ti).
    public IEnumerator TextoFlotante(string que, Vector2 donde)
    {
        GameObject o = new GameObject("TextoFlotante");
        o.transform.SetParent(contador.transform.parent, false);
        Text t = o.AddComponent<Text>();
        t.font = contador.font;
        t.fontSize = contador.fontSize;
        t.color = new Color32(255, 226, 122, 255);
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.text = que;
        Shadow sombra = o.AddComponent<Shadow>();
        sombra.effectColor = new Color(0f, 0f, 0f, 0.8f);
        sombra.effectDistance = new Vector2(1f, -1f);
        RectTransform rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);   // (0,0) en el centro, como el mundo.
        rt.sizeDelta = new Vector2(120f, 14f);
        for (float k = 0f; k < 2f; k += Time.deltaTime)
        {
            rt.anchoredPosition = new Vector2(Mathf.Round(donde.x), Mathf.Round(donde.y + 12f * k));
            t.color = new Color(t.color.r, t.color.g, t.color.b, k < 1.4f ? 1f : 1f - (k - 1.4f) / 0.6f);
            yield return null;
        }
        Destroy(o);
    }

    private void VigilarSala2()
    {
        Vector2 yo = jugador.Posicion;
        if (yo.x < -236f)
        {
            StartCoroutine(Cambiar(1, Img(448f, 142f)));
        }
        else if (yo.y > Img(0f, 80f).y && Mathf.Abs(yo.x - Img(300f, 0f).x) < 20f)
        {
            StartCoroutine(Cambiar(3, Img(240f, 238f)));
        }
    }

    private void VigilarSala3()
    {
        float dt = Time.deltaTime;
        List<EnemigoReino> reales = enemigos.FindAll(e => !e.Falso);

        // El bug 1: cada pocos segundos uno salta a otro sitio, con aviso.
        salto -= dt;
        if (salto <= 0f && reales.Count > 0)
        {
            salto = esperaSalto;
            EnemigoReino e = reales[Random.Range(0, reales.Count)];
            if (!e.Saltando && SitioLibre(out Vector2 destino))
            {
                e.SaltarA(destino, aviso);
            }
        }

        // El bug 2: copias falsas que se rompen al tocarlas.
        fantasma -= dt;
        if (fantasma <= 0f && reales.Count > 0)
        {
            fantasma = esperaFantasma;
            EnemigoReino e = reales[Random.Range(0, reales.Count)];
            Vector2 p = e.Posicion + Random.insideUnitCircle.normalized * 22f;
            if (!Choca(p, new Vector2(10f, 6f)))
            {
                PonerEnemigo(e.TipoEnemigo, e.Dibujos, p, 1, e.Velocidad * 1.2f, e.ColorTrozos, true);
            }
        }

        // ¿Ya no queda nadie? Aparece la llave donde cayó el último.
        if (reales.Count == 0 && dibujoLlave == null && dibujoPuerta != null)
        {
            dibujoLlave = Dibujo(llave, posLlave + new Vector2(0f, 6f), Orden(posLlave.y), "Llave");
            Trocitos(posLlave + new Vector2(0f, 6f), new Color32(255, 240, 160, 255), 8);
        }

        // Coger la llave abre la puerta.
        if (dibujoLlave != null && Vector2.Distance(jugador.Posicion, posLlave) < 12f)
        {
            Trocitos(dibujoLlave.transform.position, new Color32(242, 193, 78, 255), 8);
            Destroy(dibujoLlave.gameObject);
            dibujoLlave = null;
            Trocitos(dibujoPuerta.transform.position, new Color32(138, 90, 52, 255), 16);
            Destroy(dibujoPuerta.gameObject);
            dibujoPuerta = null;
            Solidos.Remove(cajaPuerta);
        }

        // Por la puerta abierta, a la sala del gólem.
        if (dibujoPuerta == null && jugador.Posicion.y > Img(0f, 62f).y && Mathf.Abs(jugador.Posicion.x) < 14f)
        {
            StartCoroutine(Cambiar(4, Img(240f, 236f)));
        }
    }

    // Un sitio de la cueva donde no hay nada sólido y que no está pegado a ti.
    private bool SitioLibre(out Vector2 p)
    {
        for (int i = 0; i < 30; i++)
        {
            p = Img(Random.Range(40f, 440f), Random.Range(80f, 245f));
            if (!Choca(p, new Vector2(14f, 10f)) && Vector2.Distance(p, jugador.Posicion) >= zonaSegura)
            {
                return true;
            }
        }
        p = Vector2.zero;
        return false;
    }

    private IEnumerator Cambiar(int sala, Vector2 donde)
    {
        cambiando = true;
        jugador.Controlable = false;
        bocadillo.Ocultar();
        yield return Fundir(0f, 1f, 0.3f);
        CargarSala(sala, donde);
        yield return Fundir(1f, 0f, 0.3f);
        cambiando = false;
        // En la sala del gólem manda EmpezarJefe.
        if (sala != 4)
        {
            jugador.Controlable = true;
        }
    }

    // ------------------------------------------------------------ choques

    public bool Choca(Vector2 centro, Vector2 tam)
    {
        foreach (Caja c in Solidos)
        {
            if (Piezas.Choca(centro, tam, c.Centro, c.Tam))
            {
                return true;
            }
        }
        return false;
    }

    // Mueve un rectángulo sin atravesar nada, de píxel en píxel: primero en
    // horizontal y luego en vertical (así se desliza por las paredes).
    public Vector2 Mover(Vector2 pos, Vector2 tam, Vector2 desplazamiento, out bool choco)
    {
        choco = false;
        float resto = desplazamiento.x;
        while (Mathf.Abs(resto) > 0.0001f)
        {
            float paso = Mathf.Clamp(resto, -1f, 1f);
            Vector2 prueba = pos + new Vector2(paso, 0f);
            if (Choca(prueba, tam)) { choco = true; break; }
            pos = prueba;
            resto -= paso;
        }
        resto = desplazamiento.y;
        while (Mathf.Abs(resto) > 0.0001f)
        {
            float paso = Mathf.Clamp(resto, -1f, 1f);
            Vector2 prueba = pos + new Vector2(0f, paso);
            if (Choca(prueba, tam)) { choco = true; break; }
            pos = prueba;
            resto -= paso;
        }
        return pos;
    }

    // ------------------------------------------------------------ la espada

    // La llama el cubo mientras dura el tajo. "golpe" es un número que cambia
    // en cada tajo: así cada enemigo solo se lleva un golpe por tajo.
    public void Golpear(Vector2 centro, Vector2 tam, int golpe, int dano = 1)
    {
        foreach (EnemigoReino e in enemigos.ToArray())
        {
            if (e != null && Piezas.Choca(centro, tam, e.Posicion + new Vector2(0f, 4f), e.Tam + new Vector2(0f, 8f)))
            {
                e.Herir(centro, golpe, dano);
            }
        }
        foreach (SpriteRenderer a in arbustos.ToArray())
        {
            Vector2 p = (Vector2)a.transform.position - new Vector2(0f, 4f);
            if (Piezas.Choca(centro, tam, p, new Vector2(12f, 10f)))
            {
                Trocitos(a.transform.position, new Color32(79, 179, 80, 255), 8);
                arbustos.Remove(a);
                Destroy(a.gameObject);
                if (Random.value < 0.3f)
                {
                    SoltarMoneda(p);
                }
            }
        }
        foreach (BalaReino b in balas.ToArray())
        {
            if (b != null && Piezas.Choca(centro, tam, b.Posicion, new Vector2(4f, 4f)))
            {
                Destroy(b.gameObject);
            }
        }
        if (jefe != null)
        {
            jefe.Herir(centro, tam, golpe, dano);
        }
        if (JefeOleada != null)
        {
            JefeOleada.Herir(centro, tam, golpe, dano);
        }
    }

    // ------------------------------------------------------------ lo que avisan los demás

    public void EnemigoVencido(EnemigoReino e)
    {
        Trocitos(e.Posicion + new Vector2(0f, 5f), e.ColorTrozos, e.Falso ? 6 : 10);
        if (Oleadas != null)
        {
            // En las oleadas, lo que suelta y los puntos los decide Oleadas.
            enemigos.Remove(e);
            Oleadas.EnemigoMuerto(e);
            Destroy(e.gameObject);
            return;
        }
        if (!e.Falso)
        {
            posLlave = e.Posicion;
            if (Random.value < 0.5f)
            {
                SoltarMoneda(e.Posicion);
            }
        }
        enemigos.Remove(e);
        Destroy(e.gameObject);
    }

    public BalaReino Disparar(Vector2 desde, Vector2 velocidad, Sprite dibujoBala = null)
    {
        BalaReino b = new GameObject("Perla").AddComponent<BalaReino>();
        b.transform.SetParent(raiz, false);
        b.Lanzar(this, dibujoBala != null ? dibujoBala : perla, desde, velocidad);
        balas.Add(b);
        return b;
    }

    public void SoltarMoneda(Vector2 donde)
    {
        MonedaReino m = new GameObject("Moneda").AddComponent<MonedaReino>();
        m.transform.SetParent(raiz, false);
        m.Preparar(moneda, donde);
        monedas.Add(m);
    }

    // El gólem ha caído.
    public void JefeVencido()
    {
        if (Oleadas != null)
        {
            jefe = null;
            Oleadas.JefeMuerto();
            return;
        }
        StartCoroutine(Final());
    }

    // Posición del último jefe (para soltar el cofre donde cayó).
    public Vector2 PosicionJefe => jefe != null ? jefe.Posicion : Vector2.zero;

    private IEnumerator Final()
    {
        jugador.Controlable = false;
        yield return new WaitForSeconds(2f);
        // En el reto, vuelves a la pelea final.
        if (Reto.En(6))
        {
            Reto.Ganar();
            yield break;
        }
        yield return Fundir(0f, 1f, 1f);
        if (Application.CanStreamedLevelBeLoaded(escenaSiguiente))
        {
            SceneManager.LoadScene(escenaSiguiente);
        }
        else
        {
            Debug.Log("Reino: has vencido al gólem. Aquí irá el paso al jefe final.");
        }
    }

    // ------------------------------------------------------------ efectos

    public void Trocitos(Vector2 centro, Color color, int cuantos)
    {
        for (int k = 0; k < cuantos; k++)
        {
            SpriteRenderer r = Piezas.Crear(cuadrado, color, 380, raiz, "Trocito");
            r.transform.localScale = new Vector3(0.5f, 0.5f, 1f);
            float a = (k + 0.5f) * Mathf.PI * 2f / cuantos;
            Vector2 v = new Vector2(Mathf.Cos(a) * 70f, 60f + Mathf.Sin(a) * 50f);
            r.gameObject.AddComponent<Trozo>().Lanzar(centro, v, new Vector2(2f, 2f), 0.5f, -300f);
        }
    }

    public void Temblar(float segundos)
    {
        temblor = Mathf.Max(temblor, segundos);
    }

    private void LateUpdate()
    {
        // La cámara está quieta en el centro; solo se mueve un poco al temblar.
        Vector3 p = new Vector3(0f, 0f, -10f);
        if (temblor > 0f)
        {
            temblor -= Time.deltaTime;
            p += new Vector3(Random.Range(-2, 3), Random.Range(-2, 3), 0f);
        }
        camara.transform.position = p;
    }

    public void EscribirContador()
    {
        contador.text = "x" + Progreso.Monedas;   // Todas las que llevas en el juego.
    }

    private IEnumerator Fundir(float desde, float hasta, float segundos)
    {
        for (float t = 0f; t < segundos; t += Time.deltaTime)
        {
            SetFundido(Mathf.Lerp(desde, hasta, t / segundos));
            yield return null;
        }
        SetFundido(hasta);
    }

    private void SetFundido(float a)
    {
        Color c = fundido.color;
        c.a = a;
        fundido.color = c;
    }
}
