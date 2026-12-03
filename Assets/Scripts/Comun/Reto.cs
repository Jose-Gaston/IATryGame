using UnityEngine.SceneManagement;  // SceneManager, para cambiar de escena

// La pelea final va y viene entre la escena del jefe y los mundos de antes.
// Cada vez que le das al caballo, el virus te mete en un mundo anterior
// "infectado" (un mini reto) y al superarlo vuelves a la pelea.
//
// Estas variables son "static": no pertenecen a ningún objeto, así que
// siguen ahí aunque Unity borre la escena al cambiar de mundo. Así la
// escena del jefe sabe por qué fase vas cuando vuelves, y cada mundo sabe
// si lo estás jugando normal o como reto.

public static class Reto
{
    // Cuántas fases del jefe llevas superadas (de 0 a 6).
    public static int FasesHechas = 0;

    // El mundo del reto que estás jugando ahora: 0 = ninguno (juegas normal),
    // 1 = Rebote, 2 = Muro, 3 = Enjambre, 4 = Laberinto, 5 = Salto, 6 = Reino.
    public static int Mundo = 0;

    // ¿Ya se ha visto la presentación del jefe? Si vuelves a la fase 1 tras
    // quedarte sin vidas, no se repite.
    public static bool Presentado = false;

    // ¿Vuelves al jefe porque has fallado un reto? (Medio y difícil.) El
    // jefe lo usa para decir otra cosa en vez de felicitarte.
    public static bool Fallado = false;

    // El nombre de la escena de cada mundo. El hueco 0 no se usa.
    public static readonly string[] Escenas =
    {
        "", "01_Rebote", "02_Muro", "03_Enjambre", "04_Laberinto", "05_Salto", "07_Reino",
    };

    // ¿Estás jugando el reto de este mundo? Lo pregunta cada mundo para
    // saber si tiene que cambiar sus reglas.
    public static bool En(int mundo)
    {
        return Mundo == mundo;
    }

    // Te mete en el reto de un mundo.
    public static void Ir(int mundo)
    {
        Mundo = mundo;
        SceneManager.LoadScene(Escenas[mundo]);
    }

    // Has superado el reto: vuelves a la pelea. Si hay efecto de bug en la
    // escena, primero hace un fallo verde y luego cambia; si no, cambia ya.
    public static void Ganar()
    {
        if (RetoBug.Actual != null)
        {
            RetoBug.Actual.Salir();
            return;
        }
        Mundo = 0;
        SceneManager.LoadScene("08_Jefe");
    }

    // Lo deja todo como al empezar el juego (los atajos de prueba lo usan).
    public static void Olvidar()
    {
        FasesHechas = 0;
        Mundo = 0;
        Presentado = false;
        Fallado = false;
    }
}
