using UnityEngine;  // MonoBehaviour, Vector2, Time...

// Cambia el tamaño de algo de la interfaz siguiendo una lista de tamaños.
// Con ella el píxel se aplasta y se estira como un muelle hasta ser la pala.

public class Estirar : MonoBehaviour
{
    // Vector2 guarda dos números juntos: aquí, el ancho (x) y el alto (y).
    [Tooltip("Los tamaños por los que pasa, en orden. Se queda en el último.")]
    [SerializeField] private Vector2[] tamanos;

    [Tooltip("Cuántos segundos dura cada tamaño.")]
    [SerializeField] private float segundosPorTamano = 0.18f;

    private RectTransform rect;     // Su tamaño y posición en la interfaz.
    private float tiempo;           // Segundos que lleva estirándose.

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
    }

    // Al encenderse empieza desde el primer tamaño.
    private void OnEnable()
    {
        tiempo = 0f;
        Aplicar();
    }

    private void Update()
    {
        tiempo += Time.deltaTime;
        Aplicar();
    }

    // Pone el tamaño que toca según el tiempo que ha pasado.
    private void Aplicar()
    {
        // Es la misma cuenta que en AnimacionSprites, con tamaños en vez de dibujos.
        int numero = (int)(tiempo / segundosPorTamano);
        numero = Mathf.Min(numero, tamanos.Length - 1);

        // sizeDelta es el tamaño de un objeto de la interfaz.
        rect.sizeDelta = tamanos[numero];
    }
}
