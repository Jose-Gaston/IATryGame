using UnityEngine;                     // Lo básico de Unity
using UnityEngine.SceneManagement;     // SceneManager, para saber qué escena se carga

// Recuerda por dónde va el jugador, aunque cierre el juego. Guarda dos cosas:
//   - El mundo MÁS AVANZADO que ha visto nunca. El menú lo usa para no
//     destripar nada: en los controles solo enseña el dibujo de esos mundos.
//   - El mundo de la PARTIDA ACTUAL. Con él, "Continuar" te lleva a ese
//     mundo. Se borra al empezar una partida nueva y al acabar el juego.
//
// No hace falta ponerlo en ninguna escena: se engancha solo al arrancar y
// apunta cada mundo en cuanto se carga su escena.

public static class Progreso
{
    // Los mundos en el orden del juego. El número de cada uno es su
    // posición en la lista (Rebote es el 0, Muro el 1...). El primer nombre
    // es la escena por la que se empieza ese mundo; Salto2 es la segunda
    // parte de Salto y cuenta como el mismo mundo.
    private static readonly string[][] Mundos =
    {
        new[] { "01_Rebote" },
        new[] { "02_Muro" },
        new[] { "03_Enjambre" },
        new[] { "04_Laberinto" },
        new[] { "05_Salto", "06_Salto2" },
        new[] { "07_Reino" },
        new[] { "08_Jefe" },
    };

    // Cómo se llama cada mundo para el jugador (en el menú y en la pausa).
    public static readonly string[] Nombres =
    {
        // Cada juego tiene su nombre, el mismo en todos los idiomas (no se
        // traduce). Son los mismos que en la lista de minijuegos.
        "Ping Pong", "Brickbreak", "Ovni", "Waka", "Jumper", "Quest", "Jefe final",
    };

    // Nombres con los que se guarda en el ordenador del jugador (PlayerPrefs).
    private const string ClaveMaximo = "MundoMaximo";
    private const string ClaveActual = "MundoActual";

    // El mundo más avanzado al que se ha llegado. -1 si aún no ha jugado.
    public static int MundoMaximo
    {
        get { return PlayerPrefs.GetInt(ClaveMaximo, -1); }
    }

    // El mundo de la partida que está a medias. -1 si no hay ninguna.
    public static int MundoActual
    {
        get { return PlayerPrefs.GetInt(ClaveActual, -1); }
    }

    // ¿Ha llegado ya a este mundo (o a uno posterior)?
    public static bool Visto(int mundo)
    {
        return mundo <= MundoMaximo;
    }

    // ¿Qué mundo es esta escena? -1 si no es ninguno (el menú, la intro...).
    public static int MundoDe(string escena)
    {
        for (int i = 0; i < Mundos.Length; i++)
        {
            // Array.IndexOf busca el nombre en la lista; da -1 si no está.
            if (System.Array.IndexOf(Mundos[i], escena) >= 0)
            {
                return i;
            }
        }
        return -1;
    }

    // La escena por la que se empieza un mundo.
    public static string EscenaDe(int mundo)
    {
        return Mundos[mundo][0];
    }

    // Partida nueva (o juego terminado): "Continuar" ya no tiene adónde ir.
    // Lo visto se queda: los dibujos de los controles no se vuelven a tapar.
    public static void BorrarPartida()
    {
        PlayerPrefs.DeleteKey(ClaveActual);
        PlayerPrefs.DeleteKey(ClaveMapache);
        PlayerPrefs.Save();
    }

    // ------------------------------------------------------------------
    // Monedas
    // ------------------------------------------------------------------

    // Las monedas no se pierden nunca (ni empezando partida nueva): se van
    // acumulando para gastarlas algún día en la tienda.
    private const string ClaveMonedas = "Monedas";

    public static int Monedas
    {
        get { return PlayerPrefs.GetInt(ClaveMonedas, 0); }
    }

    // Avisa cada vez que cambian las monedas, para redibujar los contadores.
    public static event System.Action CambioMonedas;

    public static void SumarMoneda()
    {
        Ganar(1);
    }

    // Lo que se gana jugando se multiplica según la dificultad: fácil x0,5,
    // medio x1, difícil x2, infierno x3. Las compras y devoluciones de la
    // tienda NO pasan por aquí (usan SumarMonedas directamente).
    public static float Multiplicador
    {
        get
        {
            switch (Vidas.Modo)
            {
                case Dificultad.Facil: return 0.5f;
                case Dificultad.Dificil: return 2f;
                case Dificultad.Infierno: return 3f;
                default: return 1f;
            }
        }
    }

    // En fácil, 1 moneda x 0,5 = media moneda. Las "medias" se guardan aquí
    // y, en cuanto juntan una entera, se suma.
    private static float sobrante;

    // Suma lo ganado jugando, ya multiplicado. Devuelve cuánto se ha sumado
    // de verdad (para los textos "+N gold").
    public static int Ganar(int cuantas)
    {
        sobrante += cuantas * Multiplicador;
        int enteras = Mathf.FloorToInt(sobrante);   // La parte entera.
        sobrante -= enteras;
        if (enteras > 0)
        {
            SumarMonedas(enteras);
        }
        return enteras;
    }

    // Suma (o resta, con un número negativo) varias monedas de golpe. Se
    // guardan en el momento: aunque mueras o salgas al menú, no se pierden.
    // PlayerPrefs las guarda en el ordenador del jugador (en la versión web,
    // en el almacenamiento del navegador), así que siguen ahí al volver a jugar.
    public static void SumarMonedas(int cuantas)
    {
        PlayerPrefs.SetInt(ClaveMonedas, Mathf.Max(0, Monedas + cuantas));
        PlayerPrefs.Save();
        if (CambioMonedas != null)
        {
            CambioMonedas();
        }
    }

    // ¿Se ganan monedas aquí? Ahora sí en todas partes, también en el jefe y
    // en sus retos. Se deja la propiedad por si algún día hay sitios sin ellas.
    public static bool DaMonedas
    {
        get { return true; }
    }

    // ¿Ya te ha dado el mapache de Salto su regalo en esta partida? Así no
    // se puede volver a por más vidas una y otra vez.
    private const string ClaveMapache = "Mapache";

    public static bool MapacheVisto
    {
        get { return PlayerPrefs.GetInt(ClaveMapache, 0) == 1; }
        set
        {
            PlayerPrefs.SetInt(ClaveMapache, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    // Unity llama a esto solo al arrancar el juego, antes de la primera escena.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Enganchar()
    {
        // "+=" añade nuestra función a la lista de las que Unity avisa
        // cada vez que termina de cargar una escena.
        SceneManager.sceneLoaded += AlCargar;
    }

    // Las monedas que tenías al entrar en esta escena (para el "oro ganado
    // aquí" del infierno).
    public static int MonedasAlEntrar { get; private set; }

    private static void AlCargar(Scene escena, LoadSceneMode modo)
    {
        MonedasAlEntrar = Monedas;
        int mundo = MundoDe(escena.name);
        if (mundo < 0)
        {
            return;
        }
        if (mundo > MundoMaximo)
        {
            PlayerPrefs.SetInt(ClaveMaximo, mundo);
        }
        // En los retos del jefe vuelves a mundos de antes, pero tu partida
        // sigue estando en el jefe: esos viajes no cuentan.
        if (Reto.Mundo == 0 && !Minijuegos.Activo)
        {
            PlayerPrefs.SetInt(ClaveActual, mundo);
        }
        PlayerPrefs.Save();   // En la web, así se guarda ya y no al cerrar.
    }

    // Lo borra todo (para probar el menú como alguien que no ha jugado).
    public static void Olvidar()
    {
        PlayerPrefs.DeleteKey(ClaveMaximo);
        PlayerPrefs.DeleteKey(ClaveActual);
        PlayerPrefs.Save();
    }
}
