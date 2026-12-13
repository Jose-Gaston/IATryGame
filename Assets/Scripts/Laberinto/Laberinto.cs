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

    [Header("Monedas")]
    [Tooltip("Los 4 dibujos de la moneda girando (los de Salto).")]
    [SerializeField] private Sprite[] moneda = new Sprite[4];
    [Tooltip("Cada cuántos segundos sale una tanda de monedas.")]
    [SerializeField] private float cadaMonedas = 5f;
    [Tooltip("Cuántas puede haber a la vez como mucho.")]
    [SerializeField] private int maxMonedas = 4;
    [Tooltip("Lo que vale cada una (en medio).")]
    [SerializeField] private int valorMoneda = 2;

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
    private readonly List<MonedaEnjambre> monedas = new List<MonedaEnjambre>();
    private float relojMonedas;

    public bool Jugando { get; private set; }
    public bool HayMiedo => MiedoQueda > 0f;
    public float MiedoQueda { get; private set; }
    public Vector2 Jugador => cubo.Posicion;
    public float DuracionMiedo => duracionMiedo;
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
            // En el modo minijuegos, alguno sale de color (el dorado va aparte).
            int nivel = MonstruosColor.Elegir(Minijuegos.Ronda, false);
            if (nivel > 0)
            {
                e.PonerColor(nivel, DibujosDeColor(nivel));
            }
            enemigos.Add(e);
        }
        if (Minijuegos.Activo)
        {
            StartCoroutine(ErrorDorado());
        }
        // Salen cuando empiezas a moverte: así nadie te pilla nada más llegar.
        while (!cubo.EnMarcha)
        {
            yield return null;
        }
        yield return new WaitForSeconds(primeraSalida * 0.5f);
        // Sobre una copia (ToArray): mientras esperamos puede llegar el dorado
        // a la lista, y una lista no se puede cambiar mientras se recorre.
        foreach (EnemigoError e in enemigos.ToArray())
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

        Monedas();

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

        // ¿Choca el cubo con algún Error? (Al revés: el dorado se quita de la lista.)
        for (int i = enemigos.Count - 1; i >= 0; i--)
        {
            EnemigoError e = enemigos[i];
            if (!Piezas.Choca(cubo.Posicion, TamChoque, e.Posicion, TamChoque))
            {
                continue;
            }
            if (e.Comestible && e.EsDorado)
            {
                ComerDorado(e);
            }
            else if (e.Comestible)
            {
                e.Comido();
                Restar(porError);
                Minijuegos.Sumar(MonstruosColor.Puntos(5, e.Nivel));   // 5 puntos x su color.
            }
            else if (e.Peligroso && !cubo.Inmune)
            {
                cubo.Golpe();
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
            Minijuegos.Sumar();   // En el modo minijuegos, cada punto comido es un punto.
            Sonido.Efecto("ComerPunto");
            Sonido.Avanzar();   // La música nace de los puntos que comes.
        }
        if (grandes.TryGetValue(c, out SpriteRenderer grande))
        {
            Destroy(grande.gameObject);
            grandes.Remove(c);
            MiedoQueda = duracionMiedo;
            foreach (EnemigoError e in enemigos) e.Asustar();
        }

        // ¿Te los has comido todos? También se acaba (aunque quede reloj).
        if (Jugando && puntos.Count == 0 && grandes.Count == 0)
        {
            Terminar();
        }
    }

    // --- ERRORES DE COLOR (modo minijuegos) -----------------------------------

    // Los 4 dibujos de un Error de color: los 2 de Quest, repetidos (0, 1, 0, 1).
    private static Sprite[] DibujosDeColor(int nivel)
    {
        Sprite[] dos = MonstruosColor.Dibujos("ReinoOleadas/E_Error", nivel, 2);
        return new[] { dos[0], dos[1], dos[0], dos[1] };
    }

    // Desde la tercera ronda puede salir un Error dorado (cada ronda es más
    // fácil que salga). Aparece lejos de ti, huye y, si no lo pillas en
    // 14 segundos, se va.
    private IEnumerator ErrorDorado()
    {
        int ronda = Minijuegos.Ronda;
        if (ronda < 2 || Random.value > Mathf.Min(0.7f, 0.3f + 0.1f * (ronda - 2)))
        {
            yield break;
        }
        while (!cubo.EnMarcha)
        {
            yield return null;
        }
        yield return new WaitForSeconds(Random.Range(8f, 20f));
        if (!Jugando || !BuscarDestino(out Vector2Int sitio))
        {
            yield break;
        }
        EnemigoError e = new GameObject("ErrorDorado").AddComponent<EnemigoError>();
        e.transform.SetParent(transform, false);
        Sprite[] dorados = DibujosDeColor(MonstruosColor.Dorado);
        e.Preparar(this, dorados, miedo, miedoFin, cuadrado, sitio, EnemigoError.Caracter.Paseante);
        e.PonerColor(MonstruosColor.Dorado, null);
        e.Soltar();   // Sale en cuanto se acaba de escribir.
        enemigos.Add(e);

        yield return new WaitForSeconds(14f);
        if (e != null && enemigos.Contains(e))
        {
            Chispas(e.Posicion);
            enemigos.Remove(e);
            e.Quitar();
        }
    }

    // Te comes el dorado: gold (5 + media ronda) y 50 puntos (5 x 10).
    private void ComerDorado(EnemigoError e)
    {
        Progreso.Ganar(5 + Minijuegos.Ronda / 2);
        Minijuegos.Sumar(MonstruosColor.Puntos(5, MonstruosColor.Dorado));
        Sonido.Efecto("Moneda");
        Chispas(e.Posicion);
        enemigos.Remove(e);
        e.Quitar();
    }

    // --- MONEDAS --------------------------------------------------------------

    // Cada "cadaMonedas" segundos salen monedas en pasillos al azar hasta
    // tener "maxMonedas" a la vez. Pasa por encima para cogerlas.
    private void Monedas()
    {
        // ¿Has cogido alguna?
        for (int i = monedas.Count - 1; i >= 0; i--)
        {
            if (Piezas.Choca(cubo.Posicion, TamChoque, monedas[i].Posicion, MonedaEnjambre.Tam))
            {
                Progreso.Ganar(valorMoneda);   // Se guarda para siempre.
                Sonido.Efecto("Moneda");
                Chispas(monedas[i].Posicion);
                Destroy(monedas[i].gameObject);
                monedas.RemoveAt(i);
            }
        }

        if (!cubo.EnMarcha || moneda == null || moneda.Length == 0 || !Progreso.DaMonedas)
        {
            return;
        }
        relojMonedas += Time.deltaTime;
        if (relojMonedas < cadaMonedas)
        {
            return;
        }
        relojMonedas = 0f;

        // Rellena hasta el máximo, en sitios lejos de ti.
        while (monedas.Count < maxMonedas && BuscarDestino(out Vector2Int c))
        {
            MonedaEnjambre m = new GameObject("Moneda").AddComponent<MonedaEnjambre>();
            m.transform.SetParent(transform, false);
            // 9999 segundos: no caducan; se quedan hasta que las coges.
            m.Preparar(moneda, Mapa.Centro(c), 9999f, 1f);
            monedas.Add(m);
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
            Terminar();
        }
    }

    // Fin del Laberinto: el reloj ha llegado a 0:00 o te has comido todos los puntos.
    private void Terminar()
    {
        {
            Jugando = false;
            cubo.Controlable = false;
            StopAllCoroutines();   // Se acaban los saltos.

            // Se apagan todos los puntos (y las monedas) que quedaban.
            foreach (MonedaEnjambre m in monedas) Destroy(m.gameObject);
            monedas.Clear();
            foreach (SpriteRenderer p in puntos.Values) Destroy(p.gameObject);
            foreach (SpriteRenderer g in grandes.Values) Destroy(g.gameObject);
            puntos.Clear();
            grandes.Clear();

            // En el modo minijuegos: otro laberinto, más rápido.
            if (Minijuegos.Activo)
            {
                Minijuegos.Siguiente();
                return;
            }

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
