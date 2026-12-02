using UnityEngine;  // Application, Screen, Time...

// En un móvil en vertical el juego se ve muy pequeño. Este script lo detecta,
// pone el juego en pausa y enseña un aviso para girarlo. Al girarlo, todo sigue.

public class AvisoGirar : MonoBehaviour
{
    [Tooltip("El aviso entero. Está apagado hasta que hace falta.")]
    [SerializeField] private GameObject aviso;

    // A qué velocidad iba el tiempo antes del aviso. Hay que recordarlo: si el juego
    // ya estaba en pausa, al girar el móvil tiene que SEGUIR en pausa.
    private float tiempoAnterior = 1f;

    private void Start()
    {
        aviso.SetActive(false);
        Comprobar();
    }

    // Update se ejecuta en cada fotograma, incluso con el juego en pausa.
    private void Update()
    {
        Comprobar();
    }

    // Mira cómo está el móvil y enciende o apaga el aviso si hace falta.
    private void Comprobar()
    {
        // Solo en móviles, y solo si la pantalla es más alta que ancha.
        bool hayQueGirar = Application.isMobilePlatform && Screen.height > Screen.width;

        // Si ya está como debe estar, no hay nada que hacer.
        if (hayQueGirar == aviso.activeSelf)
        {
            return;
        }

        if (hayQueGirar)
        {
            Mostrar();
        }
        else
        {
            Ocultar();
        }
    }

    // Enseña el aviso y congela el juego.
    private void Mostrar()
    {
        tiempoAnterior = Time.timeScale;
        Time.timeScale = 0f;
        aviso.SetActive(true);
    }

    // Esconde el aviso y deja el tiempo como estaba.
    private void Ocultar()
    {
        Time.timeScale = tiempoAnterior;
        aviso.SetActive(false);
    }
}
