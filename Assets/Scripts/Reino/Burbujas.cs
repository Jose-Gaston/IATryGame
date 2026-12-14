using System.Collections;              // IEnumerator
using System.Collections.Generic;      // List
using UnityEngine;                     // Lo básico de Unity

// Burbujas: un minijuego bajo el cielo pastel de Salto. Lo crea Reino al
// empezar si se juega desde el menú de minijuegos (Minijuegos.Modo("Burbujas")):
// Reino solo pone la cámara, el lienzo y la pausa; todo lo demás es de aquí.
//
// Cómo va:
//   - Llevas el monitor del jefe final (con su skin, si tienes una puesta).
//     Te mueves a izquierda y derecha y, con Espacio, disparas un cable con
//     un enchufe en la punta que sube hasta el cielo.
//   - Si el cable toca una burbuja, se parte en dos más pequeñas (grande,
//     mediana, pequeña y mini; las mini estallan del todo). Cuanto más
//     pequeña, más puntos.
//   - Si una burbuja te toca, pierdes un corazón (tienes 3) y parpadeas un
//     momento sin que te den. Sin corazones, se acaba.
//   - Sin burbujas, pasas de ronda: cada ronda trae más burbujas, más rápidas
//     y de colores más difíciles.
//
// Colores (como en Reino y Pesca), que multiplican los puntos:
//   Normal x1, Blanco x2 (bota más alto), Verde x3 (va el doble de rápido),
//   Azul x4 (aguanta 2 cables), Lila x6 (se parte en 3) y Dorado x10 (rara:
//   suelta monedas y un chip seguro).
//
// Power-ups: chips que caen de las burbujas y se cogen andando. Se ven en
// el propio monitor:
//   Doble cable (10 s): dos enchufes en la cabeza; dos cables a la vez.
//   Escudo (1 golpe): una burbuja azul a tu alrededor.
//   Reloj (5 s): las burbujas se congelan y se quedan quietas.
//   Rápido (8 s): pantalla amarilla y el cable es un láser instantáneo.
//   Vida: +1 corazón (solo sale si te falta alguno).
//
// Aquí todo se piensa en píxeles de la imagen (x hacia la derecha, y hacia
// abajo, de 0 a 480 y de 0 a 270) y se pasa al mundo con Reino.Img.

public class Burbujas : MonoBehaviour
{
    // ------------------------------------------------------------ ajustes

    private const float Suelo = 232f;              // Donde pisan el monitor y las burbujas.
    private const float Techo = 0f;
    private const float AnchoMonitor = 18f, AltoMonitor = 21f;
    private const float VelocidadMonitor = 120f;
    private const float VelocidadCable = 300f;
    private const float Gravedad = 300f;
    private const float VelocidadLado = 50f;        // Lo que avanza una burbuja normal hacia los lados.
    private const int CorazonesMaximos = 3;

    // Por tamaño (0 grande ... 3 mini): radio, altura del bote y puntos.
    private static readonly float[] Radio = { 16f, 10f, 6f, 3.5f };
    private static readonly float[] Bote = { 140f, 105f, 72f, 48f };
    private static readonly int[] PuntosTam = { 50, 100, 150, 200 };

    // Por color: nombre del dibujo, multiplicador de puntos y color de los trocitos.
    private enum Tono { Normal, Blanco, Verde, Azul, Lila, Dorado }
    private static readonly string[] NombreTono = { "Normal", "Blanco", "Verde", "Azul", "Lila", "Dorado" };
    private static readonly int[] Multiplica = { 1, 2, 3, 4, 6, 10 };
    private static readonly Color[] ColorTono =
    {
        new Color32(230, 80, 90, 255), new Color32(215, 215, 225, 255), new Color32(80, 200, 120, 255),
        new Color32(90, 140, 250, 255), new Color32(150, 100, 225, 255), new Color32(255, 196, 30, 255),
    };

    // Duración de cada power-up y cuándo empieza a parpadear (avisa de que se acaba).
    private const float DuraDoble = 10f, DuraReloj = 5f, DuraRapido = 8f, Aviso = 2f;

    private static readonly Color Amarillo = new Color32(255, 220, 90, 255);
    private static readonly Color AmarilloClaro = new Color32(255, 255, 220, 255);

    // ------------------------------------------------------------ estado

    private Reino reino;
    private HudBurbujas hud;
    private readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    public int Corazones { get; private set; } = CorazonesMaximos;
    public int Ronda { get; private set; }

    private bool jugando;
    private bool cambiandoRonda;
    private float multiplicador = 1f;               // Lo rápido que va todo en esta ronda.

    // El monitor.
    private float x = 240f;
    private float inmune;                            // Segundos sin que te den (tras un golpe).
    private float andando;                           // Para alternar los dos dibujos de andar.
    private Sprite quieto, anda1, anda2, golpe;
    private SpriteRenderer monitor, enchufes, pantalla, escudo, sombra;

    // Las burbujas.
    private class Burbuja
    {
        public Vector2 pos, vel;
        public int tam;
        public Tono tono;
        public int vida = 1;                         // Las azules aguantan 2 cables.
        public float quieta;                         // Al empezar la ronda: parpadea sin moverse.
        public SpriteRenderer dibujo;
    }
    private readonly List<Burbuja> burbujas = new List<Burbuja>();

    // Los cables (o el láser).
    private class Cable
    {
        public float x, punta;                       // La punta sube; el cable va de la punta al suelo.
        public bool laser;
        public float vida;                           // El láser solo se ve un momento.
        public SpriteRenderer enchufe, rayo, brillo;
        public readonly List<SpriteRenderer> trozos = new List<SpriteRenderer>();
    }
    private readonly List<Cable> cables = new List<Cable>();
    private float esperaLaser;

    // Los chips de power-up.
    private class Chip { public string tipo; public Vector2 pos; public float vida; public SpriteRenderer dibujo; }
    private readonly List<Chip> chips = new List<Chip>();

    // Power-ups activos.
    private float doble, reloj, rapido;
    private bool conEscudo;

    private Sprite Dibujo(string nombre)
    {
        if (!cache.TryGetValue(nombre, out Sprite s))
        {
            s = Resources.Load<Sprite>("Burbujas/" + nombre);
            cache[nombre] = s;
        }
        return s;
    }

    // ------------------------------------------------------------ arranque

    public void Preparar(Reino r)
    {
        reino = r;
        Minijuegos.MarcadorPropio = true;
        AvisoVidas.Redibujar();

        // El cielo tapa el fondo de la sala (va pegado a la cámara, un poco delante).
        SpriteRenderer fondo = Piezas.Crear(Dibujo("Fondo"), Color.white, -19, Camera.main.transform, "FondoBurbujas");
        fondo.transform.localPosition = new Vector3(0f, 0f, 10f);

        // El monitor: con la skin puesta, o el de siempre.
        quieto = Skins.DibujoPuesto(GrupoSkin.Monitor, "Quieto");
        if (quieto != null)
        {
            anda1 = Skins.DibujoPuesto(GrupoSkin.Monitor, "Anda1");
            anda2 = Skins.DibujoPuesto(GrupoSkin.Monitor, "Anda2");
            golpe = Skins.DibujoPuesto(GrupoSkin.Monitor, "Golpe");
        }
        else
        {
            quieto = Dibujo("Monitor_Quieto");
            anda1 = Dibujo("Monitor_Anda1");
            anda2 = Dibujo("Monitor_Anda2");
            golpe = Dibujo("Monitor_Golpe");
        }
        sombra = Piezas.Crear(reino.Cuadrado, new Color(0.1f, 0.15f, 0.1f, 0.35f), 9, transform, "Sombra");
        monitor = Piezas.Crear(quieto, Color.white, 10, transform, "Monitor");
        enchufes = Nuevo("Enchufes", 11);
        pantalla = Nuevo("Pantalla_Rapida", 11);
        escudo = Piezas.Crear(Resources.Load<Sprite>("SaltoInfinito/Escudo"), Color.white, 12, transform, "Escudo");

        hud = gameObject.AddComponent<HudBurbujas>();
        hud.Iniciar(this, (RectTransform)reino.Contador.transform.parent, reino.Contador.font);
        Minijuegos.Cambio += Marcador;
        DibujarMonitor();
    }

    public void Empezar()
    {
        Sonido.Poner("Salto");
        jugando = true;
        StartCoroutine(NuevaRonda());
    }

    private void OnDestroy()
    {
        Minijuegos.MarcadorPropio = false;
        Minijuegos.Cambio -= Marcador;
    }

    private void Marcador()
    {
        if (hud != null) hud.Dibujar();
    }

    // ------------------------------------------------------------ ayudas

    private SpriteRenderer Nuevo(string dibujo, int orden)
    {
        return Piezas.Crear(Dibujo(dibujo), Color.white, orden, transform, dibujo);
    }

    // Coloca un dibujo con su centro en un punto de la imagen.
    private static void Poner(SpriteRenderer r, Vector2 centro)
    {
        r.transform.position = Piezas.Ajustar(Reino.Img(centro.x, centro.y), r.sprite.rect.size);
    }

    // Un rectángulo de color a partir de su esquina de arriba a la izquierda.
    private static void Rect(SpriteRenderer r, float x0, float y0, float w, float h)
    {
        Piezas.Rectangulo(r, Reino.Img(x0 + w / 2f, y0 + h / 2f), new Vector2(w, h));
    }

    // ¿Se tocan un círculo y un rectángulo (esquina de arriba a la izquierda y tamaño)?
    private static bool Toca(Vector2 c, float radio, float x0, float y0, float w, float h)
    {
        float px = Mathf.Clamp(c.x, x0, x0 + w);
        float py = Mathf.Clamp(c.y, y0, y0 + h);
        return (c - new Vector2(px, py)).sqrMagnitude < radio * radio;
    }

    // ------------------------------------------------------------ rondas

    private IEnumerator NuevaRonda()
    {
        cambiandoRonda = true;
        Ronda++;
        Marcador();
        multiplicador = Mathf.Min(1.7f, 1f + 0.05f * (Ronda - 1));
        StartCoroutine(reino.TextoFlotante(Idioma.F("RONDA {0}", Ronda), Reino.Img(240f, 110f)));
        yield return new WaitForSeconds(0.6f);

        // Cuántas: 1 grande en la primera; luego más grandes y medianas.
        int grandes = Mathf.Min(4, 1 + (Ronda - 1) / 2);
        int medianas = (Ronda - 1) % 2 + Mathf.Clamp((Ronda - 5) / 2, 0, 4);
        List<int> tams = new List<int>();
        for (int i = 0; i < grandes; i++) tams.Add(0);
        for (int i = 0; i < medianas; i++) tams.Add(1);

        // Repartidas de lado a lado, arriba; quietas y parpadeando un segundo.
        for (int i = 0; i < tams.Count; i++)
        {
            float bx = Mathf.Lerp(50f, 430f, (i + 0.5f) / tams.Count) + Random.Range(-15f, 15f);
            Tono t = ElegirTono();
            int tam = tams[i];
            if (t == Tono.Lila || t == Tono.Dorado) tam = Mathf.Max(tam, 1);   // Estas, nunca enormes.
            Burbuja b = Crear(new Vector2(bx, Random.Range(55f, 85f)), tam, t);
            b.vel = new Vector2((Random.value < 0.5f ? -1f : 1f) * VelocidadLado, 0f);
            b.quieta = 1.2f;
        }

        // A veces, una dorada de regalo (cada vez más a menudo).
        if (Random.value < Mathf.Min(0.15f, 0.03f + 0.01f * Ronda))
        {
            Burbuja d = Crear(new Vector2(Random.Range(80f, 400f), 50f), 1, Tono.Dorado);
            d.vel = new Vector2(VelocidadLado, 0f);
            d.quieta = 1.2f;
        }
        cambiandoRonda = false;
    }

    // Lo raro de cada burbuja: como en Reino, cada vez sube más a menudo.
    private Tono ElegirTono()
    {
        float sube = Mathf.Min(0.6f, 0.06f * Ronda);
        int t = 0;
        while (t < (int)Tono.Lila && Random.value < sube)
        {
            t++;
        }
        return (Tono)t;
    }

    private Burbuja Crear(Vector2 pos, int tam, Tono tono)
    {
        Burbuja b = new Burbuja { pos = pos, tam = tam, tono = tono, vida = tono == Tono.Azul ? 2 : 1 };
        b.dibujo = Nuevo(NombreDibujo(b), 5);
        burbujas.Add(b);
        return b;
    }

    private static string NombreDibujo(Burbuja b)
    {
        string n = "Burbuja_" + NombreTono[(int)b.tono] + "_" + b.tam;
        if (b.tono == Tono.Azul && b.vida == 1) n += "_Rota";
        return n;
    }

    private float AlturaBote(Burbuja b)
    {
        float h = Bote[b.tam];
        if (b.tono == Tono.Blanco) h *= 1.3f;
        return Mathf.Min(h, Suelo - Radio[b.tam] * 2f - 24f);   // Que no se meta en el marcador.
    }

    // ------------------------------------------------------------ cada fotograma

    private void Update()
    {
        float dt = Time.deltaTime;
        if (!jugando || dt <= 0f)
        {
            return;
        }
        if (!Minijuegos.Activo)
        {
            jugando = false;   // Se ha acabado (sin corazones).
            return;
        }

        // Lo que pulsas.
        float mover = 0f;
        bool disparar = false;
        if (!Pausa.Bloquea)
        {
            mover = Input.GetAxisRaw("Horizontal");
            disparar = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.X)
                    || Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.UpArrow)
                    || Input.GetKeyDown(KeyCode.W);
            if (ControlesMovil.Activo)
            {
                ControlesMovil.MostrarFlechas(ControlesMovil.Flechas.Juntas, conAtaque: true);
                if (ControlesMovil.Eje.x != 0f) mover = ControlesMovil.Eje.x;
                disparar |= ControlesMovil.AtaquePulsado;
            }
        }

        // Los power-ups se gastan.
        doble = Mathf.Max(0f, doble - dt);
        reloj = Mathf.Max(0f, reloj - dt);
        rapido = Mathf.Max(0f, rapido - dt);
        inmune = Mathf.Max(0f, inmune - dt);
        esperaLaser = Mathf.Max(0f, esperaLaser - dt);

        // El monitor.
        x = Mathf.Clamp(x + mover * VelocidadMonitor * dt, AnchoMonitor / 2f, 480f - AnchoMonitor / 2f);
        andando = mover != 0f ? andando + dt : 0f;
        if (disparar) Disparar();

        MoverCables(dt);
        MoverBurbujas(dt);
        MoverChips(dt);
        Golpes();

        // Sin burbujas: ronda superada.
        if (burbujas.Count == 0 && !cambiandoRonda && jugando)
        {
            StartCoroutine(RondaSuperada());
        }
        DibujarMonitor();
    }

    // ------------------------------------------------------------ disparar

    private void Disparar()
    {
        if (rapido > 0f)
        {
            // Láser: sube al instante y rompe todo lo que hay en su columna.
            if (esperaLaser > 0f) return;
            esperaLaser = 0.3f;
            Cable l = new Cable { x = x, punta = Techo, laser = true, vida = 0.12f };
            l.rayo = Piezas.Crear(reino.Cuadrado, Amarillo, 7, transform, "Laser");
            l.brillo = Piezas.Crear(reino.Cuadrado, AmarilloClaro, 8, transform, "Laser");
            Rect(l.rayo, Mathf.Round(x) - 1f, Techo, 3f, Suelo - AltoMonitor - Techo);
            Rect(l.brillo, Mathf.Round(x), Techo, 1f, Suelo - AltoMonitor - Techo);
            cables.Add(l);
            Sonido.Efecto("Disparo", 0.6f, 1.4f);
            for (int i = burbujas.Count - 1; i >= 0; i--)
            {
                Burbuja b = burbujas[i];
                if (b.quieta <= 0f && Toca(b.pos, Radio[b.tam], x - 1.5f, Techo, 3f, Suelo))
                {
                    Romper(b);
                }
            }
            return;
        }

        int maximo = doble > 0f ? 2 : 1;
        int enElAire = 0;
        foreach (Cable c in cables) if (!c.laser) enElAire++;
        if (enElAire >= maximo) return;

        Cable nuevo = new Cable { x = Mathf.Round(x), punta = Suelo - AltoMonitor };
        nuevo.enchufe = Nuevo("Enchufe", 7);
        cables.Add(nuevo);
        Sonido.Efecto("Disparo", 0.5f, 0.9f);
    }

    private void MoverCables(float dt)
    {
        for (int i = cables.Count - 1; i >= 0; i--)
        {
            Cable c = cables[i];
            bool fuera;
            if (c.laser)
            {
                c.vida -= dt;
                fuera = c.vida <= 0f;
            }
            else
            {
                c.punta -= VelocidadCable * dt;
                fuera = c.punta <= Techo;
                // ¿Toca alguna burbuja? El cable va de la punta hasta el suelo.
                if (!fuera)
                {
                    foreach (Burbuja b in burbujas)
                    {
                        if (b.quieta <= 0f && Toca(b.pos, Radio[b.tam], c.x - 1f, c.punta, 3f, Suelo - c.punta))
                        {
                            Romper(b);
                            fuera = true;
                            break;
                        }
                    }
                }
            }
            if (fuera)
            {
                QuitarCable(c);
                cables.RemoveAt(i);
            }
            else if (!c.laser)
            {
                DibujarCable(c);
            }
        }
    }

    // El cable: el enchufe arriba y trocitos ondulados hasta el suelo.
    private void DibujarCable(Cable c)
    {
        Poner(c.enchufe, new Vector2(c.x + 0.5f, Mathf.Round(c.punta) + 2.5f));
        float desde = Mathf.Round(c.punta) + 5f;
        int n = Mathf.Max(0, Mathf.CeilToInt((Suelo - desde) / 6f));
        while (c.trozos.Count < n)
        {
            c.trozos.Add(Nuevo("Cable", 6));
        }
        for (int k = 0; k < c.trozos.Count; k++)
        {
            bool ver = k < n;
            c.trozos[k].enabled = ver;
            if (ver) Poner(c.trozos[k], new Vector2(c.x + 0.5f, desde + k * 6f + 3f));
        }
    }

    private static void QuitarCable(Cable c)
    {
        if (c.enchufe != null) Destroy(c.enchufe.gameObject);
        if (c.rayo != null) Destroy(c.rayo.gameObject);
        if (c.brillo != null) Destroy(c.brillo.gameObject);
        foreach (SpriteRenderer t in c.trozos) Destroy(t.gameObject);
    }

    // ------------------------------------------------------------ burbujas

    private void MoverBurbujas(float dt)
    {
        bool congeladas = reloj > 0f;
        float m = multiplicador;
        foreach (Burbuja b in burbujas)
        {
            if (b.quieta > 0f)
            {
                b.quieta -= dt;
            }
            else if (!congeladas)
            {
                float r = Radio[b.tam];
                float lado = b.tono == Tono.Verde ? 2f : 1f;
                // Más rápido sin cambiar la altura del bote: gravedad x m² y botes x m.
                float g = Gravedad * m * m;
                b.vel.y += g * dt;
                b.pos += new Vector2(b.vel.x * lado * m, b.vel.y) * dt;
                if (b.pos.x < r) { b.pos.x = r; b.vel.x = Mathf.Abs(b.vel.x); }
                if (b.pos.x > 480f - r) { b.pos.x = 480f - r; b.vel.x = -Mathf.Abs(b.vel.x); }
                if (b.pos.y < Techo + r) { b.pos.y = Techo + r; b.vel.y = Mathf.Abs(b.vel.y); }
                if (b.pos.y > Suelo - r)
                {
                    b.pos.y = Suelo - r;
                    b.vel.y = -Mathf.Sqrt(2f * g * AlturaBote(b));
                }
            }

            // El dibujo: congelada con el reloj (parpadea cuando se acaba) y
            // parpadeando al empezar la ronda.
            bool helada = congeladas && (reloj > Aviso || (int)(reloj * 8f) % 2 == 0);
            b.dibujo.sprite = Dibujo(helada ? "Helada_" + b.tam : NombreDibujo(b));
            b.dibujo.enabled = b.quieta <= 0f || (int)(b.quieta * 10f) % 2 == 0;
            Poner(b.dibujo, b.pos);
        }
    }

    // Un cable (o el láser) le da a una burbuja.
    private void Romper(Burbuja b)
    {
        // La azul aguanta el primero: se agrieta y da un saltito.
        if (b.tono == Tono.Azul && b.vida > 1)
        {
            b.vida--;
            b.vel.y = Mathf.Min(b.vel.y, -80f);
            reino.Trocitos(Reino.Img(b.pos.x, b.pos.y), ColorTono[(int)b.tono], 3);
            Sonido.Efecto("Ladrillo", 0.6f);
            return;
        }

        burbujas.Remove(b);
        Destroy(b.dibujo.gameObject);
        int puntos = PuntosTam[b.tam] * Multiplica[(int)b.tono];
        Minijuegos.Sumar(puntos);
        reino.Trocitos(Reino.Img(b.pos.x, b.pos.y), ColorTono[(int)b.tono], 4 + (3 - b.tam) * 2);
        Sonido.Efecto("Explosion", 0.35f, 1f + 0.25f * b.tam);
        StartCoroutine(reino.TextoFlotante("+" + puntos, Reino.Img(b.pos.x, b.pos.y - 8f)));

        // La dorada suelta monedas y un chip seguro.
        if (b.tono == Tono.Dorado)
        {
            int monedas = 5 + Ronda / 2;
            Progreso.SumarMonedas(monedas);
            Sonido.Efecto("Moneda");
            StartCoroutine(reino.TextoFlotante("+" + monedas + "g", Reino.Img(b.pos.x, b.pos.y - 22f)));
            SoltarChip(b.pos);
        }
        else if (Random.value < 0.07f)
        {
            SoltarChip(b.pos);
        }

        // Se parte: en 2 (en 3 las lilas). Las de las doradas ya son normales.
        if (b.tam < Radio.Length - 1)
        {
            int piezas = b.tono == Tono.Lila ? 3 : 2;
            Tono hijas = b.tono == Tono.Dorado ? Tono.Normal : b.tono;
            for (int k = 0; k < piezas; k++)
            {
                float lado = piezas == 2 ? (k == 0 ? -1f : 1f) : (k - 1f);
                Burbuja h = Crear(b.pos + new Vector2(lado * 4f, 0f), b.tam + 1, hijas);
                float vx = lado == 0f ? (Random.value < 0.5f ? -0.5f : 0.5f) : lado;
                h.vel = new Vector2(vx * VelocidadLado, 0f);
                // Un saltito hacia arriba al partirse (media altura de su bote).
                float g = Gravedad * multiplicador * multiplicador;
                h.vel.y = -Mathf.Sqrt(2f * g * AlturaBote(h) * 0.5f);
            }
        }
    }

    // ¿Te toca alguna burbuja?
    private void Golpes()
    {
        if (inmune > 0f || !jugando) return;
        float x0 = x - AnchoMonitor / 2f + 3f, y0 = Suelo - AltoMonitor + 4f;
        foreach (Burbuja b in burbujas)
        {
            if (b.quieta > 0f) continue;
            if (Toca(b.pos, Radio[b.tam] - 1f, x0, y0, AnchoMonitor - 6f, AltoMonitor - 4f))
            {
                Golpeado();
                return;
            }
        }
    }

    private void Golpeado()
    {
        inmune = 1.6f;
        if (conEscudo)
        {
            // El escudo se rompe y te salva.
            conEscudo = false;
            reino.Trocitos(Reino.Img(x, Suelo - 11f), new Color32(120, 190, 255, 255), 10);
            Sonido.Efecto("Explosion", 0.4f, 1.5f);
            return;
        }
        Corazones--;
        reino.Temblar(0.25f);
        Marcador();
        if (Corazones <= 0)
        {
            jugando = false;
            Vidas.Perder();   // En minijuegos: récord y vuelta a la lista.
            return;
        }
        Sonido.Efecto("PerderVida");
    }

    private IEnumerator RondaSuperada()
    {
        cambiandoRonda = true;
        foreach (Cable c in cables) QuitarCable(c);
        cables.Clear();
        int premio = 100 * Ronda;
        int monedas = 1 + Ronda / 3;
        Minijuegos.Sumar(premio);
        Progreso.SumarMonedas(monedas);
        Sonido.Efecto("PowerUp");
        StartCoroutine(reino.TextoFlotante(Idioma.T("¡Ronda superada!"), Reino.Img(240f, 90f)));
        StartCoroutine(reino.TextoFlotante("+" + premio + "  +" + monedas + "g", Reino.Img(240f, 106f)));
        yield return new WaitForSeconds(1.6f);
        if (jugando) yield return NuevaRonda();
    }

    // ------------------------------------------------------------ chips

    private void SoltarChip(Vector2 donde)
    {
        if (chips.Count >= 2) return;
        // Pesos: doble 3, escudo 2, reloj 2, rápido 2, vida 0,6 (solo si te falta un corazón).
        string[] tipos = { "Doble", "Escudo", "Reloj", "Rapido", "Vida" };
        float[] peso = { 3f, 2f, 2f, 2f, Corazones < CorazonesMaximos ? 0.6f : 0f };
        float total = 0f;
        foreach (float p in peso) total += p;
        float r = Random.value * total;
        string tipo = tipos[0];
        for (int i = 0; i < tipos.Length; i++)
        {
            r -= peso[i];
            if (r <= 0f) { tipo = tipos[i]; break; }
        }
        Chip c = new Chip { tipo = tipo, pos = donde, vida = 7f };
        c.dibujo = Nuevo("Chip_" + tipo, 8);
        chips.Add(c);
    }

    private void MoverChips(float dt)
    {
        for (int i = chips.Count - 1; i >= 0; i--)
        {
            Chip c = chips[i];
            if (c.pos.y < Suelo - 7.5f)
            {
                c.pos.y = Mathf.Min(Suelo - 7.5f, c.pos.y + 70f * dt);   // Cae despacio.
            }
            else
            {
                c.vida -= dt;   // En el suelo, se va gastando.
            }
            bool cogido = Mathf.Abs(c.pos.x - x) < (AnchoMonitor + 13f) / 2f && c.pos.y > Suelo - AltoMonitor - 8f;
            if (cogido) Coger(c.tipo);
            if (cogido || c.vida <= 0f)
            {
                Destroy(c.dibujo.gameObject);
                chips.RemoveAt(i);
                continue;
            }
            c.dibujo.enabled = c.vida > Aviso || (int)(c.vida * 8f) % 2 == 0;
            Poner(c.dibujo, c.pos);
        }
    }

    private void Coger(string tipo)
    {
        string nombre = "";
        switch (tipo)
        {
            case "Doble": doble = DuraDoble; nombre = "Doble cable"; break;
            case "Escudo": conEscudo = true; nombre = "Escudo"; break;
            case "Reloj": reloj = DuraReloj; nombre = "Reloj"; break;
            case "Rapido": rapido = DuraRapido; nombre = "Rápido"; break;
            case "Vida":
                Corazones = Mathf.Min(CorazonesMaximos, Corazones + 1);
                nombre = "+1 vida";
                Marcador();
                break;
        }
        Sonido.Efecto("PowerUp");
        StartCoroutine(reino.TextoFlotante(Idioma.T(nombre), Reino.Img(x, Suelo - 36f)));
    }

    // ------------------------------------------------------------ dibujar el monitor

    private void DibujarMonitor()
    {
        Sprite s = quieto;
        if (inmune > 1.3f) s = golpe;
        else if (andando > 0f) s = (int)(andando / 0.12f) % 2 == 0 ? anda1 : anda2;
        monitor.sprite = s;
        // Tras un golpe parpadea (sin que te puedan dar).
        monitor.enabled = inmune <= 0f || (int)(inmune * 12f) % 2 == 0;
        Vector2 centro = new Vector2(Mathf.Round(x), Suelo - AltoMonitor / 2f);
        Poner(monitor, centro);
        Rect(sombra, Mathf.Round(x) - 8f, Suelo - 1f, 16f, 2f);

        // Los efectos de los power-ups, en el propio monitor (parpadean al acabarse).
        enchufes.enabled = monitor.enabled && Encendido(doble);
        Poner(enchufes, centro + new Vector2(0f, -AltoMonitor / 2f - 2f));
        pantalla.enabled = monitor.enabled && Encendido(rapido);
        Poner(pantalla, centro + new Vector2(0f, -3f));   // Sobre la pantalla del monitor.
        escudo.enabled = conEscudo;
        Poner(escudo, centro + new Vector2(0f, -1f));
    }

    private static bool Encendido(float quedan)
    {
        return quedan > Aviso || (quedan > 0f && (int)(quedan * 8f) % 2 == 0);
    }
}
