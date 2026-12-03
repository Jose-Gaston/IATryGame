using System.Collections;              // IEnumerator, para las corrutinas
using UnityEngine;                     // Lo básico de Unity
using UnityEngine.SceneManagement;     // SceneManager

// El aspecto "infectado" de los mundos cuando los juegas como mini reto:
// tiras verdes por la pantalla todo el rato, y en el Muro, la pantalla
// boca abajo. Al superar el reto, un fallo fuerte y vuelta a la pelea.
//
// No hace falta ponerlo en ninguna escena: se crea solo al cargar un mundo
// si Reto.Mundo dice que ese mundo es un reto.

public class RetoBug : MonoBehaviour
{
    // El que hay ahora en la escena (o null si no estás en un reto).
    public static RetoBug Actual { get; private set; }

    private static bool escuchando;

    private Camera camara;
    private Interferencia interferencia;
    private bool saliendo;

    // Unity llama a esto solo al arrancar el juego. Nos apuntamos al aviso
    // de "escena cargada" para mirar en cada cambio si hay que crear el bug.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Iniciar()
    {
        if (escuchando)
        {
            return;
        }
        escuchando = true;
        SceneManager.sceneLoaded += AlCargar;
    }

    private static void AlCargar(Scene escena, LoadSceneMode modo)
    {
        if (Reto.Mundo > 0 && escena.name == Reto.Escenas[Reto.Mundo])
        {
            new GameObject("RetoBug").AddComponent<RetoBug>();
        }
    }

    private void Awake()
    {
        Actual = this;
        camara = Camera.main;
        // Orden 460: por encima del juego, por debajo de los fundidos de Reino.
        interferencia = Interferencia.Poner(camara, 460);
        interferencia.Intensidad = 0.25f;
    }

    private void OnDestroy()
    {
        if (Actual == this)
        {
            Actual = null;
        }
    }

    private void LateUpdate()
    {
        // En el Muro todo va boca abajo. Le damos la vuelta a la imagen de la
        // cámara: multiplicar su "proyección" por una escala de -1 en el eje
        // y la refleja de arriba abajo. La izquierda y la derecha no cambian,
        // así la pala se sigue moviendo igual. Se repite cada fotograma porque
        // la cámara recalcula su proyección si cambia el tamaño de la ventana.
        if (Reto.En(2) && camara != null)
        {
            camara.ResetProjectionMatrix();
            camara.projectionMatrix = camara.projectionMatrix * Matrix4x4.Scale(new Vector3(1f, -1f, 1f));
        }
    }

    // Reto superado: la pantalla se llena de fallos y volvemos a la pelea.
    public void Salir()
    {
        if (!saliendo)
        {
            saliendo = true;
            StartCoroutine(Irse());
        }
    }

    private IEnumerator Irse()
    {
        // Subimos los fallos poco a poco durante 0,8 segundos.
        // WaitForSecondsRealtime no se para aunque el juego esté en pausa.
        for (float t = 0f; t < 0.8f; t += Time.unscaledDeltaTime)
        {
            interferencia.Intensidad = Mathf.Lerp(0.25f, 1f, t / 0.8f);
            yield return null;
        }
        Reto.Mundo = 0;
        SceneManager.LoadScene("08_Jefe");
    }
}
