using UnityEngine;  // Lo básico de Unity

// Dibujos de Salto hechos con rectángulos (el cuadrado blanco de 4 x 4
// estirado y teñido). Es "static" porque lo usan dos sitios distintos: el
// nivel de las islas y el paso desde el Laberinto, que dibuja el mismo suelo
// para que el cambio de escena no se note.

public static class DibujoSalto
{
    // Dónde está la parte de arriba del suelo en los dos niveles.
    public const float SueloY = -100f;

    // La primera isla del nivel 1: la dibujan igual el nivel y el paso desde
    // el Laberinto. El cubo empieza en x = 0, encima de ella.
    public const float PrimeraIslaIzquierda = -260f;
    public const float PrimeraIslaDerecha = 480f;
    public const int CapasSuelo = 7;

    // Colores de las islas.
    public static readonly Color Hierba = new Color32(142, 224, 184, 255);
    public static readonly Color HierbaOscura = new Color32(95, 191, 147, 255);
    public static readonly Color Roca = new Color32(155, 127, 196, 255);
    public static readonly Color RocaOscura = new Color32(126, 100, 168, 255);

    // Colores de la madera de la mesa (nivel 2).
    public static readonly Color Madera = new Color32(196, 138, 82, 255);
    public static readonly Color MaderaClara = new Color32(219, 165, 108, 255);
    public static readonly Color Veta = new Color32(164, 110, 62, 255);

    // Un rectángulo de color, de "tam" píxeles, centrado en "centro".
    public static SpriteRenderer Rect(Sprite cuadrado, Transform padre, Vector2 centro, Vector2 tam, Color color, int orden, string nombre = "Pieza")
    {
        SpriteRenderer r = Piezas.Crear(cuadrado, color, orden, padre, nombre);
        Piezas.Rectangulo(r, centro, tam);
        return r;
    }

    // Una isla flotante: hierba menta arriba y capas de roca que se van
    // estrechando hacia abajo. "izquierda" y "derecha" son los bordes, "arriba"
    // la altura de la hierba y "capas" cuántas capas de roca de 5 px tiene.
    // Devuelve el padre de todas sus piezas, por si hay que moverla o borrarla.
    public static Transform Isla(Sprite cuadrado, Transform padre, float izquierda, float derecha, float arriba, int capas)
    {
        Transform isla = new GameObject("Isla").transform;
        isla.SetParent(padre, false);
        float ancho = derecha - izquierda;
        float centro = (izquierda + derecha) / 2f;
        Rect(cuadrado, isla, new Vector2(centro, arriba - 2f), new Vector2(ancho, 4f), Hierba, 1, "Hierba");
        Rect(cuadrado, isla, new Vector2(centro, arriba - 4.5f), new Vector2(ancho, 1f), HierbaOscura, 1, "Hierba");
        for (int k = 0; k < capas; k++)
        {
            // Cada capa es 3 píxeles más estrecha por cada lado: forma de cono.
            float w = Mathf.Max(6f, ancho - 6f * k);
            float y = arriba - 5f - 5f * k - 2.5f;
            Rect(cuadrado, isla, new Vector2(centro, y), new Vector2(w, 5f), k % 2 == 0 ? Roca : RocaOscura, 1, "Roca");
        }
        return isla;
    }
}
