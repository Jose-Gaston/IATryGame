using UnityEngine;  // Lo básico de Unity

// Ayudas pequeñas que usan varios scripts para dibujar en píxeles.
// "static" quiere decir que no hace falta crear nada para usarlas: se
// llaman directamente con el nombre de la clase, por ejemplo Piezas.Suave(x).

public static class Piezas
{
    // Coloca el centro de un dibujo para que sus bordes caigan en píxeles
    // enteros. Si mide un número impar de píxeles, el centro tiene que estar
    // en medio de un píxel (x,5); si mide un número par, en un número entero.
    public static Vector3 Ajustar(Vector2 centro, Vector2 tam)
    {
        float x = Mathf.Round(centro.x - tam.x / 2f) + tam.x / 2f;
        float y = Mathf.Round(centro.y - tam.y / 2f) + tam.y / 2f;
        return new Vector3(x, y, 0f);
    }

    // Crea un objeto nuevo con un dibujo dentro de "padre".
    // "orden" decide qué se ve por encima: el número más alto tapa a los demás.
    public static SpriteRenderer Crear(Sprite sprite, Color color, int orden, Transform padre, string nombre = "Pieza")
    {
        SpriteRenderer r = new GameObject(nombre).AddComponent<SpriteRenderer>();
        r.transform.SetParent(padre, false);
        r.sprite = sprite;
        r.color = color;
        r.sortingOrder = orden;
        return r;
    }

    // Convierte el cuadrado blanco de 4 x 4 en un rectángulo del tamaño que
    // queramos, centrado en "centro".
    public static void Rectangulo(SpriteRenderer r, Vector2 centro, Vector2 tam)
    {
        r.transform.localScale = new Vector3(tam.x / 4f, tam.y / 4f, 1f);
        r.transform.position = Ajustar(centro, tam);
    }

    // ¿Se tocan dos rectángulos? Cada uno es su centro y su tamaño.
    // Se tocan si, en los dos ejes, sus centros están más cerca que la
    // suma de sus medios tamaños.
    public static bool Choca(Vector2 a, Vector2 tamA, Vector2 b, Vector2 tamB)
    {
        return Mathf.Abs(a.x - b.x) * 2f < tamA.x + tamB.x
            && Mathf.Abs(a.y - b.y) * 2f < tamA.y + tamB.y;
    }

    // Una curva suave entre 0 y 1: empieza despacio, acelera y frena al final.
    public static float Suave(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * (3f - 2f * x);
    }
}
