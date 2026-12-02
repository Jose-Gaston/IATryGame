using System.Collections;  // IEnumerator, para las corrutinas
using UnityEngine;         // Lo básico de Unity

// El miniboss de Enjambre: una araña gigante con una costura en el medio.
// Mira hacia abajo, hacia ti, y mueve las patas al andar.
// Se pasea al azar y, cuando va a atacar, se pone justo encima de ti para
// apuntar. Tiene tres ataques y sus ojos cambian de color según el que va
// a usar, para que te dé tiempo a esquivarlo:
//   - Abanico (ojos crema): 5 balas abiertas.
//   - Bola de energía (ojos verdes): la carga en la boca y la lanza hacia ti.
//     Tus balas no la paran: hay que esquivarla.
//   - Rayo (ojos azules): una línea azul marca dónde va a caer y después
//     dispara un rayo de arriba abajo.
// Con menos de la mitad de vida pasea menos y dispara dos abanicos seguidos.
// Al morir tiembla, echa chispas y se parte en dos por la costura.

public class Arana : MonoBehaviour
{
    [Header("Dibujos")]
    [Tooltip("Las patas andando: 4 dibujos con la costura oscura.")]
    [SerializeField] private Sprite[] patas = new Sprite[4];
    [Tooltip("Los mismos 4 dibujos con la costura en verde (cuando falla).")]
    [SerializeField] private Sprite[] patasVerde = new Sprite[4];
    [Tooltip("Solo los ojos, en blanco: se tiñen del color del ataque.")]
    [SerializeField] private Sprite ojos;
    [SerializeField] private Sprite mitadIzquierda;
    [SerializeField] private Sprite mitadDerecha;
    [SerializeField] private Sprite cuadrado;
    [Tooltip("La bola de energía creciendo, de la más pequeña a la más grande.")]
    [SerializeField] private Sprite[] cargaEnergia = new Sprite[7];
    [Tooltip("La bola de energía ya lanzada: dos dibujos que laten.")]
    [SerializeField] private Sprite[] bolaEnergia = new Sprite[2];

    [Header("Vida")]
    [SerializeField] private int vidaMaxima = 72;

    [Header("Movimiento")]
    [Tooltip("Altura a la que se queda (su centro) cuando ataca.")]
    [SerializeField] private float altura = 50f;
    [Tooltip("Zona por la que se pasea: x de -limite a limite, y entre estos dos valores.")]
    [SerializeField] private float limite = 150f;
    [SerializeField] private Vector2 alturasPaseo = new Vector2(40f, 62f);
    [SerializeField] private float velocidadPaseo = 50f;
    [Tooltip("Píxeles por segundo cuando se coloca encima de ti para atacar.")]
    [SerializeField] private float velocidadApuntar = 150f;
    [Tooltip("Segundos que pasea entre ataque y ataque (mínimo y máximo).")]
    [SerializeField] private Vector2 paseo = new Vector2(1.4f, 2.4f);
    [Tooltip("Lo mismo, pero con menos de la mitad de vida.")]
    [SerializeField] private Vector2 paseoRabia = new Vector2(0.7f, 1.3f);
    [Tooltip("Segundos que tarda en bajar al empezar.")]
    [SerializeField] private float entrada = 2f;

    [Header("Abanico")]
    [SerializeField] private float avisoAbanico = 0.6f;
    [SerializeField] private int balasAbanico = 5;
    [Tooltip("Grados entre una bala del abanico y la siguiente.")]
    [SerializeField] private float apertura = 14f;
    [SerializeField] private float velocidadBala = 95f;

    [Header("Bola de energía")]
    [Tooltip("Segundos que tarda en cargarla.")]
    [SerializeField] private float cargaBola = 1.2f;
    [SerializeField] private float velocidadBola = 75f;

    [Header("Rayo")]
    [Tooltip("Segundos que avisa la línea roja antes del rayo.")]
    [SerializeField] private float avisoRayo = 1f;
    [SerializeField] private float duracionRayo = 0.9f;
    [SerializeField] private float anchoRayo = 10f;

    public bool Activo { get; private set; }

    private static readonly Vector2 Tam = new Vector2(84f, 72f);
    // Donde le puedes dar: el cuerpo (abdomen y cabeza), sin las patas.
    private static readonly Vector2 Caja = new Vector2(30f, 54f);
    private static readonly Vector2 CentroCaja = new Vector2(0f, 4f);
    // La boca, de donde salen los ataques.
    private static readonly Vector2 Cuerno = new Vector2(0f, -30f);
    private static readonly Vector2 TamBarra = new Vector2(120f, 4f);
    private const float AlturaBarra = 124f;
    private const float Suelo = -135f;   // El borde de abajo de la pantalla.

    private static readonly Color Crema = new Color32(240, 228, 200, 255);
    private static readonly Color Fondo = new Color32(27, 26, 32, 255);
    private static readonly Color Morado = new Color32(138, 69, 135, 255);
    private static readonly Color Verde = new Color32(72, 181, 111, 255);
    private static readonly Color VerdeClaro = new Color32(159, 232, 184, 255);
    private static readonly Color Azul = new Color32(127, 214, 230, 255);

    private SpriteRenderer dibujo;
    private SpriteRenderer dibujoOjos;     // Tapa los ojos rojos cuando avisa.
    private SpriteRenderer marcoBarra;
    private SpriteRenderer fondoBarra;
    private SpriteRenderer barra;
    private Enjambre enjambre;
    private Vector2 posicion;
    private int vida;
    private float parpadeo;   // Segundos parpadeando tras un golpe.
    private float error;      // Segundos que le quedan al fallo de la costura.
    private float desvio;     // Píxeles de lado que salta durante el fallo.
    private float andado;     // Píxeles que ha andado: mueven las patas.
    private Vector2 anterior; // Dónde estaba el fotograma anterior.
    private Color? colorOjos; // null = ojos normales.

    private bool Rabia => vida < vidaMaxima / 2;
    private Vector2 Boca => posicion + Cuerno;

    private void Awake()
    {
        dibujo = GetComponent<SpriteRenderer>();
        dibujo.enabled = false;

        // Los ojos: un dibujo del mismo tamaño que la araña con solo los ojos
        // en blanco. Un dibujo blanco se puede teñir de cualquier color con
        // "color", así que sirve para todos los avisos.
        dibujoOjos = Piezas.Crear(ojos, Crema, 3, transform, "Ojos");
        dibujoOjos.enabled = false;

        // La barra de vida, arriba del todo: un marco crema, el fondo oscuro
        // y la vida en morado. Va fuera de la araña (en su padre) para que no
        // se mueva con él.
        marcoBarra = Piezas.Crear(cuadrado, Crema, 6, transform.parent, "BarraMarco");
        fondoBarra = Piezas.Crear(cuadrado, Fondo, 7, transform.parent, "BarraFondo");
        barra = Piezas.Crear(cuadrado, Morado, 8, transform.parent, "BarraVida");
        Piezas.Rectangulo(marcoBarra, new Vector2(0f, AlturaBarra), TamBarra + new Vector2(2f, 2f));
        Piezas.Rectangulo(fondoBarra, new Vector2(0f, AlturaBarra), TamBarra);
        MostrarBarra(false);
    }

    // ¿Le da algo de este tamaño, en esta posición?
    public bool Choca(Vector2 centro, Vector2 tam)
    {
        return Piezas.Choca(posicion + CentroCaja, Caja, centro, tam);
    }

    public void Tocado()
    {
        vida = Mathf.Max(0, vida - 1);
        parpadeo = 0.1f;
        Llenar((float)vida / vidaMaxima);
    }

    // La pelea entera. Enjambre la espera con "yield return arana.Pelear(this)".
    public IEnumerator Pelear(Enjambre quien)
    {
        enjambre = quien;
        vida = vidaMaxima;
        dibujo.enabled = true;
        MostrarBarra(true);

        // --- Baja desde fuera de la pantalla mientras la barra se llena.
        float t = 0f;
        while (t < entrada)
        {
            t += Time.deltaTime;
            float k = Piezas.Suave(t / entrada);
            posicion = new Vector2(0f, Mathf.Lerp(190f, altura, k));
            Llenar(k);
            Dibujar();
            yield return null;
        }

        // --- A pelear: pasea, se pone encima de ti y ataca. Así hasta morir.
        Activo = true;
        int ultimo = -1;
        while (vida > 0)
        {
            Vector2 espera = Rabia ? paseoRabia : paseo;
            yield return Pasear(Random.Range(espera.x, espera.y));
            if (vida <= 0)
            {
                break;
            }

            // Elige un ataque al azar, pero nunca el mismo dos veces seguidas.
            int ataque;
            do
            {
                ataque = Random.Range(0, 3);
            } while (ataque == ultimo);
            ultimo = ataque;

            yield return Apuntar();
            if (vida <= 0)
            {
                break;
            }

            if (ataque == 0)
            {
                yield return AtaqueAbanico();
            }
            else if (ataque == 1)
            {
                yield return AtaqueBola();
            }
            else
            {
                yield return AtaqueRayo();
            }
        }

        Activo = false;
        colorOjos = null;
        yield return Morir();
    }

    // --- MOVIMIENTO ---------------------------------------------------------

    // Se mueve hacia puntos al azar durante "segundos". De vez en cuando la
    // costura falla y salta de lado un momento.
    private IEnumerator Pasear(float segundos)
    {
        Vector2 destino = PuntoAlAzar();
        float proximoError = Random.Range(0.6f, 1.6f);
        float t = 0f;
        while (t < segundos && vida > 0)
        {
            float dt = Time.deltaTime;
            t += dt;

            // Si ya ha llegado, elige otro punto.
            if (Vector2.Distance(posicion, destino) < 1f)
            {
                destino = PuntoAlAzar();
            }
            posicion = Vector2.MoveTowards(posicion, destino, velocidadPaseo * dt);

            proximoError -= dt;
            if (proximoError <= 0f)
            {
                proximoError = Random.Range(1.2f, 2.5f);
                error = 0.2f;
                desvio = (Random.value < 0.5f ? -1f : 1f) * Random.Range(3f, 6f);
            }

            Dibujar();
            yield return null;
        }
    }

    private Vector2 PuntoAlAzar()
    {
        return new Vector2(Random.Range(-limite, limite), Random.Range(alturasPaseo.x, alturasPaseo.y));
    }

    // Se coloca justo encima de tu nave, a su altura de ataque. Te sigue
    // mientras te mueves, hasta que te tiene delante (o pasa 1,5 segundos).
    private IEnumerator Apuntar()
    {
        error = 0f;
        float t = 0f;
        while (t < 1.5f && vida > 0)
        {
            t += Time.deltaTime;
            Vector2 destino = new Vector2(Mathf.Clamp(enjambre.Nave.Posicion.x, -limite, limite), altura);
            posicion = Vector2.MoveTowards(posicion, destino, velocidadApuntar * Time.deltaTime);
            Dibujar();
            if (Vector2.Distance(posicion, destino) < 1f)
            {
                break;
            }
            yield return null;
        }
    }

    // --- ATAQUES ------------------------------------------------------------

    // Espera "segundos" quieto, con los ojos parpadeando en "color".
    private IEnumerator Avisar(float segundos, Color color)
    {
        float t = 0f;
        while (t < segundos && vida > 0)
        {
            t += Time.deltaTime;
            colorOjos = (int)(t * 10f) % 2 == 0 ? color : (Color?)null;
            Dibujar();
            yield return null;
        }
        colorOjos = null;
    }

    private IEnumerator AtaqueAbanico()
    {
        yield return Avisar(avisoAbanico, Crema);
        if (vida <= 0)
        {
            yield break;   // "yield break" termina la corrutina aquí.
        }
        Abanico(0f);

        // Con rabia, un segundo abanico movido media apertura: las balas
        // caen justo entre las del primero.
        if (Rabia)
        {
            yield return Quieto(0.35f);
            Abanico(apertura / 2f);
        }
        yield return Quieto(0.3f);
    }

    // Dispara "balasAbanico" balas hacia abajo, abiertas en abanico.
    private void Abanico(float giro)
    {
        float mitad = (balasAbanico - 1) / 2f;
        for (int i = 0; i < balasAbanico; i++)
        {
            // -90 grados es hacia abajo. Mathf.Deg2Rad pasa de grados a radianes,
            // que es lo que usan Cos y Sin.
            float angulo = (-90f + (i - mitad) * apertura + giro) * Mathf.Deg2Rad;
            Vector2 direccion = new Vector2(Mathf.Cos(angulo), Mathf.Sin(angulo));
            enjambre.DispararEnemigo(Boca, direccion * velocidadBala);
        }
    }

    private IEnumerator AtaqueBola()
    {
        // --- Carga: la bola crece en la boca y le llegan chispas.
        Vector2 centro = Boca - new Vector2(0f, 8f);
        SpriteRenderer bola = Piezas.Crear(cargaEnergia[0], Color.white, 3, transform.parent, "Carga");
        SpriteRenderer[] chispas = new SpriteRenderer[6];
        for (int k = 0; k < chispas.Length; k++)
        {
            chispas[k] = Piezas.Crear(cuadrado, VerdeClaro, 3, transform.parent, "ChispaCarga");
        }

        float t = 0f;
        while (t < cargaBola && vida > 0)
        {
            t += Time.deltaTime;
            float parte = t / cargaBola;
            colorOjos = (int)(t * 10f) % 2 == 0 ? Verde : (Color?)null;

            // El dibujo de la bola según lo cargada que esté (0 = el más pequeño).
            int n = Mathf.Min(cargaEnergia.Length - 1, (int)(parte * cargaEnergia.Length));
            bola.sprite = cargaEnergia[n];
            float lado = n * 2 + 3;   // Mide 3, 5, 7... píxeles.
            bola.transform.position = Piezas.Ajustar(centro, new Vector2(lado, lado));

            // Las chispas giran alrededor y se acercan; al llegar, vuelven a salir.
            float distancia = 20f * (1f - (parte * 3f) % 1f);
            for (int k = 0; k < chispas.Length; k++)
            {
                float angulo = k / (float)chispas.Length * 2f * Mathf.PI + t * 3f;
                Vector2 p = centro + new Vector2(Mathf.Cos(angulo), Mathf.Sin(angulo)) * distancia;
                Piezas.Rectangulo(chispas[k], p, new Vector2(2f, 2f));
            }

            Dibujar();
            yield return null;
        }

        colorOjos = null;
        Destroy(bola.gameObject);
        foreach (SpriteRenderer c in chispas)
        {
            Destroy(c.gameObject);
        }
        if (vida <= 0)
        {
            yield break;
        }

        // --- La lanza hacia donde estás ahora (normalized = la dirección, de largo 1).
        Vector2 haciaTi = (enjambre.Nave.Posicion - centro).normalized;
        enjambre.LanzarEnergia(centro, haciaTi * velocidadBola, bolaEnergia);
        yield return Quieto(0.4f);
    }

    private IEnumerator AtaqueRayo()
    {
        // El rayo va de la boca al suelo, en la x donde está ahora.
        float arriba = Boca.y;
        float largo = arriba - Suelo;
        Vector2 centro = new Vector2(posicion.x, arriba - largo / 2f);

        // --- Aviso: una línea azul de 1 píxel que parpadea, y los ojos en azul.
        SpriteRenderer linea = Piezas.Crear(cuadrado, Azul, 3, transform.parent, "AvisoRayo");
        Piezas.Rectangulo(linea, centro, new Vector2(1f, largo));
        float t = 0f;
        while (t < avisoRayo && vida > 0)
        {
            t += Time.deltaTime;
            linea.enabled = (int)(t * 10f) % 2 == 0;
            colorOjos = Azul;
            Dibujar();
            yield return null;
        }
        Destroy(linea.gameObject);

        // --- El rayo: azul por fuera, crema por dentro, y tiembla de ancho.
        SpriteRenderer fuera = Piezas.Crear(cuadrado, Azul, 3, transform.parent, "Rayo");
        SpriteRenderer dentro = Piezas.Crear(cuadrado, Crema, 4, transform.parent, "Rayo");
        Piezas.Rectangulo(dentro, centro, new Vector2(4f, largo));
        t = 0f;
        while (t < duracionRayo && vida > 0)
        {
            t += Time.deltaTime;
            colorOjos = Azul;
            float ancho = (int)(t * 20f) % 2 == 0 ? anchoRayo : anchoRayo - 2f;
            Piezas.Rectangulo(fuera, centro, new Vector2(ancho, largo));

            // Te da si la nave toca el rayo. Golpe() ya no cuenta si eres inmune.
            Vector2 tamRayo = new Vector2(anchoRayo, largo);
            if (enjambre.Nave.Choca(centro, tamRayo))
            {
                enjambre.Nave.Golpe();
            }
            enjambre.BorrarProtecciones(centro, tamRayo);

            Dibujar();
            yield return null;
        }
        colorOjos = null;
        Destroy(fuera.gameObject);
        Destroy(dentro.gameObject);
        yield return Quieto(0.3f);
    }

    // Se queda quieto "segundos" (sin dejar de dibujarse).
    private IEnumerator Quieto(float segundos)
    {
        float t = 0f;
        while (t < segundos && vida > 0)
        {
            t += Time.deltaTime;
            Dibujar();
            yield return null;
        }
    }

    // --- DIBUJO -------------------------------------------------------------

    // Coloca el dibujo, elige el fotograma y pinta los ojos de aviso.
    private void Dibujar()
    {
        // Las patas se mueven según lo que anda: un dibujo nuevo cada 4 píxeles.
        // Si está quieto, las patas también.
        andado += Vector2.Distance(posicion, anterior);
        anterior = posicion;
        int paso = (int)(andado / 4f) % patas.Length;

        Vector2 donde = posicion;
        if (error > 0f)
        {
            error -= Time.deltaTime;
            donde.x += desvio;
            dibujo.sprite = patasVerde[paso];   // La costura en verde.
        }
        else
        {
            dibujo.sprite = patas[paso];
        }

        if (parpadeo > 0f)
        {
            parpadeo -= Time.deltaTime;
        }
        dibujo.enabled = parpadeo <= 0f || (int)(parpadeo * 40f) % 2 == 0;

        // Los ojos de aviso solo se ven si se ve la araña.
        dibujoOjos.enabled = dibujo.enabled && colorOjos.HasValue;
        if (colorOjos.HasValue)
        {
            dibujoOjos.color = colorOjos.Value;
        }

        transform.position = Piezas.Ajustar(donde, Tam);
    }

    private IEnumerator Morir()
    {
        dibujoOjos.enabled = false;

        // --- Tiembla y echa chispas moradas y verdes durante 1,4 segundos.
        float t = 0f;
        float chispa = 0f;
        while (t < 1.4f)
        {
            t += Time.deltaTime;
            float temblor = (int)(t * 20f) % 2 == 0 ? -2f : 2f;
            dibujo.enabled = true;
            dibujo.sprite = (int)(t * 10f) % 2 == 0 ? patasVerde[0] : patas[0];
            transform.position = Piezas.Ajustar(posicion + new Vector2(temblor, 0f), Tam);

            chispa -= Time.deltaTime;
            if (chispa <= 0f)
            {
                chispa = 0.1f;
                Vector2 sitio = posicion + new Vector2(Random.Range(-30f, 30f), Random.Range(-20f, 25f));
                enjambre.Explotar(sitio, Random.value < 0.5f ? Morado : Verde, 6);
            }
            yield return null;
        }

        // --- Se parte por la costura: cambiamos el dibujo entero por las dos
        // mitades. Cada mitad mide 42 píxeles y su centro está a 21 del centro.
        dibujo.enabled = false;
        MostrarBarra(false);

        SpriteRenderer izquierda = Piezas.Crear(mitadIzquierda, Color.white, 2, transform.parent, "MitadIzquierda");
        SpriteRenderer derecha = Piezas.Crear(mitadDerecha, Color.white, 2, transform.parent, "MitadDerecha");
        Vector2 tamMitad = new Vector2(42f, 72f);

        // Las mitades se separan, suben un poco y caen (gravedad -180).
        izquierda.gameObject.AddComponent<Trozo>().Lanzar(posicion + new Vector2(-21f, 0f), new Vector2(-35f, 50f), tamMitad, 0f, -180f);
        derecha.gameObject.AddComponent<Trozo>().Lanzar(posicion + new Vector2(21f, 0f), new Vector2(35f, 50f), tamMitad, 0f, -180f);

        // Chispas verdes a lo largo de la costura.
        for (float y = -30f; y <= 30f; y += 10f)
        {
            enjambre.Explotar(posicion + new Vector2(0f, y), Verde, 3);
        }

        // Esperamos a que las dos mitades caigan fuera de la pantalla.
        // Unity dice que un objeto borrado es "null", así que sirve para saberlo.
        while (izquierda != null || derecha != null)
        {
            yield return null;
        }
    }

    // La barra morada se llena de izquierda a derecha: "parte" va de 0 a 1.
    private void Llenar(float parte)
    {
        float ancho = Mathf.Round(TamBarra.x * parte);
        barra.gameObject.SetActive(ancho > 0f);
        if (ancho > 0f)
        {
            float izquierda = -TamBarra.x / 2f;
            Piezas.Rectangulo(barra, new Vector2(izquierda + ancho / 2f, AlturaBarra), new Vector2(ancho, TamBarra.y));
        }
    }

    private void MostrarBarra(bool visible)
    {
        marcoBarra.gameObject.SetActive(visible);
        fondoBarra.gameObject.SetActive(visible);
        barra.gameObject.SetActive(visible);
    }
}
