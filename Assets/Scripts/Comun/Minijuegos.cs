using UnityEngine;                     // Lo básico de Unity
using UnityEngine.SceneManagement;     // SceneManager, para cargar escenas

// El modo minijuegos: eliges un mundo ya visto desde el menú y lo juegas sin
// fin para ganar monedas. Cada vez que lo "terminas" (el muro sin ladrillos,
// las oleadas de bichos, el laberinto sin puntos...) empieza otra ronda más
// rápida. Al primer fallo se acaba: se guarda el récord y vuelves al menú.
//
// Para añadir un minijuego nuevo basta con:
//   1. Añadir una línea en la lista "Lista" de abajo.
//   2. En su escena, llamar a Minijuegos.Sumar() al ganar puntos y a
//      Minijuegos.Siguiente() cuando se acabe la ronda. Los fallos ya los
//      recoge Vidas.Perder() solo.
//
// Todo es "static" para que siga vivo al cambiar de escena.

public static class Minijuegos
{
    // Un minijuego de la lista del menú.
    public class Juego
    {
        public int mundo;        // Su número en Progreso (0 = Rebote...). Para saber si ya lo has visto.
        public string escena;    // La escena que se carga.
        public string nombre;    // Lo que pone en su casilla.
        public bool listo;       // false = sale como "Pronto" (aún no tiene modo infinito).
    }

    public static readonly Juego[] Lista =
    {
        new Juego { mundo = 0, escena = "01_Rebote",    nombre = "Rebote",    listo = true },
        new Juego { mundo = 1, escena = "02_Muro",      nombre = "Muro",      listo = true },
        new Juego { mundo = 2, escena = "03_Enjambre",  nombre = "Enjambre",  listo = true },
        new Juego { mundo = 3, escena = "04_Laberinto", nombre = "Laberinto", listo = true },
        new Juego { mundo = 4, escena = "05_Salto",     nombre = "Salto",     listo = false },
        new Juego { mundo = 5, escena = "07_Reino",     nombre = "Reino",     listo = false },
    };

    // Cuánto más rápido va todo en cada ronda (un 12 % más cada vez).
    private const float AceleracionPorRonda = 0.12f;

    // ¿Estamos jugando un minijuego (y no la historia)?
    public static bool Activo { get; private set; }

    // El que se está jugando (su posición en Lista).
    public static int Actual { get; private set; }

    // Los puntos de esta partida y la ronda (0 la primera).
    public static int Puntos { get; private set; }
    public static int Ronda { get; private set; }

    // Al volver al menú, que abra directamente la lista de minijuegos.
    public static bool VolverALaLista;

    // Avisa cada vez que cambian los puntos (para el marcador).
    public static event System.Action Cambio;

    // La velocidad del juego en esta ronda: 1 normal, 1,12 la segunda...
    public static float Velocidad => Activo ? 1f + AceleracionPorRonda * Ronda : 1f;

    // En el infierno (en la historia) todo va un 15 % más rápido.
    private const float RapidezInfierno = 1.15f;

    // ¿Está este mundo en modo minijuego? (Lo pregunta cada escena.)
    public static bool En(int mundo)
    {
        return Activo && Lista[Actual].mundo == mundo;
    }

    // El mejor resultado de cada minijuego, guardado para siempre.
    public static int Record(int indice)
    {
        return PlayerPrefs.GetInt("Record_" + Lista[indice].escena, 0);
    }

    // Empieza un minijuego desde el menú.
    public static void Empezar(int indice)
    {
        Activo = true;
        Actual = indice;
        Puntos = 0;
        Ronda = 0;
        Reto.Olvidar();   // Por si acaso: nada de retos del jefe.
        SceneManager.LoadScene(Lista[indice].escena);
    }

    // Puntos ganados (un toque, un ladrillo, un bicho, un punto del laberinto...).
    public static void Sumar(int cuantos = 1)
    {
        if (!Activo)
        {
            return;
        }
        Puntos += cuantos;
        if (Cambio != null)
        {
            Cambio();
        }
    }

    // Se ha acabado la ronda: otra igual, pero más rápida. Los puntos siguen.
    public static void Siguiente()
    {
        if (!Activo)
        {
            return;
        }
        Ronda++;
        SceneManager.LoadScene(Lista[Actual].escena);
    }

    // El primer fallo: se acaba. Guarda el récord y devuelve el texto del aviso.
    // (Vidas lo enseña y luego carga el menú.)
    public static string Fallo(out bool nuevoRecord)
    {
        nuevoRecord = Puntos > Record(Actual);
        if (nuevoRecord)
        {
            PlayerPrefs.SetInt("Record_" + Lista[Actual].escena, Puntos);
            PlayerPrefs.Save();
        }
        string texto = Idioma.T("Puntos:") + " " + Puntos + "   " + Idioma.T("Récord:") + " " + Record(Actual);
        Activo = false;
        VolverALaLista = true;
        Time.timeScale = 1f;
        return texto;
    }

    // Unity llama a esto solo al arrancar el juego: en cada escena que se
    // carga ponemos la velocidad de la ronda.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Enganchar()
    {
        SceneManager.sceneLoaded += (escena, modo) =>
        {
            // Si se sale a otra escena (el menú desde la pausa), se acaba el modo.
            if (Activo && escena.name != Lista[Actual].escena)
            {
                Activo = false;
            }
            bool esMundo = Progreso.MundoDe(escena.name) >= 0;
            bool infierno = !Activo && esMundo && Vidas.Modo == Dificultad.Infierno;
            Time.timeScale = infierno ? RapidezInfierno : Velocidad;
        };
    }
}
