using UnityEngine;                     // Lo básico de Unity
using UnityEngine.SceneManagement;     // SceneManager, para cambiar de escena

// Atajos para probar: pulsa un número y vas directo a ese mundo.
//   0 = Intro, 1 = Rebote, 2 = Muro, 3 = Enjambre... 8 = Final y 9 = Menú.
//   F1 a F6 = la pelea final en esa fase; F7 = el final del jefe.
// No hace falta ponerlo en ninguna escena: se crea solo al darle a Play.
// Solo funciona en el editor y en las versiones de prueba ("Development
// Build"): en el juego publicado no se crea, así nadie se salta mundos.

public class AtajosPrueba : MonoBehaviour
{
    // El orden de la lista es el número de la tecla.
    private static readonly string[] Escenas =
    {
        "Intro", "Rebote", "Muro", "Enjambre", "Laberinto", "Salto", "Reino", "Jefe", "Final", "Menu",
    };

    // Unity llama a esta función sola al arrancar el juego, antes de cargar
    // la primera escena, gracias a la etiqueta de los corchetes.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Crear()
    {
        // Debug.isDebugBuild es true en el editor y en las versiones de prueba,
        // y false en el juego publicado. Si es false, salimos sin crear nada.
        if (!Debug.isDebugBuild)
        {
            return;
        }

        GameObject atajos = new GameObject("AtajosPrueba");
        atajos.AddComponent<AtajosPrueba>();

        // DontDestroyOnLoad hace que el objeto sobreviva a los cambios de
        // escena. Si no, desaparecería al cargar el siguiente mundo.
        DontDestroyOnLoad(atajos);
    }

    private void Update()
    {
        for (int i = 0; i < Escenas.Length; i++)
        {
            // KeyCode.Alpha0 es la tecla 0 de arriba del teclado, Alpha1 la 1...
            // Sumando i pasamos de una a otra. Keypad0 son las del teclado numérico.
            bool pulsada = Input.GetKeyDown(KeyCode.Alpha0 + i) || Input.GetKeyDown(KeyCode.Keypad0 + i);

            // CanStreamedLevelBeLoaded dice si la escena existe y está en la
            // lista de la build. Así las teclas de mundos que aún no existen no hacen nada.
            if (pulsada && Application.CanStreamedLevelBeLoaded(Escenas[i]))
            {
                // Por si veníamos de una pausa, devolvemos el tiempo a la normalidad.
                Time.timeScale = 1f;
                // Con los atajos se juega cada mundo normal, no como reto del jefe.
                Reto.Mundo = 0;
                SceneManager.LoadScene(Escenas[i]);
            }
        }

        // F1 a F6: la pelea final empezando en esa fase. F7: el final (el
        // virus suelto). Así se prueba cada fase sin jugar las anteriores.
        for (int f = 0; f < 7; f++)
        {
            if (Input.GetKeyDown(KeyCode.F1 + f) && Application.CanStreamedLevelBeLoaded("Jefe"))
            {
                Time.timeScale = 1f;
                Reto.Mundo = 0;
                Reto.FasesHechas = f;
                SceneManager.LoadScene("Jefe");
            }
        }
    }
}

