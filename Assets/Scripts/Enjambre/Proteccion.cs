using UnityEngine;  // Lo básico de Unity

// Una de las protecciones que tienes delante. Mide 24 x 16 píxeles y se
// rompe a trocitos: cada bala que le da (tuya o de ellos) le arranca un
// mordisco de píxeles. No es un dibujo hecho de antemano: la creamos por
// código, píxel a píxel, en una textura que podemos ir borrando.

public class Proteccion : MonoBehaviour
{
    public const int Ancho = 24;
    public const int Alto = 16;

    private static readonly Color Lleno = new Color32(203, 189, 156, 255);
    private static readonly Color Vacio = new Color32(0, 0, 0, 0);   // Transparente.

    // macizo[x, y] dice si el píxel (x, y) sigue en pie. y = 0 es la fila de abajo.
    private bool[,] macizo;
    private Texture2D textura;
    private Vector2 esquina;   // La esquina de abajo a la izquierda, en el mundo.

    // La crea Enjambre con su centro en "centro" (en píxeles enteros).
    public void Crear(Vector2 centro, int orden)
    {
        esquina = centro - new Vector2(Ancho / 2f, Alto / 2f);
        transform.position = centro;

        // Una textura nueva, con filtro Point para que los píxeles se vean nítidos.
        textura = new Texture2D(Ancho, Alto, TextureFormat.RGBA32, false);
        textura.filterMode = FilterMode.Point;
        textura.wrapMode = TextureWrapMode.Clamp;

        macizo = new bool[Ancho, Alto];
        for (int y = 0; y < Alto; y++)
        {
            for (int x = 0; x < Ancho; x++)
            {
                macizo[x, y] = EnLaForma(x, y);
                textura.SetPixel(x, y, macizo[x, y] ? Lleno : Vacio);
            }
        }
        textura.Apply();   // Sube los cambios a la tarjeta gráfica.

        // Sprite.Create convierte la textura en un dibujo. 1 píxel = 1 unidad,
        // y el centro del dibujo en el medio (0,5; 0,5).
        SpriteRenderer r = gameObject.AddComponent<SpriteRenderer>();
        r.sprite = Sprite.Create(textura, new Rect(0, 0, Ancho, Alto), new Vector2(0.5f, 0.5f), 1f);
        r.sortingOrder = orden;
    }

    // La forma: un bloque con las esquinas de arriba cortadas en diagonal
    // y un arco abajo en el centro.
    private static bool EnLaForma(int x, int y)
    {
        int desdeArriba = Alto - 1 - y;
        if (desdeArriba < 4 && (x < 4 - desdeArriba || x > 19 + desdeArriba))
        {
            return false;
        }
        bool arco = desdeArriba >= 11 && x >= 7 && x <= 16;
        bool bordeArco = desdeArriba == 11 && (x == 7 || x == 16);
        return !arco || bordeArco;
    }

    // ¿Le da algo que ocupa este rectángulo? Si le da, le arranca un mordisco
    // de radio "radio" donde ha chocado y devuelve true.
    // "baja" = true si lo que choca va hacia abajo (una bala enemiga): entonces
    // choca con el primer píxel que encuentre empezando por arriba.
    public bool Golpear(Vector2 centro, Vector2 tam, bool baja, float radio)
    {
        // Pasamos el rectángulo a casillas de la textura.
        int x0 = Mathf.Max(0, Mathf.FloorToInt(centro.x - tam.x / 2f - esquina.x));
        int x1 = Mathf.Min(Ancho - 1, Mathf.CeilToInt(centro.x + tam.x / 2f - esquina.x) - 1);
        int y0 = Mathf.Max(0, Mathf.FloorToInt(centro.y - tam.y / 2f - esquina.y));
        int y1 = Mathf.Min(Alto - 1, Mathf.CeilToInt(centro.y + tam.y / 2f - esquina.y) - 1);
        if (x0 > x1 || y0 > y1)
        {
            return false;   // Ni siquiera está encima de la protección.
        }

        // Buscamos fila a fila, en el sentido en que viene la bala.
        for (int paso = 0; paso <= y1 - y0; paso++)
        {
            int y = baja ? y1 - paso : y0 + paso;
            for (int x = x0; x <= x1; x++)
            {
                if (macizo[x, y])
                {
                    Morder(new Vector2(esquina.x + x + 0.5f, esquina.y + y + 0.5f), radio);
                    return true;
                }
            }
        }
        return false;
    }

    // Borra todo lo que haya dentro de un rectángulo (lo usa el rayo del jefe).
    public void Borrar(Vector2 centro, Vector2 tam)
    {
        bool cambia = false;
        for (int y = 0; y < Alto; y++)
        {
            for (int x = 0; x < Ancho; x++)
            {
                Vector2 p = new Vector2(esquina.x + x + 0.5f, esquina.y + y + 0.5f);
                if (macizo[x, y] && Mathf.Abs(p.x - centro.x) < tam.x / 2f && Mathf.Abs(p.y - centro.y) < tam.y / 2f)
                {
                    Quitar(x, y);
                    cambia = true;
                }
            }
        }
        if (cambia)
        {
            textura.Apply();
        }
    }

    // Arranca los píxeles a menos de "radio" del punto. Los del borde del
    // mordisco caen solo a veces, para que el agujero quede irregular.
    private void Morder(Vector2 punto, float radio)
    {
        for (int y = 0; y < Alto; y++)
        {
            for (int x = 0; x < Ancho; x++)
            {
                if (!macizo[x, y])
                {
                    continue;
                }
                float d = Vector2.Distance(punto, new Vector2(esquina.x + x + 0.5f, esquina.y + y + 0.5f));
                if (d < radio || (d < radio + 1.5f && Random.value < 0.5f))
                {
                    Quitar(x, y);
                }
            }
        }
        textura.Apply();
    }

    private void Quitar(int x, int y)
    {
        macizo[x, y] = false;
        textura.SetPixel(x, y, Vacio);
    }

    // Al borrar el objeto también borramos la textura: Unity no la borra sola.
    private void OnDestroy()
    {
        if (textura != null)
        {
            Destroy(textura);
        }
    }
}
