using UnityEngine;  // Lo básico de Unity

// Una moneda suelta (Enjambre, Laberinto y el jefe). Aparece de vez en cuando a la altura de la nave
// (en tu misma línea), girando. Si pasas por encima con la nave, la coges.
// Si tardas mucho, parpadea y se va.

public class MonedaEnjambre : MonoBehaviour
{
    // En Ovni la moneda ocupa el doble que las de Salto (6 x 8), para que se vea bien.
    private const int Escala = 2;

    // Lo que ocupa para cogerla (12 x 16).
    public static readonly Vector2 Tam = new Vector2(6f * Escala, 8f * Escala);

    private Sprite[] fotogramas;
    private SpriteRenderer dibujo;
    private Vector2 posicion;
    private float vida;     // Segundos que le quedan antes de irse.
    private float reloj;    // Para la animación de girar.

    public Vector2 Posicion => posicion;

    // ¿Se ha acabado su tiempo? Enjambre la quita entonces.
    public bool Caducada => vida <= 0f;

    // La moneda grande de Ovni: 4 dibujos de 12 x 16 hechos a ese tamaño (en
    // Resources/Monedas). Antes se ampliaba al doble la de Salto, y sus píxeles
    // salían gordos al lado de los bichos, que tienen píxeles normales.
    // "static" = se cargan una sola vez y las comparten todas las monedas.
    private static Sprite[] grande;

    public static Sprite[] Grande()
    {
        if (grande == null)
        {
            grande = new Sprite[4];
            for (int i = 0; i < 4; i++)
            {
                grande[i] = Resources.Load<Sprite>("Monedas/MonedaOvni_" + i);
            }
        }
        return grande;
    }

    // "escala": a qué tamaño se dibuja. Ovni usa Grande() a escala 1;
    // Laberinto y el jefe, la de Salto a escala 1. Lo que ocupa para cogerla
    // es siempre Tam.
    public void Preparar(Sprite[] f, Vector2 centro, float segundos, float escala = Escala)
    {
        fotogramas = f;
        posicion = centro;
        vida = segundos;
        dibujo = gameObject.AddComponent<SpriteRenderer>();
        dibujo.sortingOrder = 3;
        transform.localScale = new Vector3(escala, escala, 1f);
        Dibujar();
    }

    private void Update()
    {
        reloj += Time.deltaTime;
        vida -= Time.deltaTime;
        Dibujar();
    }

    private void Dibujar()
    {
        dibujo.sprite = fotogramas[(int)(reloj * 8f) % fotogramas.Length];
        // En el último segundo y medio parpadea: avisa de que se va.
        // (int)(vida * 10f) % 2 cambia entre 0 y 1 diez veces por segundo.
        dibujo.enabled = vida > 1.5f || (int)(vida * 10f) % 2 == 0;
        transform.position = Piezas.Ajustar(posicion, Tam);
    }
}
