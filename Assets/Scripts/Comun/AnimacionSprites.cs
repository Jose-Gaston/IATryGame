using UnityEngine;      // MonoBehaviour, Time, Sprite...
using UnityEngine.UI;   // Image

// Anima una imagen pasando varios dibujos seguidos, como un folioscopio
// (esos cuadernos que, al pasar las hojas rápido, parecen una película).
// Es reutilizable: sirve para el túnel, para un personaje que corre, etc.

[RequireComponent(typeof(Image))]
public class AnimacionSprites : MonoBehaviour
{
    [Tooltip("Los dibujos, en el orden en que se van a ver.")]
    [SerializeField] private Sprite[] dibujos;

    [Tooltip("Cuántos segundos se ve cada dibujo. Más bajo = más rápido.")]
    [SerializeField] private float segundosPorDibujo = 0.1f;

    [Tooltip("Marcado: al acabar vuelve a empezar. Sin marcar: se queda en el último.")]
    [SerializeField] private bool bucle = true;

    [Tooltip("Marcado: sigue moviéndose aunque el juego esté en pausa.")]
    [SerializeField] private bool ignorarPausa = false;

    private Image imagen;       // Donde se enseña el dibujo.
    private float tiempo;       // Segundos que lleva la animación en marcha.

    // Awake se ejecuta una vez, al crearse el objeto.
    private void Awake()
    {
        imagen = GetComponent<Image>();
    }

    // OnEnable se ejecuta cada vez que el objeto se enciende.
    // Así la animación empieza siempre desde el primer dibujo.
    private void OnEnable()
    {
        tiempo = 0f;
        MostrarDibujo();
    }

    // Update se ejecuta en cada fotograma.
    private void Update()
    {
        // Sumamos el tiempo que ha pasado desde el fotograma anterior.
        // En pausa, deltaTime vale 0 y todo se detiene. En cambio, unscaledDeltaTime
        // es el tiempo real y no le afecta la pausa.
        tiempo += ignorarPausa ? Time.unscaledDeltaTime : Time.deltaTime;
        MostrarDibujo();
    }

    // Calcula qué dibujo toca según el tiempo y lo enseña.
    private void MostrarDibujo()
    {
        // Si la lista está vacía no hay nada que enseñar.
        if (dibujos.Length == 0)
        {
            return;
        }

        // Ejemplo: si han pasado 0,35 s y cada dibujo dura 0,1 s, 0,35 / 0,1 = 3,5.
        // (int) quita los decimales: toca el dibujo número 3.
        int numero = (int)(tiempo / segundosPorDibujo);

        if (bucle)
        {
            // El % da el resto de dividir. Con 10 dibujos, al llegar al 10
            // vuelve al 0, al 11 le toca el 1... y así sin parar.
            numero = numero % dibujos.Length;
        }
        else
        {
            // Min se queda con el menor: nunca pasamos del último dibujo.
            // Es Length - 1 porque las listas empiezan a contar en 0.
            numero = Mathf.Min(numero, dibujos.Length - 1);
        }

        imagen.sprite = dibujos[numero];
    }
}
