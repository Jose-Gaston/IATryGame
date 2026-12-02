using UnityEngine;  // MonoBehaviour, Sprite, SpriteRenderer

// Enseña los puntos de un jugador con nuestros dibujos de números.
// Hay uno en cada lado del campo. Para el 10 usa dos cifras.

public class Marcador : MonoBehaviour
{
    [Tooltip("Los dibujos del 0 al 9, en orden: el primero es el 0.")]
    [SerializeField] private Sprite[] numeros;

    [Tooltip("Donde se dibujan las unidades (el número de la derecha).")]
    [SerializeField] private SpriteRenderer unidades;

    [Tooltip("Donde se dibujan las decenas. Solo se ve a partir del 10.")]
    [SerializeField] private SpriteRenderer decenas;

    // Cambia el número que se ve.
    public void Mostrar(int puntos)
    {
        // El % da el resto de dividir entre 10: de 12 sale 2, las unidades.
        // Y al dividir números enteros se pierden los decimales: 12 / 10 da 1.
        int u = puntos % 10;
        int d = puntos / 10;

        unidades.sprite = numeros[u];

        // Las decenas solo se encienden si hay alguna: con 7 puntos no pone "07".
        decenas.gameObject.SetActive(d > 0);

        if (d > 0)
        {
            decenas.sprite = numeros[d];
        }
    }
}
