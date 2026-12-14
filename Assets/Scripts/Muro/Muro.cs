using System.Collections;          // IEnumerator, para las corrutinas
using System.Collections.Generic;  // List y HashSet
using UnityEngine;                 // Lo básico de Unity

// Lleva la partida del Muro: sabe qué ladrillos quedan, rompe los que toca
// una pelota, la acelera cada vez que cae otro 10 % del muro y la vuelve a
// sacar si se pierde. También reparte los power-ups de doble bola y avisa
// al bug y al final cuando toca.

public class Muro : MonoBehaviour
{
    [Tooltip("La pelota del principio. Las demás son copias suyas.")]
    [SerializeField] private PelotaMuro pelota;

    [Tooltip("El objeto que tiene todos los ladrillos como hijos.")]
    [SerializeField] private Transform ladrillos;

    [Tooltip("Cada cuántos ladrillos rotos ganas una moneda.")]
    [SerializeField] private int ladrillosPorMoneda = 10;

    [SerializeField] private Transform pala;

    [Header("Velocidad")]
    [Tooltip("Píxeles por segundo de la pelota al empezar.")]
    [SerializeField] private float velocidadInicial = 160f;

    [Tooltip("Cuánto más rápida va cada vez que rompes otro 10 % del muro.")]
    [SerializeField] private float aumentoPorTramo = 12f;

    [Header("Saque")]
    [Tooltip("Segundos que la pelota se queda en tu pala antes de salir.")]
    [SerializeField] private float esperaSaque = 1f;

    [Header("Power-ups")]
    [Tooltip("El icono de doble bola que cae (un prefab o un objeto escondido).")]
    [SerializeField] private PowerUpMuro iconoPowerUp;

    [Tooltip("Cuántos ladrillos de cada fila llevan power-up.")]
    [SerializeField] private int porFila = 2;

    [Tooltip("El dibujo blanco de 4 x 4, para las marcas de los ladrillos.")]
    [SerializeField] private Sprite cuadrado;

    [Header("Bug")]
    [Tooltip("Cuando quede esta parte de ladrillos (0,3 = el 30 %), empieza el bug.")]
    [SerializeField] private float parteParaBug = 0.3f;
    [SerializeField] private FalloMuro fallo;

    [Tooltip("En cuántos huecos de ladrillos rotos aparece un agujero de terminal.")]
    [SerializeField] private int agujeros = 3;

    [Header("Final")]
    [SerializeField] private FinalMuro final;


    // Los ladrillos que siguen en pie. Las pelotas los leen para ver si chocan.
    private readonly List<Transform> enPie = new List<Transform>();
    public List<Transform> LadrillosEnPie => enPie;

    // Las pelotas que hay en juego ahora mismo (al menos una).
    private readonly List<PelotaMuro> pelotas = new List<PelotaMuro>();

    // Los ladrillos que llevan power-up dentro. Un HashSet es como una lista,
    // pero muy rápido para preguntar "¿está este dentro?".
    private readonly HashSet<Transform> conPowerUp = new HashSet<Transform>();

    // Los iconos que están cayendo ahora.
    private readonly List<PowerUpMuro> cayendo = new List<PowerUpMuro>();

    // Dónde estaban los ladrillos rotos: ahí pondrá el bug sus agujeros.
    private readonly List<Vector2> sitiosRotos = new List<Vector2>();

    // ---- Power-ups del modo minijuegos
    private const float DuraEfecto = 8f;      // Disparar, velocidad y ralentizar.
    private const float DuraPala = 10f;       // Pala grande o pequeña.
    private const float CadaDisparo = 0.35f;
    private float relojDisparar, relojVelocidad, relojPala, relojBala;
    private SpriteRenderer dibujoEscudo;

    // Cuánto de grande está la pala: 1 normal, 1,5 agrandada, 0,6 encogida.
    // No vale mirar su localScale: la pala de siempre es un cuadradito de
    // 4 x 4 estirado x10, y las skins van sin estirar. Con esto da igual.
    // Lo leen las pelotas y los power-ups para saber cuánto mide.
    public float TamanoPala { get; private set; } = 1f;
    private Vector3 escalaPala;   // El estirado normal de la pala (se apunta la primera vez que cambia).

    // ¿Hay escudo bajo la pala? Lo leen las pelotas.
    public bool Escudo => dibujoEscudo != null;
    public float AlturaEscudo => pala.position.y - 12f;
    public Vector2 MedioLadrillo => pelota.MedioLadrillo;

    private int total;        // Cuántos había al empezar.
    private bool bugEmpezado; // Para avisar del bug una sola vez.
    private float velocidad;  // La velocidad actual de todas las pelotas.

    // Estos se ven en el Inspector mientras juegas.
    [SerializeField] private int rotos;
    [SerializeField] private int quedan;

    private IEnumerator Start()
    {
        // En el reto del jefe final solo queda una fila: la de más abajo.
        if (Reto.En(2))
        {
            DejarUnaFila();
        }

        // Recorremos los hijos de "ladrillos" y apuntamos los que están activos.
        foreach (Transform ladrillo in ladrillos)
        {
            if (ladrillo.gameObject.activeSelf)
            {
                enPie.Add(ladrillo);
            }
        }

        total = enPie.Count;
        quedan = total;
        PelotaMuro.Multiplicador = 1f;   // Por si quedó cambiado de otra ronda.

        RepartirPowerUps();

        velocidad = velocidadInicial;
        pelotas.Add(pelota);
        pelota.Velocidad = velocidad;
        pelota.Pegar();

        // Empieza igual que acabó Rebote: la pelota sobre tu pala. Tras un
        // momento, sale sola.
        yield return Sacar();
    }

    // Esconde todos los ladrillos menos los de la fila de más abajo (la que
    // tiene la "y" más pequeña). Los escondidos no cuentan para nada.
    private void DejarUnaFila()
    {
        float abajo = float.MaxValue;
        foreach (Transform l in ladrillos)
        {
            if (l.gameObject.activeSelf)
            {
                abajo = Mathf.Min(abajo, l.position.y);
            }
        }
        foreach (Transform l in ladrillos)
        {
            if (l.position.y > abajo + 1f)
            {
                l.gameObject.SetActive(false);
            }
        }
    }

    // Elige "porFila" ladrillos al azar de cada fila para que lleven power-up,
    // y le pone dos puntitos para que sepas que tiene algo dentro.
    private void RepartirPowerUps()
    {
        // Agrupamos los ladrillos por filas. La fila 0 está en y = 89 y cada
        // fila baja 16 píxeles. Un Dictionary guarda parejas clave → valor:
        // aquí, número de fila → lista de sus ladrillos.
        Dictionary<int, List<Transform>> filas = new Dictionary<int, List<Transform>>();
        foreach (Transform l in enPie)
        {
            int fila = Mathf.RoundToInt((89f - l.position.y) / 16f);
            if (!filas.ContainsKey(fila))
            {
                filas[fila] = new List<Transform>();
            }
            filas[fila].Add(l);
        }

        // "Values" son las listas de cada fila. Como el azar cambia en cada
        // partida, el power-up nunca está en el mismo sitio.
        foreach (List<Transform> fila in filas.Values)
        {
            // Elegimos "porFila" ladrillos distintos: sacamos uno al azar de
            // la lista cada vez, así no puede salir el mismo dos veces.
            for (int k = 0; k < porFila && fila.Count > 0; k++)
            {
                int i = Random.Range(0, fila.Count);
                Transform elegido = fila[i];
                fila.RemoveAt(i);
                conPowerUp.Add(elegido);
                Marcar(elegido, -3.5f);
                Marcar(elegido, 3.5f);
            }
        }
    }

    // Pone un puntito crema de 3 x 2 en el ladrillo, desplazado "x" píxeles
    // de su centro. Va colgado del ladrillo: se mueve y se esconde con él.
    private void Marcar(Transform ladrillo, float x)
    {
        SpriteRenderer marca = new GameObject("Marca").AddComponent<SpriteRenderer>();
        marca.sprite = cuadrado;
        marca.color = new Color32(240, 228, 200, 255);
        marca.sortingOrder = 4;
        marca.transform.SetParent(ladrillo, false);

        // El hijo hereda la escala del padre (10 x 3), así que dividimos:
        // queremos 3 x 2 píxeles y el cuadrado mide 4.
        Vector3 escala = ladrillo.localScale;
        marca.transform.localScale = new Vector3(3f / 4f / escala.x, 2f / 4f / escala.y, 1f);
        marca.transform.localPosition = new Vector3(x / escala.x, 0f, 0f);
    }

    // La llama una pelota al chocar con un ladrillo.
    public void Romper(Transform ladrillo, PelotaMuro quien)
    {
        // Lo quitamos de la lista y lo escondemos. No lo borramos: esconderlo
        // es más barato y el final aún lo necesita para verlo romperse.
        enPie.Remove(ladrillo);
        ladrillo.gameObject.SetActive(false);
        Sonido.Efecto("Ladrillo");
        Sonido.Avanzar();   // Cada ladrillo, un poco más de música.
        sitiosRotos.Add(ladrillo.position);

        rotos++;
        quedan = enPie.Count;
        Minijuegos.Sumar();   // En el modo minijuegos, cada ladrillo es un punto.

        // Cada 10 ladrillos rotos, una moneda (en los retos del jefe, no).
        // "%" es el resto de dividir: 10 % 10 da 0, 20 % 10 también...
        if (rotos % ladrillosPorMoneda == 0 && Progreso.DaMonedas)
        {
            Progreso.SumarMoneda();
        }

        // La velocidad sube a saltos: cada vez que rompes otro 10 % del muro.
        // Con 40 ladrillos, un tramo son 4. "/" entre enteros quita los decimales:
        // 7 / 4 da 1, así que con 7 rotos llevas 1 tramo y con 8, 2.
        int tramo = Mathf.Max(1, total / 10);
        int tramos = rotos / tramo;
        velocidad = velocidadInicial + aumentoPorTramo * tramos;
        foreach (PelotaMuro p in pelotas)
        {
            p.Velocidad = velocidad;
        }

        // ¿Ya no queda ninguno? El último se rompe en alas.
        if (quedan == 0)
        {
            Terminar(ladrillo, quien);
            return;
        }

        // ¿Llevaba power-up? Entonces suelta el icono.
        // Remove devuelve true si estaba en la lista (y lo quita).
        if (conPowerUp.Remove(ladrillo))
        {
            SoltarPowerUp(ladrillo.position);
        }

        // ¿Queda ya poco muro? Entonces empieza a romperse el juego.
        // Con 40 ladrillos y 0,3, empieza cuando quedan 12.
        if (!bugEmpezado && quedan <= total * parteParaBug)
        {
            bugEmpezado = true;
            if (fallo != null)
            {
                fallo.Empezar(enPie, ElegirHuecos());
            }
        }
    }

    // El final: se paran las pelotas, se quitan los iconos y empieza la nave.
    private void Terminar(Transform ultimo, PelotaMuro quien)
    {
        // StopAllCoroutines corta un saque que estuviera esperando.
        StopAllCoroutines();

        foreach (PelotaMuro p in pelotas)
        {
            p.Parar();

            // Solo se queda a la vista la que ha roto el último ladrillo.
            if (p != quien)
            {
                p.gameObject.SetActive(false);
            }
        }

        foreach (PowerUpMuro icono in cayendo)
        {
            Destroy(icono.gameObject);
        }
        cayendo.Clear();

        // En el modo minijuegos: otro muro, más rápido.
        if (Minijuegos.Activo)
        {
            Minijuegos.Siguiente();
            return;
        }

        // En el reto, no hay nave: vuelves a la pelea final.
        if (Reto.En(2))
        {
            Reto.Ganar();
            return;
        }

        if (final != null)
        {
            final.Empezar(ultimo, quien);
        }
    }

    // Crea un icono de doble bola donde estaba el ladrillo.
    private void SoltarPowerUp(Vector3 donde)
    {
        // Instantiate hace una copia del objeto. La copia nace activa aunque
        // el original esté escondido, porque la activamos nosotros.
        PowerUpMuro icono = Instantiate(iconoPowerUp, donde, Quaternion.identity);
        icono.gameObject.SetActive(true);
        icono.Preparar(pala, this);
        // En el modo minijuegos sale cualquiera (la doble bola, un poco más a menudo).
        if (Minijuegos.Activo)
        {
            int r = Random.Range(0, 9);   // 0-8: 0, 1 y 2 = doble bola; el resto, uno de cada.
            icono.Poner(r < 3 ? PowerUpMuro.Tipo.Doble : (PowerUpMuro.Tipo)(r - 2));
        }
        cayendo.Add(icono);
    }

    // La llama el icono cuando lo coges: cada bola que tengas se partirá en
    // dos la próxima vez que toque tu pala. Así salen hacia arriba, desde
    // la pala, y no se pierden por partirse en el aire.
    public void PowerUpCogido(PowerUpMuro icono)
    {
        cayendo.Remove(icono);
        Sonido.Efecto("PowerUp");
        Destroy(icono.gameObject);
        switch (icono.Cual)
        {
            case PowerUpMuro.Tipo.Doble:
                foreach (PelotaMuro p in pelotas)
                {
                    p.PorDividir = true;
                }
                break;
            case PowerUpMuro.Tipo.Disparar:
                relojDisparar = DuraEfecto;
                break;
            case PowerUpMuro.Tipo.Escudo:
                if (dibujoEscudo == null)
                {
                    // Una línea azul de pared a pared, por debajo de la pala.
                    dibujoEscudo = Piezas.Crear(cuadrado, new Color32(111, 195, 255, 255), 2, transform, "Escudo");
                    dibujoEscudo.transform.localScale = new Vector3(117f, 0.5f, 1f);   // 468 x 2 píxeles.
                    dibujoEscudo.transform.position = new Vector3(0f, AlturaEscudo - 1f, 0f);
                }
                break;
            case PowerUpMuro.Tipo.Velocidad:
                PelotaMuro.Multiplicador = 1.4f;
                relojVelocidad = DuraEfecto;
                break;
            case PowerUpMuro.Tipo.Ralentizar:
                PelotaMuro.Multiplicador = 0.6f;
                relojVelocidad = DuraEfecto;
                break;
            case PowerUpMuro.Tipo.Grande:
                CambiarPala(1.5f);
                relojPala = DuraPala;
                break;
            case PowerUpMuro.Tipo.Pequena:
                CambiarPala(0.6f);
                relojPala = DuraPala;
                break;
        }
    }

    // Agranda o encoge la pala a lo ancho (1 = como siempre).
    private void CambiarPala(float tamano)
    {
        if (escalaPala == Vector3.zero)
        {
            escalaPala = pala.localScale;   // Aún no la hemos tocado: esta es la normal.
        }
        TamanoPala = tamano;
        pala.localScale = new Vector3(escalaPala.x * tamano, escalaPala.y, escalaPala.z);
    }

    // Una bola ha rebotado en el escudo: se gasta.
    public void GastarEscudo()
    {
        if (dibujoEscudo != null)
        {
            Destroy(dibujoEscudo.gameObject);
            dibujoEscudo = null;
        }
    }

    // Cada fotograma: los relojes de los power-ups con tiempo.
    private void Update()
    {
        float dt = Time.deltaTime;
        if (relojDisparar > 0f)
        {
            relojDisparar -= dt;
            relojBala -= dt;
            if (relojBala <= 0f)
            {
                // Dos balitas, una por cada punta de la pala.
                relojBala = CadaDisparo;
                float media = 18f * TamanoPala;
                BalaMuro.Crear(this, cuadrado, (Vector2)pala.position + new Vector2(-media, 6f));
                BalaMuro.Crear(this, cuadrado, (Vector2)pala.position + new Vector2(media, 6f));
            }
        }
        if (relojVelocidad > 0f)
        {
            relojVelocidad -= dt;
            if (relojVelocidad <= 0f) PelotaMuro.Multiplicador = 1f;
        }
        if (relojPala > 0f)
        {
            relojPala -= dt;
            if (relojPala <= 0f) CambiarPala(1f);
        }
    }

    // Una bola con el power-up pendiente ha tocado la pala: se duplican
    // TODAS las bolas que haya en pantalla, no solo esa.
    public void DividirEnPala(PelotaMuro p)
    {
        // Copiamos la lista: vamos a añadir bolas nuevas mientras la recorremos.
        List<PelotaMuro> ahora = new List<PelotaMuro>(pelotas);
        foreach (PelotaMuro b in ahora)
        {
            b.PorDividir = false;   // El power-up se gasta en este toque.
            if (!b.gameObject.activeSelf)
            {
                continue;
            }
            // Instantiate copia el objeto entero; luego Dividir la coloca justo
            // donde está la original y las separa unos grados a cada lado. Con
            // un poco de azar, dos bolas nunca acaban en el mismo camino.
            PelotaMuro nueva = Instantiate(pelota);
            nueva.gameObject.SetActive(true);
            b.Dividir(nueva, Random.Range(15f, 30f));
            pelotas.Add(nueva);
        }
    }

    // La llama el icono cuando se te escapa por abajo.
    public void PowerUpPerdido(PowerUpMuro icono)
    {
        cayendo.Remove(icono);
        Destroy(icono.gameObject);
    }

    // Elige al azar unos cuantos sitios de ladrillos rotos para los agujeros.
    private List<Vector2> ElegirHuecos()
    {
        // Copiamos la lista para poder quitar los elegidos sin tocar la original.
        List<Vector2> libres = new List<Vector2>(sitiosRotos);
        List<Vector2> elegidos = new List<Vector2>();

        while (elegidos.Count < agujeros && libres.Count > 0)
        {
            int i = Random.Range(0, libres.Count);
            elegidos.Add(libres[i]);
            libres.RemoveAt(i);
        }

        return elegidos;
    }

    // La llama una pelota cuando se cae por abajo.
    public void PelotaPerdida(PelotaMuro cual)
    {
        // Si quedan más bolas en juego, esta simplemente desaparece.
        if (pelotas.Count > 1)
        {
            pelotas.Remove(cual);
            cual.gameObject.SetActive(false);

            // No borramos la pelota original: las copias nuevas salen de ella.
            if (cual != pelota)
            {
                Destroy(cual.gameObject);
            }
            return;
        }

        // Era la última: te has quedado sin bolas y pierdes una vida.
        Vidas.Perder();

        cual.Pegar();
        StartCoroutine(Sacar());
    }

    // Espera un poco con la pelota pegada a la pala y la lanza.
    private IEnumerator Sacar()
    {
        yield return new WaitForSeconds(esperaSaque);

        // Si un power-up ya la ha lanzado mientras esperaba, no la tocamos.
        if (!pelotas[0].EnJuego)
        {
            pelotas[0].Lanzar();
        }
    }
}
