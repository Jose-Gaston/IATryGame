using System.Collections;          // IEnumerator, para las corrutinas
using System.Collections.Generic;  // List
using UnityEngine;                 // Lo básico de Unity

// El mundo Enjambre, de principio a fin:
//   1. Entrada: la nave baja desde el centro y aparecen las estrellas.
//   2. Primera oleada: moscas (y algún escarabajo) entran volando, se
//      colocan en formación y van de lado a lado disparando.
//   3. Segunda oleada: polillas (y algún escarabajo) con el fallo del virus.
//   4. La araña gigante (el miniboss).
//   5. La nave sube al centro y el protagonista habla.
//   6. Caes en picado al Laberinto (PasoLaberinto).
// También lleva todas las balas y las protecciones, y comprueba con qué chocan.

public class Enjambre : MonoBehaviour
{
    [Header("Piezas de la escena")]
    [SerializeField] private NaveJugador nave;
    [SerializeField] private Estrellas estrellas;
    [SerializeField] private FalloEnjambre fallo;
    [SerializeField] private Arana arana;
    [SerializeField] private Dialogo dialogo;
    [SerializeField] private PasoLaberinto paso;

    [Header("Dibujos")]
    [SerializeField] private Sprite cuadrado;
    [Tooltip("Por filas: Rojo A, Rojo B, Ocre A, Ocre B, Verde A, Verde B, Azul A, Azul B.")]
    [SerializeField] private Sprite[] moscas = new Sprite[8];
    [SerializeField] private Sprite[] polillas = new Sprite[8];
    [SerializeField] private Sprite[] escarabajos = new Sprite[8];
    [Tooltip("La moneda de Salto. Si falta, no salen monedas; pero se dibuja la grande de Resources/Monedas (MonedaEnjambre.Grande).")]
    [SerializeField] private Sprite[] moneda;

    [Header("Entrada")]
    [Tooltip("Segundos que tarda la nave en bajar.")]
    [SerializeField] private float bajadaNave = 1.4f;
    [Tooltip("Altura del centro de la nave mientras juegas (la misma que en el Muro).")]
    [SerializeField] private float alturaNave = -103f;
    [Tooltip("Segundos que tarda cada bicho en llegar a su hueco.")]
    [SerializeField] private float vuelo = 1.3f;

    [Header("Formación")]
    [SerializeField] private int columnas = 7;
    [SerializeField] private int filas = 4;
    [Tooltip("Píxeles entre el centro de un bicho y el del siguiente.")]
    [SerializeField] private Vector2 separacion = new Vector2(28f, 20f);
    [Tooltip("Altura de la primera fila al empezar.")]
    [SerializeField] private float arribaFormacion = 92f;
    [Tooltip("Píxeles por segundo con todos vivos y con el último vivo.")]
    [SerializeField] private Vector2 velocidadFormacion = new Vector2(14f, 44f);
    [Tooltip("Píxeles que baja la formación cada vez que toca un lado.")]
    [SerializeField] private float bajada = 4f;
    [Tooltip("Lo más que puede bajar en total, para que nunca llegue a la nave.")]
    [SerializeField] private float bajadaMaxima = 40f;
    [Range(0f, 1f)]
    [SerializeField] private float probabilidadEscarabajo = 0.15f;

    [Header("Protecciones")]
    [SerializeField] private int protecciones = 4;
    [Tooltip("Píxeles entre el centro de una protección y el de la siguiente.")]
    [SerializeField] private float separacionProtecciones = 100f;
    [Tooltip("Altura del centro de las protecciones.")]
    [SerializeField] private float alturaProtecciones = -70f;

    [Header("Balas")]
    [SerializeField] private float velocidadBalaJugador = 260f;
    [SerializeField] private float velocidadBalaEnemiga = 110f;
    [SerializeField] private float velocidadPelota = 120f;
    [Tooltip("Segundos entre disparo y disparo de la formación (mínimo y máximo).")]
    [SerializeField] private Vector2 esperaDisparo = new Vector2(0.5f, 1.2f);
    [Tooltip("Con el fallo disparan en diagonal hacia ti, como mucho con este ángulo.")]
    [SerializeField] private float anguloDiagonal = 40f;

    [Header("Monedas")]
    [Tooltip("Cada cuántos segundos aparece una moneda en tu línea (lo menos y lo más).")]
    [SerializeField] private Vector2 esperaMoneda = new Vector2(6f, 11f);
    [Tooltip("Segundos que se queda la moneda antes de irse.")]
    [SerializeField] private float vidaMoneda = 5f;

    [Header("Textos")]
    [TextArea] [SerializeField] private string fraseOleada2 =
        "> No está mal.\n> Vamos a ver si te gustan mis cambios.";
    [TextArea] [SerializeField] private string fraseJefe =
        "> Basta de bichitos.\n> Te presento a mi favorito.";
    [TextArea] [SerializeField] private string fraseFinal =
        "¿Pero qué es esto? ¿Qué hago aquí? ¿Cuándo va a acabar esto?";
    [Tooltip("Segundos que tarda la nave en subir al centro al acabar.")]
    [SerializeField] private float subidaFinal = 1.2f;

    // Los colores de las filas, en el mismo orden que los dibujos.
    private static readonly Color[] ColoresFila =
    {
        new Color32(196, 90, 74, 255),   // Rojo
        new Color32(201, 138, 63, 255),  // Ocre
        new Color32(111, 154, 90, 255),  // Verde
        new Color32(90, 134, 160, 255),  // Azul
    };
    private static readonly Color Crema = new Color32(240, 228, 200, 255);
    private static readonly Color Verde = new Color32(72, 181, 111, 255);
    private static readonly Vector2 TamBala = new Vector2(2f, 6f);
    private static readonly Vector2 TamBalaEnemiga = new Vector2(2f, 5f);
    private static readonly Vector2 TamPelota = new Vector2(4f, 4f);

    private readonly List<Enemigo> enemigos = new List<Enemigo>();
    private readonly List<Bala> balas = new List<Bala>();
    private readonly List<Proteccion> escudos = new List<Proteccion>();

    // El centro de la formación y hacia dónde va (1 = derecha, -1 = izquierda).
    private float formacionX;
    private float formacionY;
    private float direccion = 1f;

    // Los demás scripts pueden leer la lista de enemigos, pero no cambiarla.
    public IReadOnlyList<Enemigo> Enemigos => enemigos;
    public NaveJugador Nave => nave;

    // Si Start es una corrutina, Unity la arranca sola al empezar la escena.
    private IEnumerator Start()
    {
        yield return Entrada();

        // En el reto del jefe final: una sola oleada, con el fallo del virus
        // y con bichos que se parten en dos. Sin araña: al acabar, a la pelea.
        if (Reto.En(3))
        {
            yield return Oleada(moscas, true);
            nave.Disparando = false;
            Reto.Ganar();
            yield break;
        }

        // En el modo minijuegos: las dos oleadas y otra ronda (sin araña ni final).
        if (Minijuegos.Activo)
        {
            yield return Oleada(moscas, false);
            yield return Oleada(polillas, false);
            Minijuegos.Siguiente();
            yield break;
        }

        yield return Oleada(moscas, false);
        yield return Pausa(fraseOleada2);

        yield return Oleada(polillas, true);
        yield return Pausa(fraseJefe);

        yield return arana.Pelear(this);

        yield return Final();

        // --- 6. Al Laberinto: las protecciones se rompen, la nave de verdad
        // se esconde y el paso dibuja la caída con su propia nave.
        QuitarProtecciones();
        foreach (Bala b in balas)
        {
            Destroy(b.gameObject);
        }
        balas.Clear();
        Vector2 desde = nave.Posicion;
        nave.gameObject.SetActive(false);
        yield return paso.Hacer(desde);
    }

    // Cada protección estalla en trocitos de su color y desaparece.
    private void QuitarProtecciones()
    {
        Color beis = new Color32(203, 189, 156, 255);
        foreach (Proteccion p in escudos)
        {
            Vector2 centro = p.transform.position;
            for (int k = 0; k < 4; k++)
            {
                Explotar(centro + new Vector2(Random.Range(-10f, 10f), Random.Range(-6f, 6f)), beis, 4);
            }
            Destroy(p.gameObject);
        }
        escudos.Clear();
    }

    // --- 5. FINAL -----------------------------------------------------------

    // La nave deja de disparar, sube sola al centro de la pantalla (así el
    // cuadro de diálogo de abajo no la tapa) y el protagonista habla.
    private IEnumerator Final()
    {
        nave.Disparando = false;
        nave.Controlable = false;
        yield return new WaitForSeconds(1f);

        Vector2 desde = nave.Posicion;
        Vector2 hasta = new Vector2(desde.x, 0f);
        for (float t = 0f; t < subidaFinal; t += Time.deltaTime)
        {
            nave.Colocar(Vector2.Lerp(desde, hasta, Piezas.Suave(t / subidaFinal)));
            yield return null;
        }
        nave.Colocar(hasta);
        yield return new WaitForSeconds(0.4f);

        if (dialogo != null)
        {
            yield return dialogo.Protagonista(fraseFinal);
        }
    }

    // --- 1. ENTRADA ---------------------------------------------------------

    private IEnumerator Entrada()
    {
        nave.Controlable = false;
        nave.Disparando = false;

        // La nave empieza donde acabó el Muro: en el centro, a la misma x.
        nave.Colocar(new Vector2(Viaje.NaveX, 0f));
        yield return new WaitForSeconds(0.4f);

        estrellas.Aparecer(bajadaNave + 0.6f);

        float t = 0f;
        while (t < bajadaNave)
        {
            t += Time.deltaTime;
            float y = Mathf.Lerp(0f, alturaNave, Piezas.Suave(t / bajadaNave));
            nave.Colocar(new Vector2(Viaje.NaveX, y));
            yield return null;
        }

        // Aparecen las protecciones, una detrás de otra.
        for (int k = 0; k < protecciones; k++)
        {
            float x = (k - (protecciones - 1) / 2f) * separacionProtecciones;
            Proteccion p = new GameObject("Proteccion").AddComponent<Proteccion>();
            p.transform.SetParent(transform, false);
            p.Crear(new Vector2(Mathf.Round(x), alturaProtecciones), 1);
            escudos.Add(p);
            yield return new WaitForSeconds(0.12f);
        }
    }

    // --- 2 y 3. OLEADAS -----------------------------------------------------

    private IEnumerator Oleada(Sprite[] dibujos, bool conFallo)
    {
        formacionX = 0f;
        formacionY = arribaFormacion;
        direccion = 1f;

        // Creamos los bichos fila a fila. Cada uno sabe su hueco (Sitio)
        // respecto al centro de la formación.
        for (int f = 0; f < filas; f++)
        {
            for (int c = 0; c < columnas; c++)
            {
                // A veces sale un escarabajo: aguanta dos disparos.
                bool escarabajo = Random.value < probabilidadEscarabajo;
                Sprite[] tipo = escarabajo ? escarabajos : dibujos;
                Sprite alaArriba = tipo[f * 2];
                Sprite alaAbajo = tipo[f * 2 + 1];
                Color color = ColoresFila[f % ColoresFila.Length];
                int golpes = escarabajo ? 2 : 1;

                // En el modo minijuegos, algunos salen de color (cada ronda más):
                // aguantan un golpe más por cada color y dan más puntos.
                int nivel = MonstruosColor.Elegir(Minijuegos.Ronda);
                if (nivel > 0)
                {
                    string bicho = escarabajo ? "Escarabajo" : (dibujos == moscas ? "Mosca" : "Polilla");
                    alaArriba = MonstruosColor.DibujoOvni(bicho, nivel, true);
                    alaAbajo = MonstruosColor.DibujoOvni(bicho, nivel, false);
                    color = MonstruosColor.ColorDe(nivel);
                    golpes += nivel;
                }

                SpriteRenderer r = Piezas.Crear(alaArriba, Color.white, 2, transform, escarabajo ? "Escarabajo" : "Bicho");
                Enemigo e = r.gameObject.AddComponent<Enemigo>();
                Vector2 sitio = new Vector2((c - (columnas - 1) / 2f) * separacion.x, -f * separacion.y);
                e.Preparar(alaArriba, alaAbajo, color, golpes, f, c, sitio);
                e.Nivel = nivel;

                // Las filas pares entran por la izquierda y las impares por la
                // derecha, uno detrás de otro, como una fila de hormigas.
                float lado = f % 2 == 0 ? -1f : 1f;
                e.Origen = new Vector2(lado * 260f, 120f);
                e.Retraso = f * 0.5f + c * 0.09f;
                e.Colocar(e.Origen);
                enemigos.Add(e);
            }
        }
        int total = enemigos.Count;

        if (conFallo)
        {
            fallo.Encender();
        }

        // --- Llegan volando a su hueco. Siguen una curva (Bézier): salen de
        // su origen, pasan cerca de un punto de control abajo en el centro
        // y acaban en su hueco.
        float t = 0f;
        bool todos = false;
        while (!todos)
        {
            t += Time.deltaTime;
            todos = true;
            foreach (Enemigo e in enemigos)
            {
                float k = (t - e.Retraso) / vuelo;
                if (k < 1f)
                {
                    todos = false;
                }
                Vector2 control = new Vector2(-e.Origen.x * 0.3f, -20f);
                e.Colocar(Curva(e.Origen, control, Hueco(e), Piezas.Suave(k)));
                e.EnSitio = k >= 1f;
            }
            yield return null;
        }

        // Ya están todos: puedes moverte y disparar.
        nave.Controlable = true;
        nave.Disparando = true;

        // --- La formación va de lado a lado hasta que no quede ningún bicho.
        float espera = Random.Range(esperaDisparo.x, esperaDisparo.y);
        while (enemigos.Count > 0)
        {
            float dt = Time.deltaTime;

            // Cuantos menos quedan, más rápido van.
            float quedan = (float)enemigos.Count / total;
            float velocidad = Mathf.Lerp(velocidadFormacion.y, velocidadFormacion.x, quedan);
            formacionX += direccion * velocidad * dt;

            // ¿Ha llegado algún bicho al borde? Entonces se dan la vuelta y bajan.
            float minimo = float.MaxValue;
            float maximo = float.MinValue;
            foreach (Enemigo e in enemigos)
            {
                float x = formacionX + e.Sitio.x;
                minimo = Mathf.Min(minimo, x);
                maximo = Mathf.Max(maximo, x);
            }
            float borde = 222f - (conFallo ? 10f : 0f);   // Con el fallo se mecen: más margen.
            if ((direccion > 0f && maximo > borde) || (direccion < 0f && minimo < -borde))
            {
                direccion = -direccion;
                formacionY = Mathf.Max(formacionY - bajada, arribaFormacion - bajadaMaxima);
            }

            foreach (Enemigo e in enemigos)
            {
                e.Colocar(Hueco(e));
            }

            // Disparan cada poco; con el fallo, un poco más a menudo.
            espera -= dt;
            if (espera <= 0f)
            {
                // Siempre recto: en diagonal era demasiado difícil.
                DispararFormacion(false);
                espera = Random.Range(esperaDisparo.x, esperaDisparo.y) * (conFallo ? 0.75f : 1f);
            }

            yield return null;
        }

        if (conFallo)
        {
            fallo.Apagar();
        }
    }

    // El sitio de un bicho en la pantalla ahora mismo.
    private Vector2 Hueco(Enemigo e)
    {
        return new Vector2(formacionX + e.Sitio.x + fallo.Ola(e.Fila), formacionY + e.Sitio.y);
    }

    // Curva de Bézier de tres puntos: con k = 0 está en "a", con k = 1 en "c",
    // y por el camino se acerca a "b" sin llegar a tocarlo.
    private static Vector2 Curva(Vector2 a, Vector2 b, Vector2 c, float k)
    {
        Vector2 ab = Vector2.Lerp(a, b, k);
        Vector2 bc = Vector2.Lerp(b, c, k);
        return Vector2.Lerp(ab, bc, k);
    }

    // Dispara el bicho de más abajo de una columna al azar: el que está
    // delante, para que no se disparen entre ellos. Normalmente la bala baja
    // recta; con el fallo, sale en diagonal apuntando hacia ti.
    private void DispararFormacion(bool diagonal)
    {
        Enemigo elegido = enemigos[Random.Range(0, enemigos.Count)];

        // Los verdes y los azules disparan más a menudo: la mitad de las
        // veces dispara la columna de uno de ellos, si queda alguno.
        if (Random.value < 0.5f)
        {
            List<Enemigo> tiradores = enemigos.FindAll(x => x.Nivel == 2 || x.Nivel == 3);
            if (tiradores.Count > 0)
            {
                elegido = tiradores[Random.Range(0, tiradores.Count)];
            }
        }
        foreach (Enemigo e in enemigos)
        {
            if (e.Columna == elegido.Columna && e.Sitio.y < elegido.Sitio.y)
            {
                elegido = e;
            }
        }
        if (!elegido.EnSitio)
        {
            return;
        }
        Vector2 boca = elegido.Posicion - new Vector2(0f, elegido.Tam.y / 2f);
        Vector2 direccion = Vector2.down;
        if (diagonal)
        {
            // El ángulo entre "hacia abajo" y "hacia la nave", recortado para
            // que no salgan balas casi horizontales. Quaternion.Euler gira la
            // dirección ese número de grados.
            Vector2 haciaNave = nave.Posicion - boca;
            float angulo = Vector2.SignedAngle(Vector2.down, haciaNave);
            angulo = Mathf.Clamp(angulo, -anguloDiagonal, anguloDiagonal);
            direccion = Quaternion.Euler(0f, 0f, angulo) * Vector2.down;
        }
        DispararEnemigo(boca, direccion * velocidadBalaEnemiga);
    }

    // Entre oleadas: la nave deja de disparar mientras habla el virus.
    private IEnumerator Pausa(string frase)
    {
        yield return new WaitForSeconds(0.8f);
        nave.Disparando = false;
        if (dialogo != null)
        {
            yield return dialogo.Virus(frase);
        }
        nave.Disparando = true;
    }

    // --- BALAS --------------------------------------------------------------

    public void DispararJugador(Vector2 desde)
    {
        Sonido.Efecto("Disparo");
        Sonido.Avanzar();   // La música nace de tus disparos.
        CrearBala(desde, new Vector2(0f, velocidadBalaJugador), TamBala, Crema, true, false);
    }

    public void DispararEnemigo(Vector2 desde, Vector2 velocidad)
    {
        CrearBala(desde, velocidad, TamBalaEnemiga, Verde, false, false);
    }

    // Una pelota de Rebote: sale en diagonal hacia abajo y rebota en los lados.
    public void LanzarPelota(Vector2 desde)
    {
        float lado = Random.value < 0.5f ? -1f : 1f;
        float angulo = (-90f + lado * Random.Range(25f, 50f)) * Mathf.Deg2Rad;
        Vector2 velocidad = new Vector2(Mathf.Cos(angulo), Mathf.Sin(angulo)) * velocidadPelota;
        CrearBala(desde, velocidad, TamPelota, Crema, false, true);
    }

    // La bola de energía del jefe: grande, late y arranca mucho de las protecciones.
    // Tus balas no la paran: hay que esquivarla.
    public void LanzarEnergia(Vector2 desde, Vector2 velocidad, Sprite[] dibujos)
    {
        SpriteRenderer r = Piezas.Crear(dibujos[0], Color.white, 3, transform, "Energia");
        Bala b = r.gameObject.AddComponent<Bala>();
        // El dibujo mide 15 x 15, pero la caja con la que da es un poco menor.
        b.Preparar(desde, velocidad, new Vector2(11f, 11f), false, false);
        b.Animar(dibujos, 7f);
        balas.Add(b);
    }

    private void CrearBala(Vector2 desde, Vector2 velocidad, Vector2 tam, Color color, bool delJugador, bool rebota)
    {
        SpriteRenderer r = Piezas.Crear(cuadrado, color, 3, transform, "Bala");
        r.transform.localScale = new Vector3(tam.x / 4f, tam.y / 4f, 1f);
        Bala b = r.gameObject.AddComponent<Bala>();
        b.Preparar(desde, velocidad, tam, delJugador, rebota);
        balas.Add(b);
    }

    // El rayo del jefe borra todo lo que hay debajo en las protecciones.
    public void BorrarProtecciones(Vector2 centro, Vector2 tam)
    {
        foreach (Proteccion p in escudos)
        {
            p.Borrar(centro, tam);
        }
    }

    // ¿Choca esta bala con alguna protección? Si choca, le arranca un mordisco.
    private bool DarAProteccion(Bala b)
    {
        bool baja = b.Velocidad.y < 0f;
        foreach (Proteccion p in escudos)
        {
            if (p.Golpear(b.CentroRecorrido, b.TamRecorrido, baja, b.Mordisco))
            {
                return true;
            }
        }
        return false;
    }

    // LateUpdate va después de todos los Update: las balas ya se han movido.
    private void LateUpdate()
    {
        Monedas();

        // Recorremos la lista al revés porque vamos quitando cosas: así quitar
        // una no cambia el número de las que nos quedan por mirar.
        for (int i = balas.Count - 1; i >= 0; i--)
        {
            Bala b = balas[i];
            bool quitar = b.Fuera;

            // Las protecciones están entre la nave y los bichos: se miran primero.
            if (!quitar)
            {
                quitar = DarAProteccion(b);
            }

            if (!quitar && b.DelJugador)
            {
                quitar = DarAEnemigo(b);
            }
            else if (!quitar && nave.Choca(b.CentroRecorrido, b.TamRecorrido))
            {
                // Si eres inmune, la bala te atraviesa y sigue su camino.
                quitar = nave.Golpe();
            }

            if (quitar)
            {
                Destroy(b.gameObject);
                balas.RemoveAt(i);
            }
        }
    }

    // ------------------------------------------------------------------
    // Monedas
    // ------------------------------------------------------------------

    private MonedaEnjambre monedaActual;   // Solo hay una a la vez.
    private const int monedasPorCoger = 5;  // Lo que vale cada moneda (en medio).
    private float relojMoneda = 8f;        // Segundos hasta la siguiente.
    private int valorMonedaActual = monedasPorCoger;   // La del bicho dorado vale más.

    // Un bicho dorado suelta la moneda grande en tu línea, justo debajo de
    // donde ha caído. Vale 5 + la mitad de la ronda. Si había otra, la cambia.
    private void SoltarMonedaDorada(float x)
    {
        if (monedaActual != null)
        {
            Destroy(monedaActual.gameObject);
        }
        monedaActual = new GameObject("Moneda").AddComponent<MonedaEnjambre>();
        monedaActual.transform.SetParent(transform, false);
        monedaActual.Preparar(MonedaEnjambre.Grande(), new Vector2(Mathf.Clamp(x, -200f, 200f), nave.Posicion.y), vidaMoneda + 2f, 1f);
        valorMonedaActual = 5 + Minijuegos.Ronda / 2;
    }

    // Mientras juegas, de vez en cuando sale una moneda en tu línea, a un
    // lado al azar. Pasa por encima con la nave para cogerla.
    private void Monedas()
    {
        if (monedaActual != null)
        {
            if (nave.Controlable && nave.Choca(monedaActual.Posicion, MonedaEnjambre.Tam))
            {
                Explotar(monedaActual.Posicion, new Color32(242, 193, 78, 255), 4);
                Progreso.Ganar(valorMonedaActual);   // 5 en medio; se guarda para siempre.
                valorMonedaActual = monedasPorCoger;
                Sonido.Efecto("Moneda");
                Destroy(monedaActual.gameObject);
                monedaActual = null;
            }
            else if (monedaActual.Caducada)
            {
                Destroy(monedaActual.gameObject);
                monedaActual = null;
                valorMonedaActual = monedasPorCoger;
            }
            return;
        }

        // Solo cuando puedes moverte, hay dibujos y no es un reto del jefe.
        if (!nave.Controlable || !nave.gameObject.activeSelf || moneda == null || moneda.Length == 0 || !Progreso.DaMonedas)
        {
            return;
        }
        relojMoneda -= Time.deltaTime;
        if (relojMoneda > 0f)
        {
            return;
        }
        relojMoneda = Random.Range(esperaMoneda.x, esperaMoneda.y);

        // Lejos de donde estás, para que tengas que ir a por ella.
        float x = Random.Range(-200f, 200f);
        if (Mathf.Abs(x - nave.Posicion.x) < 60f)
        {
            x = nave.Posicion.x > 0f ? x - 140f : x + 140f;
        }
        monedaActual = new GameObject("Moneda").AddComponent<MonedaEnjambre>();
        monedaActual.transform.SetParent(transform, false);
        // La moneda grande, dibujada a su tamaño (sin ampliar).
        monedaActual.Preparar(MonedaEnjambre.Grande(), new Vector2(Mathf.Clamp(x, -200f, 200f), nave.Posicion.y), vidaMoneda, 1f);
    }

    // ¿Ha dado tu bala a algo? Si mata a un bicho, explota.
    private bool DarAEnemigo(Bala b)
    {
        for (int j = enemigos.Count - 1; j >= 0; j--)
        {
            Enemigo e = enemigos[j];
            if (Piezas.Choca(b.CentroRecorrido, b.TamRecorrido, e.Posicion, e.Caja))
            {
                if (e.Tocado())
                {
                    Explotar(e.Posicion, e.Color, 8);
                    Sonido.Efecto("Explosion");
                    Destroy(e.gameObject);
                    enemigos.RemoveAt(j);
                    // En el modo minijuegos, cada bicho es un punto (x su color).
                    Minijuegos.Sumar(MonstruosColor.Puntos(1, e.Nivel));

                    // En el reto, un bicho entero se parte en dos mitades.
                    // En los minijuegos, también el lila.
                    if ((Reto.En(3) || e.Nivel == 4) && !e.Mitad)
                    {
                        Partir(e);
                    }
                    // El dorado suelta la moneda grande.
                    if (e.Nivel == MonstruosColor.Dorado)
                    {
                        SoltarMonedaDorada(e.Posicion.x);
                    }
                }
                return true;
            }
        }

        if (arana.Activo && arana.Choca(b.CentroRecorrido, b.TamRecorrido))
        {
            arana.Tocado();
            return true;
        }
        return false;
    }

    // Crea dos copias del bicho, una a cada lado de su hueco. Son "mitades":
    // caen de un disparo y ya no se vuelven a partir.
    private void Partir(Enemigo e)
    {
        for (int lado = -1; lado <= 1; lado += 2)
        {
            SpriteRenderer r = Piezas.Crear(e.AlaArriba, Color.white, 2, transform, "Mitad");
            Enemigo m = r.gameObject.AddComponent<Enemigo>();
            m.Preparar(e.AlaArriba, e.AlaAbajo, e.Color, 1, e.Fila, e.Columna, e.Sitio + new Vector2(lado * 8f, 0f));
            m.Mitad = true;
            m.EnSitio = true;
            m.Colocar(Hueco(m));
            enemigos.Add(m);
        }
    }

    // Chispas que salen en todas direcciones: de "color" y alguna crema.
    public void Explotar(Vector2 centro, Color color, int cuantas)
    {
        for (int k = 0; k < cuantas; k++)
        {
            SpriteRenderer r = Piezas.Crear(cuadrado, k % 3 == 0 ? Crema : color, 5, transform, "Chispa");
            r.transform.localScale = new Vector3(0.5f, 0.5f, 1f);

            float angulo = Random.value * 2f * Mathf.PI;
            Vector2 velocidad = new Vector2(Mathf.Cos(angulo), Mathf.Sin(angulo)) * Random.Range(40f, 100f);
            r.gameObject.AddComponent<Trozo>().Lanzar(centro, velocidad, new Vector2(2f, 2f), Random.Range(0.25f, 0.5f), 0f);
        }
    }
}
