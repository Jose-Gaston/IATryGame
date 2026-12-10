using System.Collections;              // IEnumerator, para las corrutinas
using System.Collections.Generic;      // List, Dictionary
using UnityEngine;                     // Lo básico de Unity
using UnityEngine.SceneManagement;     // Para volver al menú

// Reino por oleadas: el modo minijuego de Reino. Lo crea Reino al empezar si
// se juega desde el menú de minijuegos.
//
// Cómo va:
//   - Los enemigos entran por oleadas. La oleada acaba cuando no queda ninguno.
//   - Al acabar cada oleada eliges 1 de 3 mejoras (cada una sube hasta nivel 5).
//   - Cada 5 oleadas sale un jefe: Gólem, Rey Slime, Espantapájaros, Caballo
//     de Troya y Seta Madre. Al vencerlo suelta un cofre con habilidades
//     (voltereta, arco, rayo, onda, espada giratoria).
//   - Después de los 5 jefes (oleada 25) empieza otra "vuelta": todo vuelve,
//     pero de color (blanco, verde, azul, lila y dorado: de más flojo a más
//     fuerte). Cuanto más color, más vida, más rápido y más ataques.
//   - Tienes 5 corazones para toda la partida. Sin corazones se acaba: récord
//     y pantalla de fin.
//
// Es difícil a propósito: cada oleada trae más enemigos, más fuertes, más
// rápidos y salen más a la vez. Los enemigos dorados sueltan un puñado de
// monedas al morir.

public class Oleadas : MonoBehaviour
{
    // ------------------------------------------------------------ las mejoras

    // Una mejora o habilidad del catálogo.
    public class Mejora
    {
        public string clave;        // Nombre interno (y el del icono: I_Clave).
        public string nombre;       // Lo que pone en la tarjeta (en español; se traduce).
        public string desc;
        public bool habilidad;      // true: sale en el cofre del jefe.
        public bool rara;           // Las raras salen menos.
        public string requiere;     // Otra que hace falta tener antes (o null).
    }

    public static readonly Mejora[] Catalogo =
    {
        new Mejora { clave = "EspadaLarga", nombre = "Espada larga", desc = "El tajo llega más lejos." },
        new Mejora { clave = "Filo", nombre = "Filo", desc = "Más daño." },
        new Mejora { clave = "Botas", nombre = "Botas", desc = "Andas más rápido." },
        new Mejora { clave = "Corazon", nombre = "Corazón", desc = "+1 vida y te cura." },
        new Mejora { clave = "Prisa", nombre = "Prisa", desc = "Tajos más seguidos.", rara = true },
        new Mejora { clave = "Iman", nombre = "Imán", desc = "El oro viene solo.", rara = true },
        new Mejora { clave = "Escudo", nombre = "Escudo", desc = "Para un golpe de vez en cuando.", rara = true },
        new Mejora { clave = "Suerte", nombre = "Suerte", desc = "Más oro y más objetos.", rara = true },
        new Mejora { clave = "TajoDoble", nombre = "Tajo doble", desc = "Golpeas delante y detrás.", rara = true },
        new Mejora { clave = "VolteretaLarga", nombre = "Voltereta larga", desc = "Ruedas más lejos y antes.", rara = true, requiere = "Voltereta" },
        new Mejora { clave = "Voltereta", nombre = "Voltereta", desc = "Shift: ruedas y eres intocable.", habilidad = true },
        new Mejora { clave = "Arco", nombre = "Arco", desc = "Dispara flechas al más cercano.", habilidad = true },
        new Mejora { clave = "Rayo", nombre = "Rayo", desc = "Cae un rayo cada pocos segundos.", habilidad = true },
        new Mejora { clave = "Onda", nombre = "Onda", desc = "El tajo lanza una onda.", habilidad = true },
        new Mejora { clave = "EspadaGiratoria", nombre = "Espada giratoria", desc = "Una espada gira a tu alrededor.", habilidad = true },
    };

    public const int NivelMaximo = 5;

    // Los colores de nivel (de las mejoras, de los enemigos y de los jefes).
    public static readonly Color[] ColoresNivel =
    {
        new Color32(200, 200, 200, 255),   // 0: normal (solo enemigos)
        new Color32(230, 230, 238, 255),   // 1: blanco
        new Color32(80, 220, 130, 255),    // 2: verde
        new Color32(90, 150, 255, 255),    // 3: azul
        new Color32(170, 110, 240, 255),   // 4: lila
        new Color32(255, 205, 40, 255),    // 5: dorado
    };
    public static readonly string[] NombresColor = { "Normal", "Blanco", "Verde", "Azul", "Lila", "Dorado" };

    // ------------------------------------------------------------ los enemigos

    private class TipoEnemigo
    {
        public string clase;                // También el nombre de sus dibujos (E_Clase_Color_N).
        public EnemigoReino.Tipo tipo;
        public int vida;
        public float vel;
        public int fotogramas;
        public Color trozos;
        public int desde;                   // A partir de qué oleada sale.
    }

    private static readonly TipoEnemigo[] Tipos =
    {
        new TipoEnemigo { clase = "Gominola", tipo = EnemigoReino.Tipo.Andante, vida = 1, vel = 38f, fotogramas = 2, trozos = new Color32(255, 143, 196, 255), desde = 1 },
        new TipoEnemigo { clase = "Escarabajo", tipo = EnemigoReino.Tipo.Andante, vida = 2, vel = 44f, fotogramas = 2, trozos = new Color32(111, 214, 176, 255), desde = 1 },
        new TipoEnemigo { clase = "Slime", tipo = EnemigoReino.Tipo.Andante, vida = 3, vel = 28f, fotogramas = 2, trozos = new Color32(72, 181, 111, 255), desde = 1 },
        new TipoEnemigo { clase = "Murcielago", tipo = EnemigoReino.Tipo.Volador, vida = 1, vel = 74f, fotogramas = 2, trozos = new Color32(126, 100, 168, 255), desde = 2 },
        new TipoEnemigo { clase = "Caracol", tipo = EnemigoReino.Tipo.Tirador, vida = 2, vel = 26f, fotogramas = 2, trozos = new Color32(155, 127, 196, 255), desde = 6 },
        new TipoEnemigo { clase = "Error", tipo = EnemigoReino.Tipo.Andante, vida = 2, vel = 50f, fotogramas = 2, trozos = new Color32(196, 90, 74, 255), desde = 6 },
        new TipoEnemigo { clase = "Brincador", tipo = EnemigoReino.Tipo.Saltador, vida = 2, vel = 34f, fotogramas = 2, trozos = new Color32(111, 160, 255, 255), desde = 7 },
        new TipoEnemigo { clase = "Caballito", tipo = EnemigoReino.Tipo.Cargador, vida = 3, vel = 32f, fotogramas = 2, trozos = new Color32(168, 106, 58, 255), desde = 11 },
        new TipoEnemigo { clase = "Seta", tipo = EnemigoReino.Tipo.Seta, vida = 3, vel = 0f, fotogramas = 3, trozos = new Color32(232, 88, 74, 255), desde = 11 },
        new TipoEnemigo { clase = "Polilla", tipo = EnemigoReino.Tipo.Volador, vida = 1, vel = 58f, fotogramas = 2, trozos = new Color32(111, 154, 90, 255), desde = 12 },
    };

    private static readonly string[] Jefes = { "Golem", "ReySlime", "Espantapajaros", "Caballo", "Seta" };
    private static readonly string[] NombresJefe = { "Gólem", "Rey Slime", "Espantapájaros", "Caballo de Troya", "Seta Madre" };

    // ------------------------------------------------------------ estado

    private Reino reino;
    private MenuOleadas menu;
    private readonly Dictionary<string, int> niveles = new Dictionary<string, int>();
    private readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    public int Oleada { get; private set; }
    public int VidasMax { get; private set; } = 5;
    public int Vidas { get; private set; } = 5;
    public int Muertos { get; private set; }
    public int JefesVencidos { get; private set; }
    public int OroGanado => Progreso.Monedas - oroAlEmpezar;
    public int PorSalir { get; private set; }       // Enemigos de esta oleada que aún no han salido.
    public int TotalOleada { get; private set; }
    public int Quedan => PorSalir + reino.Enemigos.Count + (hayJefe ? 1 : 0);
    public bool Terminada { get; private set; }

    private int oroAlEmpezar;
    private int gemas;                                // Mejoras gratis pendientes.
    private bool hayJefe;
    private Vector2 posJefe;
    private GolemReino golem;
    private readonly List<SpriteRenderer> auraGolem = new List<SpriteRenderer>();
    private int nivelGolem;
    private float lentoQueda;                         // El reloj: segundos de enemigos lentos.
    private float imanQueda;                          // El imán (objeto): segundos atrayendo todo el oro.
    private float escudoCarga;                        // Segundos para que el escudo vuelva a estar listo.
    private float arco, rayo;                         // Relojes de las habilidades.
    private readonly List<SpriteRenderer> espadas = new List<SpriteRenderer>();
    private readonly List<int> golpeEspada = new List<int>();
    private float giroEspadas, cambioGolpeEspadas;

    // Un objeto del suelo (corazón, imán, bomba, reloj, gema).
    private class Objeto { public string clave; public SpriteRenderer dibujo; public Vector2 pos; public float vida = 12f; }
    private readonly List<Objeto> objetos = new List<Objeto>();

    // Algo que lanzas tú: flechas y ondas.
    private class Proyectil
    {
        public SpriteRenderer dibujo;
        public Vector2 pos, vel, tam;
        public float vida;
        public int golpe, dano;
        public bool atraviesa;
    }
    private readonly List<Proyectil> proyectiles = new List<Proyectil>();

    // ------------------------------------------------------------ lo que preguntan los demás

    public int Nivel(string clave)
    {
        return niveles.TryGetValue(clave, out int n) ? n : 0;
    }

    public float MultVelocidad => 1f + 0.1f * Nivel("Botas");
    public float MultEsperaTajo => Mathf.Max(0.45f, 1f - 0.11f * Nivel("Prisa"));
    public float MultAlcance => 1f + 0.15f * Nivel("EspadaLarga");
    public int DanoTajo => 1 + Nivel("Filo");
    public bool TieneVoltereta => Nivel("Voltereta") > 0;
    public float EsperaRodar => Mathf.Max(0.35f, (1.4f - 0.1f * (Nivel("Voltereta") - 1)) * (1f - 0.1f * Nivel("VolteretaLarga")));
    public float VelocidadRodar => 230f * (1f + 0.15f * Nivel("VolteretaLarga"));
    public float CargaEscudo => Nivel("Escudo") > 0 ? Mathf.Clamp01(escudoCarga / EsperaEscudo) : 1f;
    private float EsperaEscudo => Mathf.Max(5f, 15f - 2f * Nivel("Escudo"));
    public float CargaArco => Nivel("Arco") > 0 ? Mathf.Clamp01(arco / EsperaArco) : 1f;
    private float EsperaArco => Mathf.Max(0.5f, 1.7f - 0.25f * (Nivel("Arco") - 1));
    public float CargaRayo => Nivel("Rayo") > 0 ? Mathf.Clamp01(rayo / EsperaRayo) : 1f;
    private float EsperaRayo => Mathf.Max(1.2f, 4.5f - 0.65f * (Nivel("Rayo") - 1));
    public CuboReino Jugador => reino.Jugador;

    // La vuelta en la que vamos: 0 en las oleadas 1-25, 1 en las 26-50...
    private int Vuelta => (Oleada - 1) / 25;

    // Un dibujo de Resources/ReinoOleadas (se guarda para no cargarlo dos veces).
    public Sprite Dibujo(string nombre)
    {
        if (!cache.TryGetValue(nombre, out Sprite s))
        {
            s = Resources.Load<Sprite>("ReinoOleadas/" + nombre);
            cache[nombre] = s;
        }
        return s;
    }

    private Sprite[] Fotogramas(string prefijo, int nivel, int cuantos)
    {
        Sprite[] f = new Sprite[cuantos];
        for (int i = 0; i < cuantos; i++)
        {
            f[i] = Dibujo(prefijo + "_" + NombresColor[Mathf.Clamp(nivel, 0, 5)] + "_" + i);
        }
        return f;
    }

    // ------------------------------------------------------------ arranque

    public void Preparar(Reino r)
    {
        reino = r;
        EnemigoReino.Lento = 1f;
        oroAlEmpezar = Progreso.Monedas;
        Minijuegos.MarcadorPropio = true;   // Los puntos los pintamos nosotros.
        AvisoVidas.Redibujar();
        menu = gameObject.AddComponent<MenuOleadas>();
        menu.Iniciar(this, (RectTransform)reino.Contador.transform.parent, reino.Contador.font);
    }

    public void Empezar()
    {
        StartCoroutine(Bucle());
    }

    private void OnDestroy()
    {
        EnemigoReino.Lento = 1f;
        Minijuegos.MarcadorPropio = false;
    }

    // ------------------------------------------------------------ las oleadas

    private IEnumerator Bucle()
    {
        while (!Terminada)
        {
            Oleada++;
            bool conJefe = Oleada % 5 == 0;
            menu.Dibujar();
            if (conJefe)
            {
                int cual = (Oleada / 5 - 1) % 5;
                int nivel = Mathf.Min(5, Vuelta);
                menu.Anuncio(Idioma.F("OLEADA {0}", Oleada),
                             Idioma.T(NombresJefe[cual]) + (nivel > 0 ? "  ·  " + Idioma.F("nivel {0}", Idioma.T(NombresColor[nivel]).ToUpper()) : ""),
                             ColoresNivel[Mathf.Max(nivel, 0)], true);
                Sonido.Poner("Jefe_Epica");
                yield return new WaitForSeconds(1.2f);
                yield return OleadaJefe(cual, nivel);
                Sonido.Poner("Reino");
            }
            else
            {
                menu.Anuncio(Idioma.F("OLEADA {0}", Oleada), "", ColoresNivel[1], false);
                yield return new WaitForSeconds(0.8f);
                yield return OleadaNormal(NumeroEnemigos(Oleada));
            }
            if (Terminada) yield break;

            // ¡Oleada superada!
            Minijuegos.Sumar(25 * Oleada);
            Sonido.Efecto("PowerUp");
            imanQueda = Mathf.Max(imanQueda, 1.5f);   // El oro que queda viene hacia ti.
            yield return new WaitForSeconds(1f);
            if (Terminada) yield break;

            if (conJefe)
            {
                yield return Cofre();
            }
            else
            {
                yield return ElegirMejora(false);
            }
            while (gemas > 0 && !Terminada)
            {
                gemas--;
                yield return ElegirMejora(false);
            }
        }
    }

    // Cuántos enemigos trae una oleada normal: cada vez más.
    private static int NumeroEnemigos(int n)
    {
        return Mathf.Min(60, 6 + Mathf.RoundToInt(n * 2.1f));
    }

    private IEnumerator OleadaNormal(int total)
    {
        TotalOleada = total;
        PorSalir = total;
        int maxVivos = Mathf.Min(34, 6 + Oleada);
        float espera = Mathf.Max(0.22f, 1.1f - Oleada * 0.04f);
        while (PorSalir > 0 && !Terminada)
        {
            if (reino.Enemigos.Count < maxVivos)
            {
                // Salen de dos en dos (o de tres) cuanto más avanzas.
                int grupo = Mathf.Min(PorSalir, 1 + Random.Range(0, 1 + Oleada / 6));
                for (int i = 0; i < grupo; i++)
                {
                    PorSalir--;
                    StartCoroutine(Aparecer(ElegirTipo(), NivelParaEnemigo()));
                }
            }
            yield return new WaitForSeconds(espera);
        }
        while (Quedan > 0 && !Terminada)
        {
            yield return null;
        }
    }

    private TipoEnemigo ElegirTipo()
    {
        List<TipoEnemigo> posibles = new List<TipoEnemigo>();
        foreach (TipoEnemigo t in Tipos)
        {
            if (Oleada >= t.desde || Vuelta > 0)
            {
                posibles.Add(t);
            }
        }
        return posibles[Random.Range(0, posibles.Count)];
    }

    // El color de un enemigo: el de la vuelta, y a veces uno o dos más.
    private int NivelParaEnemigo()
    {
        int nivel = Mathf.Min(5, Vuelta);
        float prob = Mathf.Min(0.55f, 0.035f * Oleada);
        if (Random.value < prob) nivel++;
        if (Oleada > 12 && Random.value < prob * 0.4f) nivel++;

        // El dorado especial: desde la oleada 3 puede salir uno de vez en
        // cuando (1,5 % al principio, sube hasta el 6 %). Tiene mucha vida y
        // suelta un puñado de monedas.
        float dorado = Mathf.Min(0.06f, 0.015f + 0.0015f * (Oleada - 3));
        if (Oleada >= 3 && Random.value < dorado)
        {
            nivel = 5;
        }
        return Mathf.Clamp(nivel, 0, 5);
    }

    // Un sitio por donde entrar: el arco del muro o los bordes, lejos de ti.
    private Vector2 SitioDeEntrada()
    {
        for (int i = 0; i < 30; i++)
        {
            Vector2 p;
            int lado = Random.Range(0, 4);
            if (lado == 0) p = Reino.Img(Random.Range(280f, 320f), 84f);            // El arco.
            else if (lado == 1) p = Reino.Img(10f, Random.Range(90f, 260f));        // Izquierda.
            else if (lado == 2) p = Reino.Img(470f, Random.Range(90f, 260f));       // Derecha.
            else p = Reino.Img(Random.Range(20f, 460f), 262f);                      // Abajo.
            if (Vector2.Distance(p, reino.Jugador.Posicion) > 80f)
            {
                return p;
            }
        }
        return Reino.Img(300f, 84f);
    }

    // Un aviso parpadea un momento donde va a salir, y sale.
    private IEnumerator Aparecer(TipoEnemigo t, int nivel)
    {
        Vector2 p = SitioDeEntrada();
        SpriteRenderer aviso = Piezas.Crear(reino.Aviso, ColoresNivel[Mathf.Max(1, nivel)], 40, reino.Raiz, "Aviso");
        aviso.transform.position = Piezas.Ajustar(p + new Vector2(0f, 4f), new Vector2(16f, 16f));
        for (float k = 0f; k < 0.6f; k += Time.deltaTime)
        {
            if (aviso == null) yield break;
            aviso.enabled = (int)(k * 10f) % 2 == 0;
            yield return null;
        }
        if (aviso != null) Destroy(aviso.gameObject);
        if (Terminada) yield break;
        Poner(t, nivel, p, false);
    }

    private EnemigoReino Poner(TipoEnemigo t, int nivel, Vector2 p, bool pequeno)
    {
        // El slime siempre es de color.
        if (t.clase == "Slime") nivel = Mathf.Max(1, nivel);
        int extra = Mathf.Max(0, Vuelta - 5);   // Pasada la última vuelta, sigue subiendo.
        float vidaF = t.vida * (1f + 0.8f * nivel) * (1f + 0.05f * (Oleada - 1)) * (1f + 0.5f * extra);
        if (pequeno) vidaF *= 0.35f;
        int vida = Mathf.Max(1, Mathf.CeilToInt(vidaF));
        float vel = t.vel * (1f + 0.07f * nivel) * Mathf.Min(1.8f, 1f + 0.015f * (Oleada - 1)) * (pequeno ? 1.4f : 1f);
        Sprite[] dibujos = Fotogramas("E_" + t.clase, nivel, t.fotogramas);
        EnemigoReino e = reino.PonerEnemigo(t.tipo, dibujos, p, vida, vel, nivel > 0 ? ColoresNivel[nivel] : t.trozos);
        e.Nivel = nivel;
        e.Clase = t.clase;
        e.Pequeno = pequeno;
        e.Oleadas = this;
        e.Ritmo = 1f + 0.12f * nivel + 0.01f * Oleada;
        if (t.tipo == EnemigoReino.Tipo.Seta)
        {
            e.Bala = Dibujo("Espora");
        }
        if (pequeno)
        {
            e.transform.localScale = new Vector3(1f, 1f, 1f);
        }
        return e;
    }

    private TipoEnemigo Tipo(string clase)
    {
        foreach (TipoEnemigo t in Tipos)
        {
            if (t.clase == clase) return t;
        }
        return Tipos[0];
    }

    // Lo que usan los jefes para soltar enemigos.
    public void SoltarSlime(Vector2 p, int nivel, bool pequeno)
    {
        if (Terminada) return;
        Poner(Tipo("Slime"), nivel, Dentro(p), pequeno);
    }

    public void SoltarDeTrampilla(Vector2 p, int nivel)
    {
        if (Terminada) return;
        Poner(Random.value < 0.5f ? Tipo("Caballito") : Tipo("Escarabajo"), nivel, Dentro(p), false);
    }

    public void PlantarSeta(Vector2 p, int nivel)
    {
        if (Terminada) return;
        int setas = 0;
        foreach (EnemigoReino e in reino.Enemigos)
        {
            if (e.Clase == "Seta") setas++;
        }
        if (setas < 3)
        {
            Poner(Tipo("Seta"), nivel, Dentro(p), true);
        }
    }

    // Que un punto quede dentro del prado (no en el muro ni fuera).
    private static Vector2 Dentro(Vector2 p)
    {
        return new Vector2(Mathf.Clamp(p.x, -228f, 228f), Mathf.Clamp(p.y, -126f, 54f));
    }

    // ------------------------------------------------------------ jefes

    private IEnumerator OleadaJefe(int cual, int nivel)
    {
        int extra = Mathf.Max(0, Vuelta - 5);
        int[] vidaBase = { 22, 36, 40, 46, 42 };
        // Más vida con cada color, con cada vuelta extra y con tu daño (para
        // que con mucho Filo no caiga en dos tajos).
        float vidaF = vidaBase[cual] * (1f + 0.6f * nivel) * (1f + 0.3f * extra) * (1f + 0.45f * (DanoTajo - 1));
        int vida = Mathf.CeilToInt(vidaF);
        float ritmo = 1f + 0.15f * nivel + 0.1f * extra;
        Vector2 donde = Reino.Img(240f, 130f);
        TotalOleada = 1;
        PorSalir = 0;
        hayJefe = true;
        nivelGolem = nivel;

        if (cual == 0)
        {
            Sprite[] f = Fotogramas("J_Golem", nivel, 2);
            golem = reino.PonerGolem(f, f, donde, vida);
            golem.Empezar();
            CrearAuraGolem(nivel);
        }
        else
        {
            JefeOleada.Tipo tipo = cual == 1 ? JefeOleada.Tipo.ReySlime : cual == 2 ? JefeOleada.Tipo.Espantapajaros
                                 : cual == 3 ? JefeOleada.Tipo.Caballo : JefeOleada.Tipo.Seta;
            JefeOleada j = new GameObject("Jefe").AddComponent<JefeOleada>();
            j.transform.SetParent(reino.Raiz, false);
            j.Preparar(reino, this, tipo, Fotogramas("J_" + Jefes[cual], nivel, 2), donde, vida, nivel, ritmo,
                       ColoresNivel[Mathf.Max(1, nivel)], NombresJefe[cual]);
            reino.JefeOleada = j;
            j.Empezar();
        }

        // Desde la segunda vuelta, el jefe viene acompañado.
        if (Vuelta > 0 || Oleada >= 15)
        {
            StartCoroutine(Acompanantes(2 + Oleada / 10));
        }
        while ((hayJefe || reino.Enemigos.Count > 0 || PorSalir > 0) && !Terminada)
        {
            if (hayJefe)
            {
                posJefe = golem != null ? golem.Posicion : (reino.JefeOleada != null ? reino.JefeOleada.Posicion : posJefe);
            }
            yield return null;
        }
    }

    private IEnumerator Acompanantes(int cuantos)
    {
        PorSalir += cuantos;
        for (int i = 0; i < cuantos && !Terminada; i++)
        {
            yield return new WaitForSeconds(3f);
            PorSalir--;
            StartCoroutine(Aparecer(ElegirTipo(), NivelParaEnemigo()));
        }
    }

    // El gólem es el de la historia: su aura la ponemos desde aquí.
    private void CrearAuraGolem(int nivel)
    {
        foreach (SpriteRenderer a in auraGolem) if (a != null) Destroy(a.gameObject);
        auraGolem.Clear();
        if (nivel <= 0) return;
        for (int i = 0; i < 40 + nivel * 8; i++)
        {
            auraGolem.Add(Piezas.Crear(reino.Cuadrado, ColoresNivel[nivel], 29, reino.Raiz, "AuraGolem"));
        }
    }

    // Lo llama el jefe (o Reino, si es el gólem) al caer.
    public void JefeMuerto()
    {
        if (!hayJefe) return;
        hayJefe = false;
        JefesVencidos++;
        golem = null;
        foreach (SpriteRenderer a in auraGolem) if (a != null) Destroy(a.gameObject);
        auraGolem.Clear();
        Minijuegos.Sumar(300 * (1 + Vuelta));
        // Un buen puñado de monedas.
        for (int i = 0; i < 10 + Oleada / 2; i++)
        {
            reino.SoltarMoneda(Dentro(posJefe + Random.insideUnitCircle * 40f));
        }
        Sonido.Efecto("Explosion");
        menu.Dibujar();
    }

    // ------------------------------------------------------------ al morir un enemigo

    public void EnemigoMuerto(EnemigoReino e)
    {
        Muertos++;
        Minijuegos.Sumar(10 * (1 + e.Nivel));
        Sonido.Efecto("Explosion", 0.5f, 1.3f);
        Sonido.Avanzar();

        // El slime grande se parte en dos pequeños.
        if (e.Clase == "Slime" && !e.Pequeno && !Terminada)
        {
            for (int i = 0; i < 2; i++)
            {
                Poner(Tipo("Slime"), e.Nivel, Dentro(e.Posicion + new Vector2(i == 0 ? -8f : 8f, 0f)), true);
            }
        }

        float suerte = 1f + 0.25f * Nivel("Suerte");
        if (e.Nivel >= 5)
        {
            // ¡Los dorados sueltan un puñado de monedas!
            reino.Trocitos(e.Posicion + new Vector2(0f, 6f), ColoresNivel[5], 14);
            int n = 5 + Oleada / 5;
            for (int i = 0; i < n; i++)
            {
                reino.SoltarMoneda(Dentro(e.Posicion + Random.insideUnitCircle * 18f));
            }
        }
        else if (Random.value < (0.28f + 0.05f * e.Nivel) * suerte)
        {
            reino.SoltarMoneda(e.Posicion);
        }

        // A veces, un objeto.
        float r = Random.value / suerte;
        if (r < 0.022f) SoltarObjeto("Corazon", e.Posicion);
        else if (r < 0.036f) SoltarObjeto("Iman", e.Posicion);
        else if (r < 0.050f) SoltarObjeto("Bomba", e.Posicion);
        else if (r < 0.064f) SoltarObjeto("Reloj", e.Posicion);
        else if (r < 0.071f) SoltarObjeto("Gema", e.Posicion);
    }

    private void SoltarObjeto(string clave, Vector2 p)
    {
        Objeto o = new Objeto { clave = clave, pos = Dentro(p + new Vector2(Random.Range(-6f, 6f), 0f)) };
        o.dibujo = Piezas.Crear(Dibujo("O_" + clave), Color.white, Reino.Orden(o.pos.y), reino.Raiz, "Objeto");
        objetos.Add(o);
    }

    // ------------------------------------------------------------ los golpes que te dan

    public void Golpeado(Vector2 desde)
    {
        if (Terminada) return;
        // El escudo para un golpe si está listo.
        if (Nivel("Escudo") > 0 && escudoCarga <= 0f)
        {
            escudoCarga = EsperaEscudo;
            reino.Trocitos(reino.Jugador.Posicion + new Vector2(0f, 8f), ColoresNivel[3], 12);
            Sonido.Efecto("Pala", 0.8f, 1.4f);
            menu.Dibujar();
            return;
        }
        Vidas--;
        Sonido.Efecto(Vidas > 0 ? "Golpe" : "PerderVida");
        menu.Dibujar();
        if (Vidas <= 0)
        {
            StartCoroutine(FinDePartida());
        }
    }

    private IEnumerator FinDePartida()
    {
        Terminada = true;
        reino.Jugador.Controlable = false;
        Sonido.Parar();
        Sonido.Efecto("GameOver");
        yield return new WaitForSeconds(1.2f);

        // El récord de oleada (aparte del de puntos, que guarda Minijuegos).
        string claveOleada = "RecordOleada_Reino";
        bool recordOleada = Oleada > PlayerPrefs.GetInt(claveOleada, 0);
        if (recordOleada)
        {
            PlayerPrefs.SetInt(claveOleada, Oleada);
            PlayerPrefs.Save();
        }
        int indice = Minijuegos.Actual;
        int puntos = Minijuegos.Puntos;
        Minijuegos.Fallo(out bool record);   // Guarda el récord de puntos y sale del modo.
        Time.timeScale = 0f;
        menu.Fin(Oleada, Muertos, JefesVencidos, OroGanado, puntos, record || recordOleada,
                 () => { Time.timeScale = 1f; Minijuegos.Empezar(indice); },
                 () => { Time.timeScale = 1f; SceneManager.LoadScene("00_Menu"); });
    }

    // ------------------------------------------------------------ elegir mejora y cofre

    // Las que se pueden ofrecer: no al máximo y con su requisito cumplido.
    private List<Mejora> Posibles(bool habilidades)
    {
        List<Mejora> lista = new List<Mejora>();
        foreach (Mejora m in Catalogo)
        {
            if (m.habilidad != habilidades) continue;
            if (Nivel(m.clave) >= NivelMaximo) continue;
            if (m.requiere != null && Nivel(m.requiere) == 0) continue;
            lista.Add(m);
        }
        return lista;
    }

    // Tres al azar (las raras salen menos; con Suerte, algo más).
    private List<Mejora> Sortear(List<Mejora> posibles, int cuantas)
    {
        List<Mejora> elegidas = new List<Mejora>();
        List<Mejora> resto = new List<Mejora>(posibles);
        float pesoRara = 0.5f + 0.12f * Nivel("Suerte");
        while (elegidas.Count < cuantas && resto.Count > 0)
        {
            float total = 0f;
            foreach (Mejora m in resto) total += m.rara ? pesoRara : 1f;
            float r = Random.value * total;
            foreach (Mejora m in resto)
            {
                r -= m.rara ? pesoRara : 1f;
                if (r <= 0f)
                {
                    elegidas.Add(m);
                    resto.Remove(m);
                    break;
                }
            }
        }
        return elegidas;
    }

    private IEnumerator ElegirMejora(bool cofre)
    {
        List<Mejora> posibles = Posibles(cofre);
        if (cofre && posibles.Count == 0)
        {
            posibles = Posibles(false);   // Ya las tienes todas al máximo: una mejora normal.
            cofre = false;
        }
        if (posibles.Count == 0)
        {
            yield break;   // No queda nada que mejorar.
        }
        reino.Jugador.Controlable = false;
        Time.timeScale = 0f;
        int coste = 25;
        bool hecho = false;
        System.Action<List<Mejora>> abrir = null;
        abrir = ofertas =>
        {
            menu.Elegir(ofertas, cofre, coste,
                elegida =>
                {
                    Subir(elegida);
                    hecho = true;
                },
                () =>
                {
                    // Cambiar las tres por otras (cuesta oro, y cada vez más).
                    if (Progreso.Monedas < coste) return;
                    Progreso.SumarMonedas(-coste);
                    reino.EscribirContador();
                    coste *= 2;
                    abrir(Sortear(posibles, 3));
                });
        };
        abrir(Sortear(posibles, 3));
        while (!hecho)
        {
            yield return null;
        }
        Time.timeScale = 1f;
        reino.Jugador.Controlable = true;
        menu.Dibujar();
    }

    private void Subir(Mejora m)
    {
        niveles[m.clave] = Mathf.Min(NivelMaximo, Nivel(m.clave) + 1);
        if (m.clave == "Corazon")
        {
            VidasMax++;
            Vidas = Mathf.Min(VidasMax, Vidas + 1);
        }
        if (m.clave == "EspadaGiratoria")
        {
            PrepararEspadas();
        }
        Sonido.Efecto("PowerUp");
    }

    // El cofre aparece donde cayó el jefe; al tocarlo se abre.
    private IEnumerator Cofre()
    {
        Vector2 p = Dentro(posJefe);
        SpriteRenderer c = Piezas.Crear(Dibujo("Cofre_0"), Color.white, Reino.Orden(p.y), reino.Raiz, "Cofre");
        c.transform.position = Piezas.Ajustar(p + new Vector2(0f, 9f), new Vector2(20f, 18f));
        reino.Trocitos(p + new Vector2(0f, 10f), ColoresNivel[5], 12);
        while (Vector2.Distance(reino.Jugador.Posicion, p) > 18f && !Terminada)
        {
            yield return null;
        }
        c.sprite = Dibujo("Cofre_1");
        reino.Trocitos(p + new Vector2(0f, 14f), ColoresNivel[5], 16);
        Sonido.Efecto("Legendaria");
        yield return new WaitForSeconds(0.5f);
        yield return ElegirMejora(true);
        Destroy(c.gameObject);
    }

    // ------------------------------------------------------------ cada fotograma

    private void Update()
    {
        float dt = Time.deltaTime;
        if (Terminada || dt <= 0f)
        {
            return;
        }
        Vector2 yo = reino.Jugador.Posicion;

        // El reloj (enemigos lentos).
        if (lentoQueda > 0f)
        {
            lentoQueda -= dt;
            EnemigoReino.Lento = lentoQueda > 0f ? 0.4f : 1f;
        }
        if (escudoCarga > 0f) escudoCarga -= dt;
        if (imanQueda > 0f) imanQueda -= dt;

        // El imán: el oro cercano (o todo, con el objeto) viene hacia ti.
        float radioIman = imanQueda > 0f ? 999f : (Nivel("Iman") > 0 ? 30f + 25f * Nivel("Iman") : 0f);
        if (radioIman > 0f)
        {
            foreach (MonedaReino m in reino.Monedas)
            {
                if (m == null) continue;
                Vector2 d = yo - m.Posicion;
                if (d.magnitude < radioIman && d.magnitude > 1f)
                {
                    m.Mover(m.Posicion + d.normalized * Mathf.Min(d.magnitude, 170f * dt));
                }
            }
        }

        // Objetos del suelo: se cogen al pasar por encima y desaparecen solos.
        for (int i = objetos.Count - 1; i >= 0; i--)
        {
            Objeto o = objetos[i];
            o.vida -= dt;
            float salto = Mathf.Abs(Mathf.Sin(o.vida * 4f)) * 2f;
            o.dibujo.transform.position = Piezas.Ajustar(o.pos + new Vector2(0f, 8f + Mathf.Round(salto)), new Vector2(16f, 16f));
            o.dibujo.enabled = o.vida > 3f || (int)(o.vida * 8f) % 2 == 0;
            if (Vector2.Distance(yo, o.pos) < 13f)
            {
                Coger(o);
                Destroy(o.dibujo.gameObject);
                objetos.RemoveAt(i);
            }
            else if (o.vida <= 0f)
            {
                Destroy(o.dibujo.gameObject);
                objetos.RemoveAt(i);
            }
        }

        if (reino.Jugando)
        {
            Habilidades(dt, yo);
        }
        MoverProyectiles(dt);
        DibujarAuraGolem();
    }

    private void Coger(Objeto o)
    {
        Vector2 yo = reino.Jugador.Posicion;
        switch (o.clave)
        {
            case "Corazon":
                Vidas = Mathf.Min(VidasMax, Vidas + 1);
                Sonido.Efecto("PowerUp");
                break;
            case "Iman":
                imanQueda = 4f;
                Sonido.Efecto("PowerUp");
                break;
            case "Bomba":
                // Explota a tu alrededor: hace mucho daño a todo lo que hay cerca.
                reino.Golpear(yo + new Vector2(0f, 4f), new Vector2(180f, 120f), reino.NuevoGolpe(), 6 + Oleada / 4);
                for (int k = 0; k < 6; k++)
                {
                    reino.Trocitos(yo + Random.insideUnitCircle * 60f, k % 2 == 0 ? new Color32(255, 200, 80, 255) : new Color32(232, 88, 74, 255), 10);
                }
                reino.Temblar(0.4f);
                Sonido.Efecto("Explosion");
                break;
            case "Reloj":
                lentoQueda = 5f;
                EnemigoReino.Lento = 0.4f;
                Sonido.Efecto("PowerUp", 1f, 0.8f);
                break;
            case "Gema":
                gemas++;
                StartCoroutine(reino.TextoFlotante(Idioma.T("¡Mejora extra!"), yo + new Vector2(0f, 18f)));
                Sonido.Efecto("Legendaria");
                break;
        }
        reino.Trocitos(o.pos + new Vector2(0f, 8f), Color.white, 6);
        menu.Dibujar();
    }

    // ------------------------------------------------------------ habilidades

    private void Habilidades(float dt, Vector2 yo)
    {
        Vector2 centro = yo + new Vector2(0f, 5f);

        // Arco: flechas al enemigo más cercano.
        if (Nivel("Arco") > 0)
        {
            arco -= dt;
            if (arco <= 0f && Objetivo(centro, 200f, out Vector2 diana))
            {
                arco = EsperaArco;
                int n = Nivel("Arco") >= 5 ? 3 : (Nivel("Arco") >= 3 ? 2 : 1);
                Vector2 dir = (diana - centro).normalized;
                for (int i = 0; i < n; i++)
                {
                    float a = (i - (n - 1) / 2f) * 0.18f;
                    Vector2 d = new Vector2(dir.x * Mathf.Cos(a) - dir.y * Mathf.Sin(a), dir.x * Mathf.Sin(a) + dir.y * Mathf.Cos(a));
                    Lanzar("Flecha", centro, d * 260f, new Vector2(8f, 8f), 1.2f, 1 + Nivel("Arco") / 2, false);
                }
                Sonido.Efecto("Disparo", 0.5f, 1.5f);
            }
        }

        // Rayo: cae encima de un enemigo al azar y daña la zona.
        if (Nivel("Rayo") > 0)
        {
            rayo -= dt;
            if (rayo <= 0f && ObjetivoAlAzar(out Vector2 sitio))
            {
                rayo = EsperaRayo;
                float radio = 22f + 4f * Nivel("Rayo");
                reino.Golpear(sitio, new Vector2(radio * 2f, radio * 1.4f), reino.NuevoGolpe(), 2 + Nivel("Rayo"));
                StartCoroutine(DibujarRayo(sitio));
                reino.Trocitos(sitio, new Color32(255, 233, 168, 255), 10);
                reino.Temblar(0.1f);
                Sonido.Efecto("Chispazo", 0.7f);
            }
        }

        // Espada giratoria: da vueltas a tu alrededor golpeando.
        if (espadas.Count > 0)
        {
            giroEspadas += dt * (3f + 0.3f * Nivel("EspadaGiratoria"));
            cambioGolpeEspadas -= dt;
            if (cambioGolpeEspadas <= 0f)
            {
                cambioGolpeEspadas = 0.45f;   // Cada espada vuelve a poder dar al mismo enemigo.
                for (int i = 0; i < golpeEspada.Count; i++) golpeEspada[i] = reino.NuevoGolpe();
            }
            for (int i = 0; i < espadas.Count; i++)
            {
                float a = giroEspadas + i * Mathf.PI * 2f / espadas.Count;
                Vector2 p = centro + new Vector2(Mathf.Cos(a) * 30f, Mathf.Sin(a) * 22f);
                espadas[i].transform.position = Piezas.Ajustar(p, new Vector2(16f, 16f));
                espadas[i].transform.rotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 45f);
                espadas[i].sortingOrder = Reino.Orden(p.y - 5f);
                reino.Golpear(p, new Vector2(14f, 14f), golpeEspada[i], 1 + Nivel("EspadaGiratoria") / 2);
            }
        }
    }

    private void PrepararEspadas()
    {
        int n = 1 + (Nivel("EspadaGiratoria") - 1) / 2;   // 1, 1, 2, 2, 3
        while (espadas.Count < n)
        {
            espadas.Add(Piezas.Crear(Dibujo("EspadaGira"), Color.white, 0, reino.Raiz, "EspadaGiratoria"));
            golpeEspada.Add(reino.NuevoGolpe());
        }
    }

    // Lo llama el cubo al pegar un tajo: con Onda, sale una onda hacia delante.
    public void TajoLanzado(Vector2 centro, Vector2 mira)
    {
        if (Nivel("Onda") <= 0) return;
        float alcance = 120f + 25f * Nivel("Onda");
        Proyectil p = Lanzar("Onda", centro + mira * 10f, mira * 220f, new Vector2(16f, 20f), alcance / 220f, 1 + Nivel("Onda") / 2, true);
        p.dibujo.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(mira.y, mira.x) * Mathf.Rad2Deg);
    }

    private Proyectil Lanzar(string dibujo, Vector2 desde, Vector2 vel, Vector2 tam, float vida, int dano, bool atraviesa)
    {
        Proyectil p = new Proyectil
        {
            pos = desde, vel = vel, tam = tam, vida = vida, dano = dano, atraviesa = atraviesa,
            golpe = reino.NuevoGolpe(),
        };
        p.dibujo = Piezas.Crear(Dibujo(dibujo), Color.white, 385, reino.Raiz, dibujo);
        if (!atraviesa)
        {
            p.dibujo.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg);
        }
        proyectiles.Add(p);
        return p;
    }

    private void MoverProyectiles(float dt)
    {
        for (int i = proyectiles.Count - 1; i >= 0; i--)
        {
            Proyectil p = proyectiles[i];
            p.pos += p.vel * dt;
            p.vida -= dt;
            p.dibujo.transform.position = Piezas.Ajustar(p.pos, p.dibujo.sprite.rect.size);
            bool toca = Toca(p.pos, p.tam);
            if (toca)
            {
                reino.Golpear(p.pos, p.tam, p.golpe, p.dano);
            }
            if (p.vida <= 0f || (toca && !p.atraviesa) || reino.Choca(p.pos, new Vector2(2f, 2f)))
            {
                Destroy(p.dibujo.gameObject);
                proyectiles.RemoveAt(i);
            }
        }
    }

    // ¿Hay algún enemigo (o el jefe) en esa caja?
    private bool Toca(Vector2 centro, Vector2 tam)
    {
        foreach (EnemigoReino e in reino.Enemigos)
        {
            if (e != null && Piezas.Choca(centro, tam, e.Posicion + new Vector2(0f, 4f), e.Tam + new Vector2(0f, 8f))) return true;
        }
        if (golem != null && Piezas.Choca(centro, tam, golem.Posicion + new Vector2(0f, 28f), new Vector2(64f, 56f))) return true;
        if (reino.JefeOleada != null && Piezas.Choca(centro, tam, reino.JefeOleada.Posicion + new Vector2(0f, 30f), new Vector2(60f, 60f))) return true;
        return false;
    }

    // El enemigo más cercano (o el jefe) a menos de "alcance".
    private bool Objetivo(Vector2 desde, float alcance, out Vector2 diana)
    {
        diana = Vector2.zero;
        float mejor = alcance;
        bool hay = false;
        foreach (EnemigoReino e in reino.Enemigos)
        {
            if (e == null) continue;
            float d = Vector2.Distance(desde, e.Posicion);
            if (d < mejor) { mejor = d; diana = e.Posicion + new Vector2(0f, 4f); hay = true; }
        }
        Vector2 j;
        if (JefeVivo(out j) && Vector2.Distance(desde, j) < mejor)
        {
            diana = j;
            hay = true;
        }
        return hay;
    }

    private bool ObjetivoAlAzar(out Vector2 sitio)
    {
        sitio = Vector2.zero;
        if (JefeVivo(out Vector2 j) && (reino.Enemigos.Count == 0 || Random.value < 0.4f))
        {
            sitio = j;
            return true;
        }
        if (reino.Enemigos.Count == 0) return false;
        EnemigoReino e = reino.Enemigos[Random.Range(0, reino.Enemigos.Count)];
        if (e == null) return false;
        sitio = e.Posicion + new Vector2(0f, 4f);
        return true;
    }

    private bool JefeVivo(out Vector2 centro)
    {
        if (golem != null) { centro = golem.Posicion + new Vector2(0f, 28f); return true; }
        if (reino.JefeOleada != null) { centro = reino.JefeOleada.Posicion + new Vector2(0f, 30f); return true; }
        centro = Vector2.zero;
        return false;
    }

    private IEnumerator DibujarRayo(Vector2 sitio)
    {
        SpriteRenderer r = Piezas.Crear(Dibujo("Rayo"), Color.white, 395, reino.Raiz, "Rayo");
        r.transform.position = Piezas.Ajustar(sitio + new Vector2(0f, 35f), new Vector2(14f, 70f));
        yield return new WaitForSeconds(0.15f);
        Destroy(r.gameObject);
    }

    private void DibujarAuraGolem()
    {
        if (golem == null || auraGolem.Count == 0) return;
        int n = auraGolem.Count;
        float t = Time.time;
        for (int i = 0; i < n; i++)
        {
            int anillo = i % Mathf.Max(1, nivelGolem);
            float a = t * 0.8f * (anillo % 2 == 0 ? 1f : -1f) + i * Mathf.PI * 2f / n * Mathf.Max(1, nivelGolem);
            Vector2 p = golem.Posicion + new Vector2(0f, 36f) + new Vector2(Mathf.Cos(a) * (58f + anillo * 3f), Mathf.Sin(a) * (46f + anillo * 3f));
            Piezas.Rectangulo(auraGolem[i], new Vector2(Mathf.Round(p.x), Mathf.Round(p.y)), new Vector2(2f, 2f));
            Color c = ColoresNivel[nivelGolem];
            c.a = 0.5f + 0.5f * Mathf.Abs(Mathf.Sin(t * 3f + i));
            auraGolem[i].color = c;
        }
    }
}
