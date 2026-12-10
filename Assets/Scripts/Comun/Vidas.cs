using UnityEngine;                     // Lo básico de Unity
using UnityEngine.SceneManagement;     // Para saber qué escena se carga

// Las cuatro dificultades del juego. Se elige una al empezar partida.
public enum Dificultad { Facil, Medio, Dificil, Infierno }

// Las vidas del jugador. Son de todo el juego (no de cada mundo): las que
// pierdes en Rebote siguen perdidas en Muro.
//
// Cada vida aguanta unos cuantos golpes. Cuando te dan (te marcan, pierdes
// la bola, te pillan, te caes...) se gasta un golpe; al gastarlos todos,
// pierdes una vida y vuelves a tener los golpes llenos.
//
//                  Vidas   Golpes por vida   En los retos del jefe
//   Fácil            5            5                   2
//   Medio            3            3                   2
//   Difícil          1            1                   1
//   Infierno         1            1                   1
//   (En Rebote cada vida es un set: el rival te tiene que hacer 10 puntos.
//    El reto de Enjambre aguanta 5 / 3 / 1, como un mundo normal.)
//
// Sin vidas:
//   - Fácil y medio: te pregunta si sigues desde el principio del minijuego
//     o empiezas el juego de 0. En el jefe, "el principio" es la fase en la
//     que ibas (fácil) o la fase 1 (medio).
//   - Difícil e infierno: vuelves al menú principal y la partida se borra.
//
// En los retos del jefe, cada golpe te hace repetir el reto.
//
// Cada mundo solo tiene que llamar a Vidas.Perder() cuando te dan. Todo lo
// demás se decide aquí. "static": no hay que buscar ningún objeto para usarlo.

public static class Vidas
{
    // Rebote es el mundo 0 y el jefe el 6 (como en Progreso).
    private const int MundoRebote = 0;
    private const int MundoJefe = 6;
    private const string ClaveDificultad = "Dificultad";
    private const string ClaveVidas = "Vidas";
    private const string EscenaInicio = "00_Intro";
    private const string EscenaMenu = "00_Menu";

    // La dificultad de la partida. Se guarda en el ordenador del jugador
    // para que "Continuar" siga con la misma.
    public static Dificultad Modo
    {
        get { return (Dificultad)PlayerPrefs.GetInt(ClaveDificultad, (int)Dificultad.Medio); }
        set
        {
            PlayerPrefs.SetInt(ClaveDificultad, (int)value);
            PlayerPrefs.Save();
        }
    }

    // Las vidas con las que se empieza.
    public static int Maximas
    {
        get
        {
            switch (Modo)
            {
                case Dificultad.Facil: return 5;
                case Dificultad.Medio: return 3;
                default: return 1;
            }
        }
    }

    // Las vidas que te quedan. También se guardan, para "Continuar".
    public static int Quedan
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt(ClaveVidas, Maximas), 0, Maximas); }
        private set
        {
            PlayerPrefs.SetInt(ClaveVidas, value);
            PlayerPrefs.Save();
        }
    }

    // Cuántos golpes aguanta cada vida aquí.
    public static int GolpesPorVida
    {
        get
        {
            // Los retos son cortos: 2 golpes (1 en difícil). Menos el de
            // Enjambre (el 3), que es largo y difícil: como un mundo normal.
            // Infierno: no-hit. Cualquier golpe (o un solo punto en el Pong) te echa.
            if (Modo == Dificultad.Infierno)
            {
                return 1;
            }
            if (Reto.Mundo != 0 && Reto.Mundo != 3)
            {
                return Modo == Dificultad.Facil || Modo == Dificultad.Medio ? 2 : 1;
            }
            if (mundo == MundoRebote)
            {
                return 1;   // En Rebote el golpe es el set entero (10 puntos).
            }
            return Maximas;   // 5, 3 o 1: los mismos números que las vidas.
        }
    }

    // Los golpes que le quedan a la vida que estás gastando.
    public static int Golpes { get; private set; }

    // ¿Estamos en un mundo con vidas? (En el menú, la intro o el final, no.)
    public static bool EnJuego
    {
        get { return mundo >= 0; }
    }

    // Mientras sale un aviso (o la pregunta) y se carga otra escena, nada
    // más cuenta: ni golpes, ni la pausa.
    public static bool Reiniciando { get; private set; }

    // Avisa cada vez que cambian las vidas o los golpes, para redibujarlos.
    // "event": otros scripts se apuntan con += y se borran con -=.
    public static event System.Action Cambio;

    // El jefe en fácil no recarga la escena: repite la fase él mismo. Se
    // apunta aquí al empezar y se borra al terminar.
    public static System.Action ReintentoLocal;

    private static int mundo = -1;          // El mundo en el que estás (los retos cuentan como el jefe).
    private static bool mantenerGolpes;     // Al recargar un reto, los golpes siguen como estaban.

    // Vidas y golpes llenos. Se llama al empezar partida y al seguir
    // después de quedarte sin vidas.
    public static void Llenar()
    {
        Quedan = Maximas;
        Golpes = GolpesPorVida;
        Avisar();
    }

    // Un regalo: una vida más (sin pasarte de las máximas). Si ya las tienes
    // todas, al menos te llena los golpes.
    public static void Ganar()
    {
        if (Quedan < Maximas)
        {
            Quedan = Quedan + 1;
        }
        Golpes = GolpesPorVida;
        Avisar();
    }

    // ------------------------------------------------------------------
    // Al cargar cada escena
    // ------------------------------------------------------------------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Enganchar()
    {
        SceneManager.sceneLoaded += AlCargar;
    }

    private static void AlCargar(Scene escena, LoadSceneMode modo)
    {
        Reiniciando = false;
        int nuevo = Progreso.MundoDe(escena.name);
        // Los retos usan las escenas de los otros mundos, pero estás en el jefe.
        mundo = nuevo >= 0 && Reto.Mundo != 0 ? MundoJefe : nuevo;

        // En cada minijuego empiezas con los golpes llenos (salvo al repetir un reto).
        if (!mantenerGolpes)
        {
            Golpes = GolpesPorVida;
        }
        mantenerGolpes = false;
        Avisar();
    }

    private static void Avisar()
    {
        if (Cambio != null)
        {
            Cambio();
        }
    }

    // ------------------------------------------------------------------
    // Perder
    // ------------------------------------------------------------------

    // Lo llama cada mundo cuando te dan.
    public static void Perder()
    {
        if (Reiniciando || mundo < 0)
        {
            return;
        }

        // Modo minijuegos: al primer fallo se acaba. Récord y vuelta al menú.
        if (Minijuegos.Activo)
        {
            string resultado = Minijuegos.Fallo(out bool record);
            Sonido.Parar();
            Sonido.Efecto("GameOver");
            Reiniciar(record ? "> ¡NUEVO RÉCORD!_" : "> ¡FALLO!_", resultado, EscenaMenu);
            return;
        }

        Golpes--;
        bool vidaPerdida = Golpes <= 0;
        if (vidaPerdida)
        {
            Quedan = Quedan - 1;
            Golpes = GolpesPorVida;
        }
        Avisar();

        // El sonido: un golpe, o la bajada triste si se ha ido una vida entera
        // (sin vidas suena el "game over", en SinVidas).
        if (!(vidaPerdida && Quedan <= 0))
        {
            Sonido.Efecto(vidaPerdida ? "PerderVida" : "Golpe");
        }

        if (vidaPerdida && Quedan <= 0)
        {
            SinVidas();
            return;
        }

        // En un reto, cada golpe te lo hace repetir. En el de Enjambre (largo)
        // sigues jugando, como en un mundo normal, hasta perder la vida.
        if (Reto.Mundo != 0 && (vidaPerdida || Reto.Mundo != 3))
        {
            mantenerGolpes = true;
            Reiniciar("> ¡FALLO!_", vidaPerdida ? "Pierdes una vida. Otra vez." : "Otra vez.", Reto.Escenas[Reto.Mundo]);
        }
    }

    // Las frases del infierno, por mundo (0 = Pong ... 6 = jefe). Sale una al
    // azar de las de tu mundo: cuanto más lejos llegas, más te pican.
    private static readonly string[][] FrasesInfierno =
    {
        new[] { "Te falta mucho...", "Ni el calentamiento...", "¿Era tu primera vez con una pala?" },
        new[] { "Te falta mucho...", "Ladrillo a ladrillo se llega lejos." },
        new[] { "Buen intento, sigue así.", "Los bichos te mandan saludos." },
        new[] { "Tan cerca de la gloria...", "Perdido en el laberinto." },
        new[] { "Tan cerca de la gloria...", "Un salto de más..." },
        new[] { "Tan cerca de la gloria...", "El pingüino confiaba en ti." },
        new[] { "¿Miedo al éxito?", "Se te escapó por un pelo." },
    };

    private static string FraseInfierno()
    {
        string[] lista = FrasesInfierno[Mathf.Clamp(mundo, 0, FrasesInfierno.Length - 1)];
        return lista[Random.Range(0, lista.Length)];
    }

    private static void SinVidas()
    {
        Sonido.Parar();
        Sonido.Efecto("GameOver");
        // Infierno: un mensaje según lo lejos que has llegado, el oro de esta
        // pantalla y "Continuar" al menú. La partida se borra.
        if (Modo == Dificultad.Infierno)
        {
            Reiniciando = true;
            int ganado = Progreso.Monedas - Progreso.MonedasAlEntrar;
            Reto.Olvidar();
            Progreso.BorrarPartida();
            Quedan = Maximas;
            if (AvisoVidas.Actual != null)
            {
                AvisoVidas.Actual.Final("> FUERA_", FraseInfierno(), Idioma.T("Oro ganado aquí:") + " " + ganado + " gold",
                                        "Continuar", () => Cargar(EscenaMenu));
            }
            else
            {
                Cargar(EscenaMenu);
            }
            return;
        }

        // Difícil: se acabó la partida.
        if (Modo == Dificultad.Dificil)
        {
            Reto.Olvidar();
            Progreso.BorrarPartida();
            Quedan = Maximas;
            Reiniciar("> SIN VIDAS_", "Vuelves al menú principal.", EscenaMenu);
            return;
        }

        // Fácil y medio: tú eliges.
        Reiniciando = true;
        string seguir = "Inicio del minijuego";
        if (mundo == MundoJefe)
        {
            seguir = Modo == Dificultad.Facil ? "Repetir esta fase" : "Volver a la fase 1";
        }
        if (AvisoVidas.Actual != null)
        {
            AvisoVidas.Actual.Preguntar("> SIN VIDAS_", "¿Desde dónde sigues?", seguir, DesdeElMinijuego, "Empezar de 0", DesdeCero);
        }
        else
        {
            DesdeElMinijuego();
        }
    }

    // Sigues desde el principio del minijuego en el que estabas.
    private static void DesdeElMinijuego()
    {
        Llenar();
        if (mundo != MundoJefe)
        {
            Cargar(Progreso.EscenaDe(mundo));
            return;
        }

        if (Modo == Dificultad.Facil)
        {
            if (Reto.Mundo == 0 && ReintentoLocal != null)
            {
                // Peleando con el caballo: la fase se repite aquí mismo.
                Reiniciando = false;
                ReintentoLocal();
                return;
            }
            // En un reto: vuelves con el caballo a repetir esa fase.
            Reto.FasesHechas = Mathf.Max(0, Reto.FasesHechas - 1);
            Reto.Fallado = true;
        }
        else
        {
            Reto.FasesHechas = 0;
            Reto.Fallado = false;
        }
        Reto.Mundo = 0;
        Cargar("08_Jefe");
    }

    // Empiezas el juego entero otra vez (con la misma dificultad).
    private static void DesdeCero()
    {
        Reto.Olvidar();
        Progreso.BorrarPartida();
        Llenar();
        Cargar(EscenaInicio);
    }

    // Enseña un aviso un momento y carga la escena. Si no hay quien enseñe
    // el aviso (no debería pasar), la carga directamente.
    private static void Reiniciar(string titulo, string texto, string escena)
    {
        Reiniciando = true;
        if (AvisoVidas.Actual != null)
        {
            AvisoVidas.Actual.Mostrar(titulo, texto, escena);
        }
        else
        {
            Cargar(escena);
        }
    }

    private static void Cargar(string escena)
    {
        Reiniciando = true;   // Hasta que la escena nueva esté cargada.
        Time.timeScale = 1f;
        SceneManager.LoadScene(escena);
    }
}
