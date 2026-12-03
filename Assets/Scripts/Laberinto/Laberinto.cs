using System.Collections;           // IEnumerator, para las corrutinas
using System.Collections.Generic;   // Dictionary, List
using UnityEngine;                  // Lo básico de Unity
using UnityEngine.UI;               // Text

// El mundo Laberinto (la base):
//   - El reloj empieza en 3:00 y baja. Hay que aguantar hasta 0:00.
//   - Cada punto pequeño que comes quita 1 segundo al reloj.
//   - Un punto grande asusta a los Error: durante un rato te los puedes
//     comer, y cada uno quita 10 segundos. El que te comes vuelve a la casa
//     convertido en un cursor y allí se vuelve a escribir.
//   - Si un Error te pilla, parpadeas y durante 2 segundos no te pueden pillar.
//   - El bug, desde 1:00: el virus avisa, los Error saltan a otras casillas
//     (avisando antes con un cuadrado verde y nunca cerca de ti).
// La escena empieza igual que acaba el paso desde Enjambre: paredes, puntos,
// el cubo abajo del todo y el reloj en 3:00. El reloj y los Error esperan a que
// te muevas por primera vez.

public class Laberinto : MonoBehaviour
{
    [Header("Piezas de la escena")]
    [SerializeField] private Cubo cubo;
    [SerializeField] private Text reloj;
    [SerializeField] private Sprite cuadrado;
    [SerializeField] private Dialogo dialogo;
    [SerializeField] private PasoSalto pasoSalto;   // El paso a Salto, al llegar a 0:00.

    [Header("Dibujos de los Error")]
    [Tooltip("Por colores: Rojo 0-3, Ocre 0-3, Verde 0-3, Azul 0-3.")]
    [SerializeField] private Sprite[] errores = new Sprite[16];
    [SerializeField] private Sprite[] miedo = new Sprite[4];
    [SerializeField] private Sprite[] miedoFin = new Sprite[4];

    [Header("Reglas")]
    [Tooltip("Segundos del reloj al empezar.")]
    [SerializeField] private float segundos = 180f;
    [SerializeField] private float porPunto = 1f;
    [SerializeField] private float porError = 10f;
    [Tooltip("Segundos que dura el miedo después de un punto grande.")]
    [SerializeField] private float duracionMiedo = 7f;

    [Header("Error")]
    [SerializeField] private float velocidadError = 52f;
    [SerializeField] private float velocidadMiedo = 34f;
    [SerializeField] private float velocidadVuelta = 130f;
    [Tooltip("Segundos hasta que sale el primero, y entre uno y otro.")]
    [SerializeField] private float primeraSalida = 1.5f;
    [SerializeField] private float entreSalidas = 3f;
    [Tooltip("Lo que tarda en volver a salir el que te has comido.")]
    [SerializeField] private float vueltaASalir = 2f;
    [Tooltip("La forma de ser de cada uno (rojo, ocre, verde, azul).")]
    [SerializeField] private EnemigoError.Caracter[] caracteres =
    {
        EnemigoError.Caracter.Cazador, EnemigoError.Caracter.Esquinas,
        EnemigoError.Caracter.Paseante, EnemigoError.Caracter.Paseante,
    };

    [Header("Bug (desde 1:00)")]
    [Tooltip("Segundos que quedan en el reloj cuando empieza el bug.")]
    [SerializeField] private float empiezaBug = 60f;
    [Tooltip("Cada cuánto salta cada Error.")]
    [SerializeField] private float cadaSalto = 5f;
    [Tooltip("Segundos de aviso antes de saltar.")]
    [SerializeField] private float avisoSalto = 1f;
    [Tooltip("Casillas: un Error nunca aparece más cerca de ti que esto.")]
    [SerializeField] private float areaSegura = 5f;
    [TextArea] [SerializeField] private string fraseBug =
        "> Un minuto.\n> Les he enseñado a saltar. Atento al verde.";

    private static readonly Vector2 TamChoque = new Vector2(8f, 8f);
    private static readonly Color Verde = new Color32(72, 181, 111, 255);
    private bool bug;

    private readonly Dictionary<Vector2Int, SpriteRenderer> puntos = new Dictionary<Vector2Int, SpriteRenderer>();
    private readonly Dictionary<Vector2Int, SpriteRenderer> grandes = new Dictionary<Vector2Int, SpriteRenderer>();
    private readonly List<EnemigoError> enemigos = new List<EnemigoError>();
    private readonly List<SpriteRenderer> paredes = new List<SpriteRenderer>();   // Para el paso a Salto.
    private float queda;
    private float animacion;

    public bool Jugando { get; private set; }
    public bool HayMiedo => MiedoQueda > 0f;
    public float MiedoQueda { get; private set; }
    public Vector2 Jugador => cubo.Posicion;
    public float VelocidadError => velocidadError;
    public float VelocidadMiedo => velocidadMiedo;
    public float VelocidadVuelta => velocidadVuelta;

    private void Awake()
    {
        // En el reto del jefe final: solo 30 segundos, los Error saltan desde
        // el principio y más a menudo, salen antes, corren más y todos van a por ti.
        if (Reto.En(4))
        {
            segundos = 30f;
            empiezaBug = 31f;
            cadaSalto = 2.5f;
            primeraSalida = 0.6f;
            entreSalidas = 0.6f;
            velocidadError *= 1.2f;
            caracteres = new[]
            {
                EnemigoError.Caracter.Cazador, EnemigoError.Caracter.Cazador,
                EnemigoError.Caracter.Cazador, EnemigoError.Caracter.Cazador,
            };
            fraseBug = "> 30 segundos.\n> Atento al verde.";
        }

        // Todo se dibuja ya en Awake, antes del primer fotograma: así se ve
        // igual que el último del paso desde Enjambre.
        foreach (Mapa.Tramo t in Mapa.Tramos)
        {
            paredes.Add(Mapa.DibujarTramo(t, cuadrado, transform));
        }
        foreach (Vector2Int c in Mapa.Puntos)
        {
            puntos[c] = Mapa.DibujarPunto(c, false, cuadrado, transform);
        }
        foreach (Vector2Int c in Mapa.PuntosGrandes)
        {
            grandes[c] = Mapa.DibujarPunto(c, true, cuadrado, transform);
        }
        queda = segundos;
        EscribirReloj();
        Jugando = true;
    }

    private IEnumerator Start()
    {
        // Los cuatro Error se escriben en la casa, dos a cada lado, y van
        // saliendo de uno en uno.
        Vector2Int[] sitios =
        {
            new Vector2Int(Mapa.CasaX - 2, Mapa.CasaY - 1), new Vector2Int(Mapa.CasaX + 2, Mapa.CasaY - 1),
            new Vector2Int(Mapa.CasaX - 2, Mapa.CasaY + 1), new Vector2Int(Mapa.CasaX + 2, Mapa.CasaY + 1),
        };
        yield return new WaitForSeconds(primeraSalida * 0.5f);
        for (int i = 0; i < 4; i++)
        {
            EnemigoError e = new GameObject("Error").AddComponent<EnemigoError>();
            e.transform.SetParent(transform, false);
            Sprite[] suyos = { errores[i * 4], errores[i * 4 + 1], errores[i * 4 + 2], errores[i * 4 + 3] };
            e.Preparar(this, suyos, miedo, miedoFin, cuadrado, sitios[i], caracteres[i]);
            enemigos.Add(e);
        }
        // Salen cuando empiezas a moverte: así nadie te pilla nada más llegar.
        while (!cubo.EnMarcha)
        {
            yield return null;
        }
        yield return new WaitForSeconds(primeraSalida * 0.5f);
        foreach (EnemigoError e in enemigos)
        {
            e.Soltar();
            yield return new WaitForSeconds(entreSalidas);
        }
    }

    private void Update()
    {
        animacion += Time.deltaTime;

        // Los puntos grandes parpadean, como en el paso desde Enjambre.
        foreach (SpriteRenderer g in grandes.Values)
        {
            // +4,6: el paso desde Enjambre dura 4,6 segundos; así el parpadeo sigue igual.
            g.enabled = PasoLaberinto.PuntoGrandeVisible(animacion + 4.6f);
        }

        if (!Jugando)
        {
            return;
        }

        // El reloj no corre hasta que te mueves por primera vez.
        if (cubo.EnMarcha)
        {
            Restar(Time.deltaTime);
        }

        // A 1:00 empieza el bug.
        if (!bug && Jugando && queda <= empiezaBug)
        {
            bug = true;
            StartCoroutine(Saltos());
            if (dialogo != null)
            {
                StartCoroutine(dialogo.Virus(fraseBug));
            }
        }

        if (MiedoQueda > 0f)
        {
            MiedoQueda -= Time.deltaTime;
            if (MiedoQueda <= 0f)
            {
                foreach (EnemigoError e in enemigos) e.SeAcabaElMiedo();
            }
        }

        // ¿Choca el cubo con algún Error?
        foreach (EnemigoError e in enemigos)
        {
            if (!Piezas.Choca(cubo.Posicion, TamChoque, e.Posicion, TamChoque))
            {
                continue;
            }
            if (e.Comestible)
            {
                e.Comido();
                Restar(porError);
            }
            else if (e.Peligroso && !cubo.Inmune)
            {
                cubo.Golpe();
                Debug.Log("Laberinto: te ha pillado un Error.");
            }
        }
    }

    // El cubo llega al centro de una casilla: si hay un punto, se lo come.
    public void Llegar(Vector2Int c)
    {
        if (puntos.TryGetValue(c, out SpriteRenderer punto))
        {
            Destroy(punto.gameObject);
            puntos.Remove(c);
            Restar(porPunto);
        }
        if (grandes.TryGetValue(c, out SpriteRenderer grande))
        {
            Destroy(grande.gameObject);
            grandes.Remove(c);
            MiedoQueda = duracionMiedo;
            foreach (EnemigoError e in enemigos) e.Asustar();
        }
    }

    // --- EL BUG ---------------------------------------------------------------

    // Por turnos: cada Error salta cada "cadaSalto" segundos, pero no todos a
    // la vez (con 4 Error y 5 segundos, salta uno cada 1,25 segundos).
    private IEnumerator Saltos()
    {
        int turno = 0;
        while (Jugando)
        {
            yield return new WaitForSeconds(cadaSalto / enemigos.Count);
            EnemigoError e = enemigos[turno % enemigos.Count];
            turno++;
            if (e.PuedeSaltar && BuscarDestino(out Vector2Int d))
            {
                e.AvisarSalto(d, avisoSalto);
            }
        }
    }

    // Una casilla de pasillo al azar, fuera de la casa y lejos de ti.
    private bool BuscarDestino(out Vector2Int d)
    {
        for (int intento = 0; intento < 60; intento++)
        {
            d = new Vector2Int(Random.Range(1, Mapa.Ancho - 1), Random.Range(1, Mapa.Alto - 1));
            if (!Mapa.EsMuro(d) && !Mapa.EnCasa(d) && LejosDelJugador(d))
            {
                return true;
            }
        }
        d = Vector2Int.zero;
        return false;
    }

    // ¿Está esta casilla a "areaSegura" casillas o más de ti?
    public bool LejosDelJugador(Vector2Int d)
    {
        return Vector2.Distance(Mapa.Centro(d), cubo.Posicion) >= areaSegura * Mapa.Casilla;
    }

    // Unas chispas verdes donde desaparece y donde aparece un Error que salta.
    public void Chispas(Vector2 centro)
    {
        for (int k = 0; k < 8; k++)
        {
            SpriteRenderer r = Piezas.Crear(cuadrado, Verde, 5, transform, "Chispa");
            r.transform.localScale = new Vector3(0.5f, 0.5f, 1f);
            float angulo = k * Mathf.PI / 4f;
            Vector2 velocidad = new Vector2(Mathf.Cos(angulo), Mathf.Sin(angulo)) * 60f;
            r.gameObject.AddComponent<Trozo>().Lanzar(centro, velocidad, new Vector2(2f, 2f), 0.3f, 0f);
        }
    }

    // Un Error comido ha llegado a casa: en un rato vuelve a salir.
    public void Volver(EnemigoError e)
    {
        StartCoroutine(SalirLuego(e));
    }

    private IEnumerator SalirLuego(EnemigoError e)
    {
        yield return new WaitForSeconds(vueltaASalir);
        e.Soltar();
    }

    private void Restar(float s)
    {
        queda = Mathf.Max(0f, queda - s);
        EscribirReloj();
        if (queda <= 0f && Jugando)
        {
            Jugando = false;
            cubo.Controlable = false;
            StopAllCoroutines();   // Se acaban los saltos.

            // Se apagan todos los puntos que quedaban.
            foreach (SpriteRenderer p in puntos.Values) Destroy(p.gameObject);
            foreach (SpriteRenderer g in grandes.Values) Destroy(g.gameObject);
            puntos.Clear();
            grandes.Clear();

            // En el reto, vuelves a la pelea final en vez de ir a Salto.
            if (Reto.En(4))
            {
                Reto.Ganar();
                return;
            }
            pasoSalto.Empezar(paredes, enemigos, cubo);
        }
    }

    // "m:ss". CeilToInt redondea hacia arriba: con 2,3 segundos se ve 0:03.
    private void EscribirReloj()
    {
        int total = Mathf.CeilToInt(queda);
        reloj.text = (total / 60) + ":" + (total % 60).ToString("00");
    }
}
