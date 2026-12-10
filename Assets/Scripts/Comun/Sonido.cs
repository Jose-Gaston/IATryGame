using System.Collections.Generic;      // Dictionary
using UnityEngine;                     // Lo básico de Unity
using UnityEngine.SceneManagement;     // Para saber qué escena se carga

// La música y los efectos de sonido de todo el juego.
//
// Se crea solo al arrancar y sigue vivo al cambiar de escena (como la pausa).
// Los sonidos están en Resources/Audio:
//   - Musica/: una canción por mundo, en bucle. Rebote, Muro, Enjambre y
//     Laberinto vienen en 4 capas (Bajo, Bateria, Arpegio, Melodia) que van
//     entrando mientras juegas: la música "nace" de tus toques, ladrillos,
//     disparos o puntos comidos.
//   - Efectos/: los sonidos sueltos (Pala, Moneda, Salto...).
//
// Desde cualquier script:
//     Sonido.Efecto("Moneda");     → suena un efecto.
//     Sonido.Avanzar();            → un toque/ladrillo/disparo/punto más (capas).
//     Sonido.Poner("Jefe_Galope"); → cambia la música.
//     Sonido.Parar();              → la música se apaga poco a poco.
//
// El volumen sale de Opciones (Terminal.ClaveMusica y ClaveEfectos, de 0 a 5).

public class Sonido : MonoBehaviour
{
    // Las capas, en el orden en que entran.
    private static readonly string[] NombresCapas = { "Bajo", "Bateria", "Arpegio", "Melodia" };

    // Cuántos toques (o ladrillos, disparos...) hacen falta para que entre
    // cada capa: el bajo con el primero, la batería con el 4.º...
    private static readonly int[] Umbrales = { 1, 4, 8, 12 };

    // La música de cada escena. Las que llevan "*" van por capas.
    private static readonly Dictionary<string, string> MusicaDeEscena = new Dictionary<string, string>
    {
        { "00_Menu", "Menu" },
        { "00_Intro", "Intro" },
        { "01_Rebote", "*Rebote" },
        { "02_Muro", "*Muro" },
        { "03_Enjambre", "*Enjambre" },
        { "04_Laberinto", "*Laberinto" },
        { "05_Salto", "Salto" },
        { "06_Salto2", "Salto" },
        { "07_Reino", "Reino" },
        { "08_Jefe", "JEFE" },     // Depende de la fase (ver MusicaJefe).
        { "09_Final", "Final" },
    };

    private const float Fundido = 0.8f;       // Segundos que tarda en subir o bajar la música.
    private const float VolumenBase = 0.8f;   // Para dejar un poco de margen a los efectos.

    private static Sonido yo;

    private AudioSource[] capas;              // 0 = música normal; 0-3 = capas.
    private float[] objetivo;                 // El volumen al que va cada capa (0 o 1).
    private float[] actual;                   // El volumen que tiene ahora.
    private AudioSource efectos;
    private readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
    private readonly Dictionary<string, float> ultimaVez = new Dictionary<string, float>();

    private string sonando = "";              // El nombre de la música de ahora.
    private bool porCapas;
    private bool esperando;                   // Por capas: aún no ha llegado el primer toque.
    private int eventos;                      // Toques (o lo que sea) desde que empezó.

    // ------------------------------------------------------------------
    // Lo que usan los demás scripts
    // ------------------------------------------------------------------

    // Suena un efecto. "tono" lo hace más agudo (>1) o más grave (<1).
    public static void Efecto(string nombre, float volumen = 1f, float tono = 1f)
    {
        Sonido s = Yo();
        AudioClip clip = s.Cargar("Efectos/" + nombre);
        if (clip == null)
        {
            return;
        }
        // El mismo efecto dos veces en el mismo instante solo suma ruido.
        if (s.ultimaVez.TryGetValue(nombre, out float antes) && Time.unscaledTime - antes < 0.03f)
        {
            return;
        }
        s.ultimaVez[nombre] = Time.unscaledTime;
        s.efectos.pitch = tono;
        s.efectos.PlayOneShot(clip, volumen * Nivel(Terminal.ClaveEfectos));
    }

    // Un toque, ladrillo, disparo o punto más: si la música va por capas, la
    // primera vez empieza a sonar y luego van entrando las demás.
    public static void Avanzar()
    {
        Sonido s = Yo();
        if (!s.porCapas)
        {
            return;
        }
        if (s.esperando)
        {
            s.esperando = false;
            // Todas a la vez y en el mismo instante exacto, para que vayan a una.
            double cuando = AudioSettings.dspTime + 0.05;
            foreach (AudioSource c in s.capas)
            {
                c.PlayScheduled(cuando);
            }
        }
        s.eventos++;
        for (int i = 0; i < Umbrales.Length; i++)
        {
            if (s.eventos >= Umbrales[i])
            {
                s.objetivo[i] = 1f;
            }
        }
    }

    // Pone una canción en bucle (si ya suena, no la empieza de nuevo).
    public static void Poner(string nombre)
    {
        Yo().Empezar(nombre, false);
    }

    // Apaga la música poco a poco.
    public static void Parar()
    {
        Sonido s = Yo();
        for (int i = 0; i < s.objetivo.Length; i++)
        {
            s.objetivo[i] = 0f;
        }
        s.sonando = "";
        s.esperando = false;
    }

    // La canción del jefe: la épica en las fases 1-3 y el galope en las 4-6.
    // Los retos del jefe usan la misma.
    public static string MusicaJefe => Reto.FasesHechas >= 3 ? "Jefe_Galope" : "Jefe_Epica";

    // ------------------------------------------------------------------
    // Por dentro
    // ------------------------------------------------------------------

    // Unity llama a esto al arrancar el juego: creamos el objeto y nos
    // enganchamos a cada cambio de escena.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Enganchar()
    {
        SceneManager.sceneLoaded += (escena, modo) => Yo().AlCargar(escena.name);
    }

    private static Sonido Yo()
    {
        if (yo == null)
        {
            GameObject g = new GameObject("Sonido");
            DontDestroyOnLoad(g);   // Sigue vivo al cambiar de escena.
            yo = g.AddComponent<Sonido>();
            yo.Preparar();
        }
        return yo;
    }

    private void Preparar()
    {
        capas = new AudioSource[NombresCapas.Length];
        objetivo = new float[capas.Length];
        actual = new float[capas.Length];
        for (int i = 0; i < capas.Length; i++)
        {
            capas[i] = gameObject.AddComponent<AudioSource>();
            capas[i].loop = true;
            capas[i].playOnAwake = false;
            capas[i].volume = 0f;
        }
        efectos = gameObject.AddComponent<AudioSource>();
        efectos.playOnAwake = false;
    }

    // Volumen de Opciones: 0 a 5 rayitas → 0 a 1. Con el silencio puesto, 0.
    private static float Nivel(string clave)
    {
        if (Silencio)
        {
            return 0f;
        }
        return PlayerPrefs.GetInt(clave, 4) / 5f;
    }

    // ------------------------------------------------------------------
    // Silencio: el botón de la nota (arriba a la derecha) y la línea de
    // Opciones. Apaga la música y los efectos sin tocar los volúmenes, y se
    // guarda para la próxima vez que juegues.
    // ------------------------------------------------------------------

    public const string ClaveSilencio = "Silencio";

    // Aviso para quien dibuja la nota (para tacharla o destacharla).
    public static event System.Action CambioSilencio;

    public static bool Silencio
    {
        get { return PlayerPrefs.GetInt(ClaveSilencio, 0) == 1; }
        set
        {
            PlayerPrefs.SetInt(ClaveSilencio, value ? 1 : 0);
            PlayerPrefs.Save();
            CambioSilencio?.Invoke();
        }
    }

    private AudioClip Cargar(string ruta)
    {
        if (!cache.TryGetValue(ruta, out AudioClip clip))
        {
            clip = Resources.Load<AudioClip>("Audio/" + ruta);
            cache[ruta] = clip;   // También si es null: así no se busca otra vez.
        }
        return clip;
    }

    private void AlCargar(string escena)
    {
        // Los retos del jefe se juegan en los mundos, pero con la música del jefe.
        if (Reto.Mundo > 0 && Reto.Mundo < Reto.Escenas.Length && escena == Reto.Escenas[Reto.Mundo])
        {
            Empezar(MusicaJefe, false);
            return;
        }
        if (!MusicaDeEscena.TryGetValue(escena, out string nombre))
        {
            return;   // Escenas de prueba: se deja lo que haya.
        }
        if (nombre == "JEFE")
        {
            nombre = MusicaJefe;
        }
        bool conCapas = nombre.StartsWith("*");
        Empezar(conCapas ? nombre.Substring(1) : nombre, conCapas);
    }

    private void Empezar(string nombre, bool conCapas)
    {
        // Las de una pieza no se reinician si ya suenan (p. ej. de Salto a Salto2).
        // Las de capas sí: cada partida vuelve a nacer del primer toque.
        if (!conCapas && nombre == sonando)
        {
            return;
        }
        foreach (AudioSource c in capas)
        {
            c.Stop();
            c.clip = null;
        }
        for (int i = 0; i < capas.Length; i++)
        {
            objetivo[i] = 0f;
            actual[i] = 0f;
        }
        sonando = nombre;
        porCapas = conCapas;
        eventos = 0;

        if (conCapas)
        {
            // Las 4 capas cargadas y en silencio, esperando el primer toque.
            for (int i = 0; i < capas.Length; i++)
            {
                capas[i].clip = Cargar("Musica/" + nombre + "_" + NombresCapas[i]);
            }
            esperando = true;
        }
        else
        {
            capas[0].clip = Cargar("Musica/" + nombre);
            esperando = false;
            if (capas[0].clip != null)
            {
                capas[0].Play();
                objetivo[0] = 1f;
            }
        }
    }

    private void Update()
    {
        // Cada capa sube o baja poco a poco hasta su objetivo. Con unscaledDeltaTime
        // para que la pausa (timeScale 0) no congele los fundidos.
        float paso = Time.unscaledDeltaTime / Fundido;
        float musica = Nivel(Terminal.ClaveMusica) * VolumenBase;
        for (int i = 0; i < capas.Length; i++)
        {
            actual[i] = Mathf.MoveTowards(actual[i], objetivo[i], paso);
            capas[i].volume = actual[i] * musica;
        }
    }
}
