using System.Collections;              // IEnumerator, para las corrutinas
using System.Collections.Generic;      // List
using UnityEngine;                     // Lo básico de Unity
using UnityEngine.SceneManagement;     // SceneManager
using UnityEngine.UI;                  // Text

// La pelea final contra el caballo troyano (con el virus dentro).
//
// Cómo va:
//   - Arriba están la barra del jefe y 6 ladrillos (los corazones de tus
//     vidas los dibuja AvisoVidas, como en todos los mundos): un ladrillo por
//     fase, con un dibujo del mundo al que te mandará el virus.
//   - En cada fase el caballo ataca una y otra vez. Tras dos ataques aparece
//     la bola gorda en lo alto: subes por los chips de la pared, saltas a
//     por ella y, con la bola en la mano, le das un espadazo al caballo.
//   - Al darle, se rompe el ladrillo de esa fase y el virus te mete en el
//     mini reto de ese mundo (Reto.Ir). Al superarlo vuelves aquí y empieza
//     la fase siguiente.
//   - Ataques: 1 pisotón, 2 código desde la trampilla, 3 cadena,
//     4 Perrillo, 5 barriles, 6 furia (mezcla de los primeros, más rápido).
//   - Tras la sexta fase la madera se rompe: sale el virus (un espectro
//     verde con garras que flota) y lo rematas a espadazos.
//
// Si te quedas sin vidas, lo decide Vidas:
//   - Fácil: si eliges seguir, la fase vuelve a empezar (aquí mismo, o
//     volviendo del reto con Reto.Fallado).
//   - Medio: si eliges seguir, vuelves a la fase 1.
//   - Difícil e infierno: vuelves al menú.
// Como en el resto del juego, nada usa la física de Unity: son cuentas con
// rectángulos (Piezas.Choca).

public class Jefe : MonoBehaviour
{
    [Header("Piezas de la escena")]
    [SerializeField] private MonitorJefe jugador;
    [SerializeField] private Dialogo dialogo;
    [Tooltip("Un texto de la interfaz para el FIN.")]
    [SerializeField] private Text letrero;
    [SerializeField] private Sprite cuadrado;
    [SerializeField] private Sprite fondo;

    [Header("Dibujos")]
    [Tooltip("Los ladrillos de las fases: Rebote, Muro, Enjambre, Laberinto, Salto y Reino.")]
    [SerializeField] private Sprite[] ladrillos = new Sprite[6];
    [Tooltip("El caballo: cerrado, entreabierto, abierto y roto.")]
    [SerializeField] private Sprite[] caballos = new Sprite[4];
    [SerializeField] private Sprite bola;
    [SerializeField] private Sprite pezuna;
    [SerializeField] private Sprite[] perrillo = new Sprite[2];
    [SerializeField] private Sprite[] barril = new Sprite[2];
    [SerializeField] private Sprite[] virus = new Sprite[2];
    [Tooltip("Los 4 dibujos de la moneda girando (los de Salto).")]
    [SerializeField] private Sprite[] moneda = new Sprite[4];

    [Header("La llegada (después del gólem de Reino)")]
    [Tooltip("Un recuerdo de cada mundo: pelota (Rebote), nave (Enjambre), Error (Laberinto), moneda (Salto) y el cubo con gorro (Reino). El de Muro son ladrillos de colores.")]
    [SerializeField] private Sprite pelotaRebote;
    [SerializeField] private Sprite naveEnjambre;
    [SerializeField] private Sprite errorLaberinto;
    [SerializeField] private Sprite monedaSalto;
    [SerializeField] private Sprite cuboReino;
    [TextArea] [SerializeField] private string fraseRecuerdos = "> Todo ese conocimiento...\n> ahora es mío.";

    [Header("Textos")]
    [TextArea] [SerializeField] private string fraseInicio = "> Por fin, cara a cara.\n> Bueno... cara a caballo.";
    [TextArea] [SerializeField] private string fraseProtagonista = "¿Así que eras tú el que estaba detrás de todo?";
    [Tooltip("La broma de la presentación: el protagonista pregunta y el virus contesta.")]
    [TextArea] [SerializeField] private string fraseQueEres = "¿Qué eres?";
    [TextArea] [SerializeField] private string fraseSoyTroyano = "> Soy un troyano.";
    [TextArea] [SerializeField] private string fraseMano = "Me la agarras con la mano.";
    [TextArea] [SerializeField] private string fraseRisa = "¡Jajajajajaja!";
    [TextArea] [SerializeField] private string fraseTonto = "> Ahora entiendo lo de los PNG.\n> Eres muy tonto.";
    [Tooltip("Lo dice cuando has esquivado los primeros ataques y sale la bola por primera vez.")]
    [TextArea] [SerializeField] private string fraseBola ="> ¿Ves esa bola de ahí arriba?\n> Ni se te ocurra cogerla.";
    [Tooltip("Lo que dice el virus al darle, antes de mandarte a cada reto.")]
    [TextArea] [SerializeField] private string[] frasesReto =
    {
        "> ¡Au! ¿Te gustó ser un palo?\n> Vamos a darle un girito.",
        "> ¡Ay! De vuelta al de los ladrillos.\n> Cuidado, no te baje la sangre al cerebro.",
        "> ¡Grr! A las navecitas.\n> También con una pequeña sorpresita.",
        "> ¡Basta! Al Laberinto, 30 segundos.\n> Mis Error ya saben saltar.",
        "> ¡Para! A las islas. El suelo se borra\n> y no te fíes de lo que no ves.",
        "> ¡NO! Mi gólem te espera en la cueva.\n> Y esta vez, sin piedad.",
    };
    [Tooltip("Lo que dice al volver de cada reto (del 1 al 5). Vacío: no dice nada.")]
    [TextArea] [SerializeField] private string[] frasesVuelta =
    {
        "",
        "> ¿Cómo llevas el mareo?",
        "> ¿Ni partiéndolos en dos? Vale.",
        "> Mis Error necesitan más práctica.",
        "> Ese era difícil...\n> Me estás sorprendiendo.",
    };
    [Tooltip("Lo que dice al volver de un reto que has fallado (medio y difícil).")]
    [TextArea] [SerializeField] private string fraseFallo = "> ¿Ya está? Pues otra vez esta fase.";
    [Tooltip("Lo que dice cuando vuelves a la fase 1 por quedarte sin vidas.")]
    [TextArea] [SerializeField] private string fraseOtraVez = "> ¿Otra vez tú? Empezamos de cero.";
    [TextArea] [SerializeField] private string[] frasesPerrillo =
    {
        "> ¡Sal, Perrillo!",
        "> ¡Perrillo, usa Mordisquito!",
        "> ¡Perrillo, usa... eh... lo que sepas!",
    };
    [TextArea] [SerializeField] private string fraseRoto = "> ¡No, no, no! ¡Mi caballo!";
    [TextArea] [SerializeField] private string fraseSuelto = "> Espera, espera...\n> ¡Podemos hablarlo!";
    [TextArea] [SerializeField] private string[] frasesVirusTocado = { "> ¡Au!", "> ¡Vale, vale! ¡Tú ganas!" };
    [Tooltip("Lo que dice el virus mientras se deshace. Es la pista del final: no ha muerto, ha salido.")]
    [TextArea] [SerializeField] private string fraseGracias = "> Gracias...\n> Te estaré eternamente agradecido.";
    [TextArea] [SerializeField] private string fraseProtaFinal = "¿Agradecido? ¿Por qué...?";

    [Tooltip("Escena que se carga al acabar la pelea: el despertar en tu cuarto.")]
    [SerializeField] private string escenaFinal = "09_Final";

    // --- El escenario (en píxeles; el centro de la pantalla es 0, 0).
    public const float SueloY = -97f;        // La parte de arriba del suelo.
    public const float ParedX = -236f;       // La pared de la izquierda.
    public const float TopeDerecho = 72f;    // Más allá está el caballo.

    // Los chips de la pared: borde izquierdo, borde derecho y altura de arriba.
    private static readonly Vector3[] Chips =
    {
        new Vector3(-234f, -194f, -61f),
        new Vector3(-194f, -154f, -25f),
        new Vector3(-234f, -194f, 11f),
    };

    // Dónde sale la bola en cada fase: siempre se llega desde un chip.
    private static readonly Vector2[] SitiosBola =
    {
        new Vector2(-150f, 52f), new Vector2(-122f, 28f), new Vector2(-160f, 58f),
        new Vector2(-116f, 24f), new Vector2(-140f, 55f), new Vector2(-126f, 30f),
    };

    private static readonly Vector2 CentroCaballo = new Vector2(131.5f, -25f);
    private static readonly Vector2 TamCaballo = new Vector2(143f, 150f);
    private static readonly Vector2 Trampilla = new Vector2(147f, -25f);   // El hueco de la barriga.
    private static readonly Vector2 Inicio = new Vector2(-120f, SueloY + 9.5f);

    private static readonly Color Rojo = new Color32(232, 88, 74, 255);
    private static readonly Color Verde = new Color32(72, 181, 111, 255);
    private static readonly Color VerdeClaro = new Color32(159, 232, 184, 255);
    private static readonly Color Crema = new Color32(240, 228, 200, 255);
    private static readonly Color Madera = new Color32(176, 122, 74, 255);
    private static readonly Color Gris = new Color32(168, 173, 190, 255);
    private static readonly Color[] ColoresLadrillo =
    {
        new Color32(196, 90, 74, 255), new Color32(201, 138, 63, 255),
        new Color32(111, 154, 90, 255), new Color32(90, 134, 160, 255),
        new Color32(196, 90, 74, 255), new Color32(201, 138, 63, 255),
    };

    private readonly List<PeligroJefe> peligros = new List<PeligroJefe>();
    private readonly List<GameObject> efimeros = new List<GameObject>();   // Cadena, pezuña, avisos...
    private Camera camara;
    private Interferencia interferencia;
    private SpriteRenderer dibujoCaballo, dibujoBola, fundido, barra, dibujoVirus;
    private SpriteRenderer[] dibujoLadrillos;
    private Vector2 desplazamientoCaballo;   // Para que se mueva al pisotear o al fallar.
    private Corredor ataques;          // Aquí corren los ataques: así se cortan todos de golpe.
    private Coroutine hablando;
    private int fase;
    private bool bolaFuera, golpeado, reintentando;
    private float temblor, relojBola;
    private int vecesPerrillo, ultimoGolpeCaballo;

    // El final: el virus suelto.
    private bool virusSuelto;
    private Vector2 posVirus, velVirus;
    private int vidaVirus = 3, ultimoGolpeVirus;
    private float esperaVirus, destelloVirus;

    public MonitorJefe Jugador => jugador;

    // ------------------------------------------------------------ montar la escena

    private void Awake()
    {
        camara = Camera.main;

        Piezas.Crear(fondo, Color.white, -20, transform, "Fondo").transform.position = Vector3.zero;

        dibujoCaballo = Piezas.Crear(caballos[0], Color.white, 10, transform, "Caballo");

        // Los ladrillos de las fases.
        dibujoLadrillos = new SpriteRenderer[6];
        for (int i = 0; i < 6; i++)
        {
            dibujoLadrillos[i] = Piezas.Crear(ladrillos[i], Color.white, 5, transform, "Fase" + (i + 1));
            dibujoLadrillos[i].transform.position = Piezas.Ajustar(new Vector2(-148f + 60f * i, 100f), new Vector2(52f, 18f));
            dibujoLadrillos[i].enabled = i >= Reto.FasesHechas;
        }

        // La barra del jefe.
        Rect(new Vector2(0f, 124f), new Vector2(200f, 6f), new Color32(27, 26, 32, 255), 30, "BarraFondo");
        barra = Rect(new Vector2(0f, 124f), new Vector2(198f, 4f), Rojo, 31, "Barra");
        Barra();

        // En fácil, al quedarte sin vidas Vidas nos pide repetir la fase aquí.
        Vidas.ReintentoLocal = Vencido;

        dibujoBola = Piezas.Crear(bola, Color.white, 25, transform, "Bola");
        dibujoBola.enabled = false;
        dibujoVirus = Piezas.Crear(virus[0], Color.white, 12, transform, "Virus");
        dibujoVirus.enabled = false;

        // Un rectángulo oscuro delante de todo, para los fundidos.
        fundido = Piezas.Crear(cuadrado, new Color(0.03f, 0.08f, 0.05f, 1f), 500, camara.transform, "Fundido");
        fundido.transform.localScale = new Vector3(484f / 4f, 274f / 4f, 1f);
        fundido.transform.localPosition = new Vector3(0f, 0f, 10f);
        interferencia = Interferencia.Poner(camara, 460);
        ataques = gameObject.AddComponent<Corredor>();

        // El texto del virus, arriba pero por debajo de los ladrillos.
        dialogo.VirusArriba(330f, 48f);
        if (letrero != null)
        {
            letrero.gameObject.SetActive(false);
        }

        jugador.Colocar(Inicio);
        jugador.Controlable = false;
        DibujarCaballo();
    }

    // Un rectángulo de color (el cuadrado blanco estirado).
    private SpriteRenderer Rect(Vector2 centro, Vector2 tam, Color color, int orden, string nombre)
    {
        SpriteRenderer r = Piezas.Crear(cuadrado, color, orden, transform, nombre);
        Piezas.Rectangulo(r, centro, tam);
        return r;
    }

    // La barra se vacía de derecha a izquierda: un sexto por fase.
    private void Barra()
    {
        float ancho = 198f * (6 - Reto.FasesHechas) / 6f;
        barra.enabled = ancho > 0f;
        Piezas.Rectangulo(barra, new Vector2(-99f + ancho / 2f, 124f), new Vector2(Mathf.Max(ancho, 1f), 4f));
    }

    private void OnDestroy()
    {
        // Al salir de la escena nos borramos: ya no hay fase que repetir.
        if (Vidas.ReintentoLocal == (System.Action)Vencido)
        {
            Vidas.ReintentoLocal = null;
        }
    }

    // ------------------------------------------------------------ el orden de todo

    private IEnumerator Start()
    {
        if (Reto.FasesHechas >= 6)
        {
            yield return Final();
            yield break;
        }

        if (Reto.Fallado)
        {
            // Te has quedado sin vidas en un reto (fácil): repites esa fase.
            Reto.Fallado = false;
            yield return Vuelta(fraseFallo);
        }
        else if (Reto.FasesHechas > 0)
        {
            int i = Reto.FasesHechas - 1;
            yield return Vuelta(i < frasesVuelta.Length ? frasesVuelta[i] : null);
        }
        else if (!Reto.Presentado)
        {
            yield return Presentacion();
            Reto.Presentado = true;
        }
        else
        {
            // Ya os conocéis: te has quedado sin vidas y vuelves a la fase 1.
            yield return Fundir(1f, 0f, 0.6f);
            yield return dialogo.Virus(fraseOtraVez);
        }

        fase = Reto.FasesHechas + 1;
        yield return Pelear();
    }

    private IEnumerator Presentacion()
    {
        yield return Llegada();
        yield return Fundir(1f, 0f, 0.8f);
        yield return new WaitForSeconds(0.4f);
        yield return dialogo.Virus(fraseInicio);
        yield return dialogo.Protagonista(fraseProtagonista);
        yield return dialogo.Protagonista(fraseQueEres);
        yield return dialogo.Virus(fraseSoyTroyano);
        yield return dialogo.Protagonista(fraseMano);
        yield return dialogo.Protagonista(fraseRisa);
        yield return dialogo.Virus(fraseTonto);
    }

    // ------------------------------------------------------------ la llegada

    // Lo primero que ves al llegar desde Reino. Todo está a oscuras y con
    // fallos verdes. Van apareciendo en corro recuerdos de cada mundo
    // (palas, ladrillos, la nave, un Error, una moneda y tu cubo con gorro),
    // giran cada vez más deprisa y, cuando aparece el caballo, se los traga
    // uno a uno por la trampilla de la barriga. Entonces se enciende la luz.
    // Todo va por encima del fundido (orden 510 en adelante).
    private IEnumerator Llegada()
    {
        const int Orden = 510;
        Vector2 centro = new Vector2(-60f, 5f);
        SetFundido(1f);
        interferencia.Intensidad = 0.35f;

        // El caballo, de momento, es una sombra invisible delante del fundido.
        dibujoCaballo.sortingOrder = Orden - 1;
        dibujoCaballo.color = new Color(0f, 0f, 0f, 0f);

        // 1. Aparecen los recuerdos, uno a uno, en corro.
        List<Transform> recuerdos = new List<Transform>();
        const int Cuantos = 6;
        for (int i = 0; i < Cuantos; i++)
        {
            Transform r = Recuerdo(i, Orden);
            float a = i * Mathf.PI * 2f / Cuantos + Mathf.PI / 2f;
            r.position = centro + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 70f;
            recuerdos.Add(r);
            Trocitos(r.position, VerdeClaro, 6, Orden + 5);
            // Aparece de golpe y se encoge a su tamaño (escala 2: se ve bien).
            for (float t = 0f; t < 0.3f; t += Time.deltaTime)
            {
                float k = Mathf.Lerp(3f, 2f, t / 0.3f);
                r.localScale = new Vector3(k, k, 1f);
                yield return null;
            }
            r.localScale = new Vector3(2f, 2f, 1f);
            yield return new WaitForSeconds(0.15f);
        }

        // 2. Giran cada vez más deprisa y se juntan. Mientras, el virus habla
        // y el caballo va saliendo de la oscuridad.
        Coroutine frase = StartCoroutine(dialogo.Virus(fraseRecuerdos));
        float giro = 0f;
        for (float t = 0f; t < 2.4f; t += Time.deltaTime)
        {
            float k = t / 2.4f;
            giro += Mathf.Lerp(1f, 7f, k) * Time.deltaTime;
            float radio = Mathf.Lerp(70f, 34f, k);
            for (int i = 0; i < Cuantos; i++)
            {
                float a = i * Mathf.PI * 2f / Cuantos + Mathf.PI / 2f + giro;
                recuerdos[i].position = Redondo(centro + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radio);
            }
            dibujoCaballo.color = new Color(0.12f, 0.35f, 0.2f, Mathf.Clamp01(k * 1.5f));   // Una silueta verde.
            interferencia.Intensidad = Mathf.Lerp(0.35f, 0.7f, k);
            yield return null;
        }

        // 3. El caballo se los traga uno a uno por la trampilla.
        for (int i = 0; i < Cuantos; i++)
        {
            Transform r = recuerdos[i];
            Vector2 desde = r.position;
            for (float t = 0f; t < 0.18f; t += Time.deltaTime)
            {
                float k = t / 0.18f;
                r.position = Redondo(Vector2.Lerp(desde, Trampilla, k * k));   // Acelera al final.
                float s = Mathf.Lerp(2f, 0.5f, k);
                r.localScale = new Vector3(s, s, 1f);
                // Los demás siguen girando.
                giro += 7f * Time.deltaTime;
                for (int j = i + 1; j < Cuantos; j++)
                {
                    float a = j * Mathf.PI * 2f / Cuantos + Mathf.PI / 2f + giro;
                    recuerdos[j].position = Redondo(centro + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 34f);
                }
                yield return null;
            }
            Destroy(r.gameObject);
            temblor = 0.12f;
            Trocitos(Trampilla, Verde, 5, Orden + 5);
            // Con cada recuerdo, el caballo se ve un poco más.
            float luz = (i + 1f) / Cuantos;
            dibujoCaballo.color = Color.Lerp(new Color(0.12f, 0.35f, 0.2f, 1f), Color.white, luz);
        }
        yield return frase;

        // 4. Un último temblor y el caballo vuelve a su sitio de siempre.
        temblor = 0.4f;
        yield return new WaitForSeconds(0.5f);
        dibujoCaballo.color = Color.white;
        dibujoCaballo.sortingOrder = 10;
        for (float t = 0f; t < 0.6f; t += Time.deltaTime)
        {
            interferencia.Intensidad = Mathf.Lerp(0.7f, 0f, t / 0.6f);
            yield return null;
        }
        interferencia.Intensidad = 0f;
    }

    private static Vector2 Redondo(Vector2 v)
    {
        return new Vector2(Mathf.Round(v.x), Mathf.Round(v.y));
    }

    // Un recuerdo de un mundo, hecho de piezas. Se construye en el centro
    // del mundo y luego se mueve entero.
    private Transform Recuerdo(int cual, int orden)
    {
        Transform r = new GameObject("Recuerdo").transform;
        r.SetParent(transform, false);
        switch (cual)
        {
            case 0:   // Rebote: una pala y la pelota.
                Pieza(r, Rect(new Vector2(-5f, 0f), new Vector2(3f, 16f), Crema, orden, "Pala"));
                Pieza(r, PiezaDibujo(pelotaRebote, new Vector2(3f, 0f), orden));
                break;
            case 1:   // Muro: tres ladrillos.
                Pieza(r, Rect(new Vector2(-5f, 3f), new Vector2(9f, 4f), new Color32(232, 88, 74, 255), orden, "Ladrillo"));
                Pieza(r, Rect(new Vector2(5f, 3f), new Vector2(9f, 4f), new Color32(242, 193, 78, 255), orden, "Ladrillo"));
                Pieza(r, Rect(new Vector2(0f, -2f), new Vector2(9f, 4f), new Color32(111, 214, 176, 255), orden, "Ladrillo"));
                break;
            case 2: Pieza(r, PiezaDibujo(naveEnjambre, Vector2.zero, orden)); break;
            case 3: Pieza(r, PiezaDibujo(errorLaberinto, Vector2.zero, orden)); break;
            case 4: Pieza(r, PiezaDibujo(monedaSalto, Vector2.zero, orden)); break;
            default: Pieza(r, PiezaDibujo(cuboReino, Vector2.zero, orden)); break;
        }
        return r;
    }

    private SpriteRenderer PiezaDibujo(Sprite s, Vector2 centro, int orden)
    {
        SpriteRenderer d = Piezas.Crear(s != null ? s : cuadrado, Color.white, orden, transform, "Pieza");
        d.transform.position = centro;
        return d;
    }

    // Mete una pieza dentro del recuerdo sin moverla de donde está.
    private static void Pieza(Transform recuerdo, SpriteRenderer pieza)
    {
        pieza.transform.SetParent(recuerdo, true);
    }

    // Vuelves de un reto: el fallo verde se va apagando y el virus dice "frase".
    private IEnumerator Vuelta(string frase)
    {
        SetFundido(0f);
        for (float t = 0f; t < 0.8f; t += Time.deltaTime)
        {
            interferencia.Intensidad = 1f - t / 0.8f;
            yield return null;
        }
        interferencia.Intensidad = 0f;
        if (!string.IsNullOrEmpty(frase))
        {
            yield return dialogo.Virus(frase);
        }
    }

    // Una fase entera: ataques hasta que le das con la bola.
    private IEnumerator Pelear()
    {
        golpeado = false;
        jugador.Controlable = true;
        ataques.StartCoroutine(Ataques());
        while (!golpeado)
        {
            yield return null;
        }

        // ¡Le has dado! Se para todo y la bola vuela hasta la trampilla.
        ataques.StopAllCoroutines();
        jugador.Controlable = false;
        Limpiar();
        jugador.ConBola = false;
        Vector2 desde = dibujoBola.transform.position;
        for (float t = 0f; t < 0.25f; t += Time.deltaTime)
        {
            dibujoBola.transform.position = Piezas.Ajustar(Vector2.Lerp(desde, Trampilla, t / 0.25f), new Vector2(21f, 21f));
            yield return null;
        }
        dibujoBola.enabled = false;
        Trocitos(Trampilla, Crema, 14);
        Trocitos(Trampilla, Verde, 14);
        temblor = 0.4f;

        // El caballo falla en verde un momento y se rompe el ladrillo de la fase.
        Reto.FasesHechas = fase;
        dibujoLadrillos[fase - 1].enabled = false;
        Trocitos(dibujoLadrillos[fase - 1].transform.position, ColoresLadrillo[fase - 1], 12);
        Barra();
        for (float t = 0f; t < 1f; t += Time.deltaTime)
        {
            bool verde = (int)(t * 14f) % 2 == 0;
            dibujoCaballo.color = verde ? new Color(0.6f, 1f, 0.7f) : Color.white;
            desplazamientoCaballo = new Vector2(Random.Range(-3, 4), 0f);
            yield return null;
        }
        dibujoCaballo.color = Color.white;
        desplazamientoCaballo = Vector2.zero;

        // El virus habla y te mete en el reto.
        yield return dialogo.Virus(frasesReto[fase - 1]);
        for (float t = 0f; t < 0.8f; t += Time.deltaTime)
        {
            interferencia.Intensidad = t / 0.8f;
            yield return null;
        }
        Reto.Ir(fase);
    }

    // ------------------------------------------------------------ los ataques

    private IEnumerator Ataques()
    {
        int hechos = 0;
        yield return new WaitForSeconds(0.8f);
        while (true)
        {
            bool par = hechos % 2 == 0;
            switch (fase)
            {
                case 1:
                    yield return Pisoton(1f, true);
                    yield return Pisoton(1f, false);
                    break;
                case 2:
                    if (par) yield return Disparo(3, 0.35f);
                    else yield return Pisoton(1f, true);
                    break;
                case 3:
                    if (par) yield return Cadena(hechos % 4 == 2);
                    else yield return Disparo(3, 0.35f);
                    break;
                case 4:
                    if (par) yield return SoltarPerrillo();
                    else yield return Pisoton(0.9f, true);
                    break;
                case 5:
                    if (par) yield return Barriles(3);
                    else yield return Cadena(true);
                    break;
                default:
                    // Furia: cualquiera de los tres primeros, más rápido.
                    int cual = Random.Range(0, 3);
                    if (cual == 0) yield return Pisoton(0.7f, true);
                    else if (cual == 1) yield return Disparo(5, 0.25f);
                    else yield return Cadena(Random.value < 0.5f);
                    break;
            }
            hechos++;

            // Tras dos ataques, sale la bola. En la fase 1 el virus te avisa
            // (así sabes que existe).
            if (hechos == 2 && !bolaFuera)
            {
                SacarBola();
                if (fase == 1)
                {
                    yield return dialogo.Virus(fraseBola);
                }
            }
            yield return new WaitForSeconds(fase == 6 ? 0.45f : 0.9f);
        }
    }

    // El caballo se levanta y una pata de madera gigante baja donde estás.
    // Antes, 1 segundo de aviso: una sombra roja en el suelo que pisas.
    private IEnumerator Pisoton(float aviso, bool aTi)
    {
        float x = aTi ? jugador.Posicion.x : Random.Range(-220f, 50f);
        x = Mathf.Clamp(x, -222f, 55f);
        float suelo = SuperficieBajo(x, aTi ? jugador.Posicion.y - jugador.Tam.y / 2f : SueloY);

        SpriteRenderer sombra = Rect(new Vector2(x, suelo + 1f), new Vector2(26f, 3f), Rojo, 14, "Sombra");
        efimeros.Add(sombra.gameObject);
        for (float t = 0f; t < aviso; t += Time.deltaTime)
        {
            sombra.enabled = (int)(t * 10f) % 2 == 0;
            desplazamientoCaballo = new Vector2(0f, Mathf.Round(4f * t / aviso));   // Se levanta.
            yield return null;
        }
        desplazamientoCaballo = Vector2.zero;

        SpriteRenderer pata = Piezas.Crear(pezuna, Color.white, 16, transform, "Pezuna");
        efimeros.Add(pata.gameObject);
        Vector2 tam = new Vector2(26f, 40f);
        float y = 160f;
        float abajo = suelo + 20f;
        while (y > abajo)
        {
            y = Mathf.Max(abajo, y - 650f * Time.deltaTime);
            pata.transform.position = Piezas.Ajustar(new Vector2(x, y), tam);
            Danar(new Vector2(x, y), new Vector2(22f, 38f));
            yield return null;
        }
        temblor = 0.2f;
        Trocitos(new Vector2(x, suelo + 2f), Madera, 6);
        for (float t = 0f; t < 0.3f; t += Time.deltaTime)
        {
            Danar(new Vector2(x, y), new Vector2(22f, 38f));
            yield return null;
        }
        // Vuelve a subir (ya no hace daño).
        sombra.enabled = false;
        while (y < 170f)
        {
            y += 400f * Time.deltaTime;
            pata.transform.position = Piezas.Ajustar(new Vector2(x, y), tam);
            yield return null;
        }
        Borrar(pata.gameObject);
        Borrar(sombra.gameObject);
    }

    // La superficie más alta (chip o suelo) que hay bajo "x" y no por encima de "pie".
    private float SuperficieBajo(float x, float pie)
    {
        float mejor = SueloY;
        foreach (Vector3 c in Chips)
        {
            if (x > c.x && x < c.y && c.z <= pie + 1f && c.z > mejor)
            {
                mejor = c.z;
            }
        }
        return mejor;
    }

    // Trozos de código verde que salen de la trampilla hacia ti.
    private IEnumerator Disparo(int cuantos, float entre)
    {
        // Aviso: la trampilla brilla en verde.
        SpriteRenderer brillo = Rect(Trampilla, new Vector2(26f, 26f), new Color(0.28f, 0.71f, 0.44f, 0.5f), 11, "Brillo");
        efimeros.Add(brillo.gameObject);
        for (float t = 0f; t < 0.5f; t += Time.deltaTime)
        {
            brillo.enabled = (int)(t * 12f) % 2 == 0;
            yield return null;
        }
        Borrar(brillo.gameObject);

        for (int k = 0; k < cuantos; k++)
        {
            Vector2 haciaTi = (jugador.Posicion - Trampilla).normalized;
            Crear(PeligroJefe.Tipo.Bala, new[] { cuadrado }, k % 2 == 0 ? Verde : VerdeClaro,
                  Trampilla, haciaTi * 125f, new Vector2(6f, 6f));
            yield return new WaitForSeconds(entre);
        }
    }

    // Una cadena sale de la barriga y barre la arena de lado a lado.
    // "alta" = a la altura del segundo chip (quédate abajo); si no, a ras de
    // suelo (salta o sube a un chip).
    private IEnumerator Cadena(bool alta)
    {
        float y = alta ? -8f : -91f;
        float desde = 95f;

        // Aviso: una línea roja que parpadea por donde pasará.
        SpriteRenderer linea = Rect(new Vector2((desde + ParedX) / 2f, y), new Vector2(desde - ParedX, 1f), Rojo, 14, "Aviso");
        efimeros.Add(linea.gameObject);
        // Un buen rato de aviso, para que dé tiempo a ponerse a salvo.
        for (float t = 0f; t < 1.3f; t += Time.deltaTime)
        {
            linea.enabled = (int)(t * 10f) % 2 == 0;
            yield return null;
        }
        Borrar(linea.gameObject);

        SpriteRenderer cadena = Rect(new Vector2(desde, y), new Vector2(1f, 5f), Gris, 16, "Cadena");
        SpriteRenderer eslabones = Rect(new Vector2(desde, y), new Vector2(1f, 1f), new Color32(90, 92, 110, 255), 17, "Eslabones");
        SpriteRenderer gancho = Rect(new Vector2(desde, y), new Vector2(8f, 8f), new Color32(90, 92, 110, 255), 17, "Gancho");
        efimeros.Add(cadena.gameObject);
        efimeros.Add(eslabones.gameObject);
        efimeros.Add(gancho.gameObject);

        float punta = desde;
        // Ida.
        while (punta > ParedX)
        {
            punta = Mathf.Max(ParedX, punta - 360f * Time.deltaTime);   // La ida, más lenta.
            ColocarCadena(cadena, eslabones, gancho, desde, punta, y);
            yield return null;
        }
        temblor = 0.15f;
        for (float t = 0f; t < 0.25f; t += Time.deltaTime)
        {
            ColocarCadena(cadena, eslabones, gancho, desde, punta, y);
            yield return null;
        }
        // Vuelta.
        while (punta < desde)
        {
            punta = Mathf.Min(desde, punta + 520f * Time.deltaTime);
            ColocarCadena(cadena, eslabones, gancho, desde, punta, y);
            yield return null;
        }
        Borrar(cadena.gameObject);
        Borrar(eslabones.gameObject);
        Borrar(gancho.gameObject);
    }

    private void ColocarCadena(SpriteRenderer cadena, SpriteRenderer eslabones, SpriteRenderer gancho, float desde, float punta, float y)
    {
        float largo = Mathf.Max(1f, desde - punta);
        Vector2 centro = new Vector2((desde + punta) / 2f, y);
        Piezas.Rectangulo(cadena, centro, new Vector2(largo, 5f));
        Piezas.Rectangulo(eslabones, centro, new Vector2(largo, 1f));
        Piezas.Rectangulo(gancho, new Vector2(punta + 4f, y), new Vector2(8f, 8f));
        Danar(centro, new Vector2(largo, 6f));
        Danar(new Vector2(punta + 4f, y), new Vector2(8f, 8f));
    }

    // Perrillo salta de la trampilla. Nunca hay más de dos a la vez.
    private IEnumerator SoltarPerrillo()
    {
        int vivos = peligros.FindAll(p => p.Que == PeligroJefe.Tipo.Perrillo).Count;
        if (vivos < 2)
        {
            Decir(frasesPerrillo[Mathf.Min(vecesPerrillo, frasesPerrillo.Length - 1)]);
            vecesPerrillo++;
            yield return new WaitForSeconds(0.6f);
            Crear(PeligroJefe.Tipo.Perrillo, perrillo, Color.white, Trampilla, new Vector2(-80f, 90f), new Vector2(16f, 12f));
        }
        yield return new WaitForSeconds(1.2f);
    }

    // Barriles que caen por la trampilla y ruedan hacia la pared.
    private IEnumerator Barriles(int cuantos)
    {
        for (int k = 0; k < cuantos; k++)
        {
            Crear(PeligroJefe.Tipo.Barril, barril, Color.white, Trampilla, new Vector2(-60f, 40f), new Vector2(14f, 14f));
            yield return new WaitForSeconds(0.9f);
        }
    }

    private void Crear(PeligroJefe.Tipo tipo, Sprite[] dibujos, Color color, Vector2 desde, Vector2 vel, Vector2 tam)
    {
        PeligroJefe p = new GameObject(tipo.ToString()).AddComponent<PeligroJefe>();
        p.transform.SetParent(transform, false);
        p.Preparar(this, tipo, dibujos, color, desde, vel, tam);
        peligros.Add(p);
    }

    // Lo llama un peligro al romperse o salirse de la pantalla.
    public void Quitar(PeligroJefe p, bool romper)
    {
        if (romper)
        {
            Color color = p.Que == PeligroJefe.Tipo.Bala ? Verde : Madera;
            Trocitos(p.Posicion, color, 6);
        }
        peligros.Remove(p);
        Destroy(p.gameObject);
    }

    // Si este rectángulo te toca, te quita una vida.
    private void Danar(Vector2 centro, Vector2 tam)
    {
        if (Piezas.Choca(centro, tam, jugador.Posicion, jugador.Tam))
        {
            jugador.Golpe(centro.x);
        }
    }

    // Borra todos los peligros y efectos que hubiera.
    private void Limpiar()
    {
        foreach (PeligroJefe p in peligros)
        {
            Destroy(p.gameObject);
        }
        peligros.Clear();
        foreach (GameObject g in efimeros)
        {
            if (g != null) Destroy(g);
        }
        efimeros.Clear();
        desplazamientoCaballo = Vector2.zero;
    }

    private void Borrar(GameObject g)
    {
        efimeros.Remove(g);
        Destroy(g);
    }

    // ------------------------------------------------------------ la bola

    private void SacarBola()
    {
        bolaFuera = true;
        dibujoBola.enabled = true;
        relojBola = 0f;
        Trocitos(SitiosBola[fase - 1], Crema, 10);
    }

    private void Update()
    {
        // La bola flota arriba y abajo hasta que la coges; luego va contigo.
        if (bolaFuera && !golpeado)
        {
            relojBola += Time.deltaTime;
            Vector2 sitio = SitiosBola[fase - 1] + new Vector2(0f, Mathf.Round(Mathf.Sin(relojBola * 3f) * 2f));
            if (jugador.ConBola)
            {
                sitio = jugador.Posicion + new Vector2(0f, 21f);
            }
            else if (jugador.Controlable && Piezas.Choca(sitio, new Vector2(16f, 16f), jugador.Posicion, jugador.Tam))
            {
                jugador.ConBola = true;
                Trocitos(sitio, Crema, 8);
            }
            dibujoBola.transform.position = Piezas.Ajustar(sitio, new Vector2(21f, 21f));
        }

        if (virusSuelto)
        {
            MoverVirus(Time.deltaTime);
        }
        DibujarCaballo();
        Monedas();
    }

    // ------------------------------------------------------------ monedas

    private readonly List<MonedaEnjambre> monedas = new List<MonedaEnjambre>();
    private float relojMoneda = 5f;   // Segundos hasta la siguiente.

    // Como en los mundos normales: de vez en cuando sale una moneda por la
    // sala, a una altura a la que llegas saltando. Si tardas, se va.
    private void Monedas()
    {
        for (int i = monedas.Count - 1; i >= 0; i--)
        {
            MonedaEnjambre m = monedas[i];
            if (jugador.Controlable && Piezas.Choca(m.Posicion, MonedaEnjambre.Tam, jugador.Posicion, jugador.Tam))
            {
                Trocitos(m.Posicion, new Color32(242, 193, 78, 255), 4);
                Progreso.Ganar(1);   // Se guarda para siempre.
                Sonido.Efecto("Moneda");
                Destroy(m.gameObject);
                monedas.RemoveAt(i);
            }
            else if (m.Caducada)
            {
                Destroy(m.gameObject);
                monedas.RemoveAt(i);
            }
        }

        if (!jugador.Controlable || moneda == null || moneda.Length == 0 || moneda[0] == null || monedas.Count >= 2)
        {
            return;
        }
        relojMoneda -= Time.deltaTime;
        if (relojMoneda > 0f)
        {
            return;
        }
        relojMoneda = Random.Range(6f, 10f);
        Vector2 sitio = new Vector2(Mathf.Round(Random.Range(-200f, 140f)), SueloY + Random.Range(12f, 60f));
        MonedaEnjambre nueva = new GameObject("Moneda").AddComponent<MonedaEnjambre>();
        nueva.transform.SetParent(transform, false);
        nueva.Preparar(moneda, sitio, 8f, 1f);
        monedas.Add(nueva);
    }

    // Un espadazo tuyo. "golpe" es el número de espadazo: cada cosa solo
    // cuenta un golpe por espadazo, aunque el tajo dure varios fotogramas.
    public void Espadazo(Vector2 centro, Vector2 tam, int golpe)
    {
        // Al virus suelto, en el final.
        if (virusSuelto && golpe != ultimoGolpeVirus && Piezas.Choca(centro, tam, posVirus, new Vector2(18f, 24f)))
        {
            ultimoGolpeVirus = golpe;
            vidaVirus--;
            destelloVirus = 0.3f;
            Trocitos(posVirus, Verde, 8);
            velVirus = new Vector2(posVirus.x < jugador.Posicion.x ? -160f : 160f, 200f);
            int i = 2 - vidaVirus;
            if (vidaVirus > 0 && i >= 0 && i < frasesVirusTocado.Length)
            {
                Decir(frasesVirusTocado[i]);
            }
        }

        // Al caballo: solo cuenta con la bola en la mano.
        bool llega = centro.x + tam.x / 2f > 80f && !virusSuelto && fase > 0;
        if (llega && golpe != ultimoGolpeCaballo)
        {
            ultimoGolpeCaballo = golpe;
            if (jugador.ConBola && !golpeado && !reintentando)
            {
                golpeado = true;
            }
            else
            {
                // Sin bola, la espada rebota en la madera.
                Trocitos(new Vector2(centro.x + tam.x / 2f, centro.y), Gris, 3);
            }
        }

        // A los peligros. Copiamos la lista porque romper uno lo quita de ella.
        foreach (PeligroJefe p in new List<PeligroJefe>(peligros))
        {
            p.Tocado(centro, tam, golpe);
        }
    }

    // ¿Al bajar desde "pieAntes" hasta "pieAhora" has cruzado un suelo?
    // Los chips solo se pisan desde arriba; el suelo de abajo, siempre.
    public bool Aterriza(float x, float medioAncho, float pieAntes, float pieAhora, out float alto)
    {
        alto = SueloY;
        bool hay = false;
        foreach (Vector3 c in Chips)
        {
            bool encima = x + medioAncho > c.x && x - medioAncho < c.y;
            if (encima && pieAntes >= c.z - 0.01f && pieAhora <= c.z && (!hay || c.z > alto))
            {
                alto = c.z;
                hay = true;
            }
        }
        if (!hay && pieAhora <= SueloY)
        {
            alto = SueloY;
            hay = true;
        }
        return hay;
    }

    // ------------------------------------------------------------ perder

    // Te has quedado sin vidas en fácil: la fase vuelve a empezar (Vidas ya
    // te ha llenado los corazones).
    public void Vencido()
    {
        if (!reintentando && !golpeado && !virusSuelto)
        {
            StartCoroutine(Reintentar());
        }
    }

    private IEnumerator Reintentar()
    {
        reintentando = true;
        ataques.StopAllCoroutines();
        jugador.Controlable = false;
        yield return new WaitForSeconds(0.6f);
        yield return Fundir(0f, 1f, 0.5f);
        Limpiar();
        bolaFuera = false;
        dibujoBola.enabled = false;
        jugador.ConBola = false;
        jugador.Colocar(Inicio);
        yield return Fundir(1f, 0f, 0.5f);
        jugador.Controlable = true;
        reintentando = false;
        ataques.StartCoroutine(Ataques());
    }

    // ------------------------------------------------------------ el final

    private IEnumerator Final()
    {
        fase = 0;
        dibujoCaballo.sprite = caballos[3];
        interferencia.Intensidad = 1f;
        SetFundido(0f);
        for (float t = 0f; t < 0.8f; t += Time.deltaTime)
        {
            interferencia.Intensidad = 1f - t / 0.8f;
            yield return null;
        }
        interferencia.Intensidad = 0f;

        // El caballo tiembla y se rompe en pedazos de madera.
        yield return dialogo.Virus(fraseRoto);
        for (float t = 0f; t < 1.2f; t += Time.deltaTime)
        {
            desplazamientoCaballo = new Vector2(Random.Range(-3, 4), Random.Range(-1, 2));
            yield return null;
        }
        desplazamientoCaballo = Vector2.zero;
        dibujoCaballo.enabled = false;
        temblor = 0.5f;
        for (int k = 0; k < 12; k++)
        {
            Vector2 sitio = CentroCaballo + new Vector2(Random.Range(-60f, 60f), Random.Range(-60f, 60f));
            Trocitos(sitio, Madera, 6);
            if (k % 3 == 0) Trocitos(sitio, Verde, 4);
        }

        // Sale el virus por la trampilla y baja flotando hasta ras de suelo.
        posVirus = Trampilla;
        velVirus = new Vector2(-90f, 120f);
        virusSuelto = true;
        dibujoVirus.enabled = true;
        yield return new WaitForSeconds(0.8f);
        yield return dialogo.Virus(fraseSuelto);

        // Ahora te toca: a espadazos.
        jugador.Controlable = true;
        while (vidaVirus > 0)
        {
            yield return null;
        }

        // Rematado: se queda quieto, parpadea y, mientras se deshace, da las gracias.
        jugador.Controlable = false;
        virusSuelto = false;
        // StartCoroutine sin "yield return": la frase se escribe A LA VEZ que
        // el virus parpadea, en vez de esperar a que termine.
        Coroutine gracias = StartCoroutine(dialogo.Virus(fraseGracias));
        for (float t = 0f; t < 2.5f; t += Time.deltaTime)
        {
            // Cada vez parpadea más deprisa, como algo que se apaga.
            dibujoVirus.enabled = (int)(t * (6f + t * 8f)) % 2 == 0;
            if (Random.value < 0.15f) Trocitos(posVirus, Verde, 1);
            yield return null;
        }
        dibujoVirus.enabled = false;
        Trocitos(posVirus, Verde, 16);
        Trocitos(posVirus, VerdeClaro, 10);
        yield return gracias;   // Esperamos a que el virus acabe su frase (se va sola, como siempre).
        yield return new WaitForSeconds(0.5f);
        yield return dialogo.Protagonista(fraseProtaFinal);

        // Chispazo: la pantalla se pone blanca un instante y luego a negro.
        temblor = 0.4f;
        yield return Destello();
        yield return Fundir(0f, 1f, 1.2f);
        yield return new WaitForSeconds(0.6f);
        Reto.Olvidar();
        SceneManager.LoadScene(escenaFinal);
    }

    // Un flash blanco que tapa toda la pantalla y se apaga enseguida.
    private IEnumerator Destello()
    {
        // Va pegado a la cámara, como el fundido, para que tape toda la pantalla aunque tiemble.
        SpriteRenderer flash = Piezas.Crear(fundido.sprite, Color.white, 600, fundido.transform.parent, "Destello");
        flash.transform.localScale = fundido.transform.localScale;
        flash.transform.localPosition = fundido.transform.localPosition;
        for (float t = 0f; t < 0.5f; t += Time.deltaTime)
        {
            flash.color = new Color(1f, 1f, 1f, 1f - t / 0.5f);
            yield return null;
        }
        Destroy(flash.gameObject);
    }

    // El virus suelto es un fantasma: flota un poco por encima del suelo,
    // subiendo y bajando, y se aleja de ti. De vez en cuando pega un
    // acelerón hacia el otro lado para que no sea tan fácil arrinconarlo.
    private void MoverVirus(float dt)
    {
        // La altura a la que quiere estar: a tiro de espada, con un vaivén suave.
        float alturaQuiere = SueloY + 22f + Mathf.Sin(Time.time * 3f) * 4f;
        // Se acerca a esa altura poco a poco (como un muelle con freno).
        velVirus.y = Mathf.MoveTowards(velVirus.y, (alturaQuiere - posVirus.y) * 4f, 600f * dt);

        // En horizontal huye de ti, sin pasarse de velocidad.
        float huye = Mathf.Sign(posVirus.x - jugador.Posicion.x);
        velVirus.x = Mathf.MoveTowards(velVirus.x, huye * 55f, 250f * dt);
        esperaVirus -= dt;
        if (esperaVirus <= 0f)
        {
            esperaVirus = Random.Range(0.8f, 1.6f);
            velVirus.x = huye * 130f;   // Acelerón.
        }
        posVirus += velVirus * dt;
        // No sale de la arena: rebota en la pared y donde estaba el caballo.
        if (posVirus.x < ParedX + 10f) { posVirus.x = ParedX + 10f; velVirus.x = Mathf.Abs(velVirus.x); }
        if (posVirus.x > TopeDerecho) { posVirus.x = TopeDerecho; velVirus.x = -Mathf.Abs(velVirus.x); }

        if (destelloVirus > 0f) destelloVirus -= dt;
        dibujoVirus.sprite = virus[(int)(Time.time * 6f) % 2];
        dibujoVirus.color = destelloVirus > 0f ? new Color(1f, 1f, 1f, 0.4f) : Color.white;
        dibujoVirus.flipX = velVirus.x > 0f;
        dibujoVirus.transform.position = Piezas.Ajustar(posVirus, new Vector2(34f, 34f));
    }

    // ------------------------------------------------------------ efectos

    private void DibujarCaballo()
    {
        if (fase >= 1)
        {
            // Cerrado en las fases 1 y 2, entreabierto en la 3 y la 4, abierto en la 5 y la 6.
            dibujoCaballo.sprite = caballos[(fase - 1) / 2];
        }
        dibujoCaballo.transform.position = Piezas.Ajustar(CentroCaballo + desplazamientoCaballo, TamCaballo);
    }

    // El virus dice algo sin parar la pelea. Si ya estaba hablando, corta
    // la frase anterior.
    private void Decir(string frase)
    {
        if (hablando != null)
        {
            StopCoroutine(hablando);
        }
        hablando = StartCoroutine(dialogo.Virus(frase));
    }

    private void Trocitos(Vector2 centro, Color color, int cuantos, int orden = 40)
    {
        for (int k = 0; k < cuantos; k++)
        {
            SpriteRenderer r = Piezas.Crear(cuadrado, color, orden, transform, "Trocito");
            r.transform.localScale = new Vector3(0.5f, 0.5f, 1f);
            float a = Random.value * Mathf.PI * 2f;
            Vector2 v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(50f, 120f) + new Vector2(0f, 40f);
            r.gameObject.AddComponent<Trozo>().Lanzar(centro, v, new Vector2(2f, 2f), Random.Range(0.4f, 0.7f), -300f);
        }
    }

    // La cámara tiembla un momento (pisotones, golpes).
    private void LateUpdate()
    {
        if (temblor > 0f)
        {
            temblor -= Time.deltaTime;
            camara.transform.position = new Vector3(Random.Range(-2, 3), Random.Range(-1, 2), -10f);
        }
        else
        {
            camara.transform.position = new Vector3(0f, 0f, -10f);
        }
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
