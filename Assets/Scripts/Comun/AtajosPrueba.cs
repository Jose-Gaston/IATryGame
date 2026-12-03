using UnityEngine;                     // Lo básico de Unity
using UnityEngine.SceneManagement;     // SceneManager, para cambiar de escena

// Atajos para probar: pulsa un número y vas directo a ese mundo.
//   0 = Intro, 1 = Rebote, 2 = Muro, 3 = Enjambre... 8 = Final y 9 = Menú.
//   F1 a F6 = la pelea final en esa fase; F7 = el final del jefe.
//   F12 = olvidar hasta qué mundo has llegado (para probar el menú de cero).
//   P (fuera de los mundos, donde P es la pausa) = 100 monedas más.
//   Mayúsculas + P = monedas a 0.
//   F11 = todas las skins (pulsa con Mayúsculas para quitarlas todas).
//   F10 = encender/apagar los controles del móvil (el ratón hace de dedo).
// Ojo: ir a un mundo con estos atajos también cuenta como haber llegado a él.
// No hace falta ponerlo en ninguna escena: se crea solo al darle a Play.
// Solo funciona en el editor y en las versiones de prueba ("Development
// Build"): en el juego publicado no se crea, así nadie se salta mundos.

public class AtajosPrueba : MonoBehaviour
{
    // El orden de la lista es el número de la tecla.
    private static readonly string[] Escenas =
    {
        "00_Intro", "01_Rebote", "02_Muro", "03_Enjambre", "04_Laberinto", "05_Salto", "07_Reino", "08_Jefe", "09_Final", "00_Menu",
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
            if (Input.GetKeyDown(KeyCode.F1 + f) && Application.CanStreamedLevelBeLoaded("08_Jefe"))
            {
                Time.timeScale = 1f;
                Reto.Mundo = 0;
                Reto.FasesHechas = f;
                SceneManager.LoadScene("08_Jefe");
            }
        }

        // En los mundos la P abre la pausa: allí no damos monedas.
        if (Input.GetKeyDown(KeyCode.P) && Progreso.MundoDe(SceneManager.GetActiveScene().name) < 0)
        {
            bool aCero = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            Progreso.SumarMonedas(aCero ? -Progreso.Monedas : 100);
            Debug.Log("Monedas: " + Progreso.Monedas);
        }

        if (Input.GetKeyDown(KeyCode.F11))
        {
            bool quitar = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            Skins.TodoParaPruebas(!quitar);
            Debug.Log(quitar ? "Skins quitadas." : "Todas las skins dadas.");
        }

        if (Input.GetKeyDown(KeyCode.F10))
        {
            ControlesMovil.Forzar = !ControlesMovil.Forzar;
            Debug.Log("Controles del móvil: " + (ControlesMovil.Forzar ? "encendidos" : "apagados"));
        }

        if (Input.GetKeyDown(KeyCode.F12))
        {
            Progreso.Olvidar();
            Debug.Log("Progreso borrado: el menú vuelve a ocultar los iconos de los mundos.");
        }
    }
}

