using UnityEngine;  // Lo básico de Unity

// Una moneda que sueltan los enemigos y las matas al romperse. Da un saltito
// al salir, gira y se queda en el suelo hasta que la coges.

public class MonedaReino : MonoBehaviour
{
    private static readonly Color Dorado = new Color32(242, 193, 78, 255);

    private Sprite[] fotogramas;
    private SpriteRenderer dibujo;
    private Vector2 posicion;
    private float reloj;

    public Vector2 Posicion => posicion;

    // El imán de las oleadas la arrastra hacia ti.
    public void Mover(Vector2 p)
    {
        posicion = p;
        dibujo.sortingOrder = Reino.Orden(p.y);
    }

    public void Preparar(Sprite[] f, Vector2 donde)
    {
        fotogramas = f;
        posicion = donde;
        dibujo = gameObject.AddComponent<SpriteRenderer>();
        dibujo.sortingOrder = Reino.Orden(donde.y);
        Update();
    }

    // Reino la quita cuando la coges (y suelta unos trocitos dorados).
    public static Color ColorBrillo => Dorado;

    public void Coger()
    {
        Destroy(gameObject);
    }

    private void Update()
    {
        reloj += Time.deltaTime;
        dibujo.sprite = fotogramas[(int)(reloj / 0.12f) % fotogramas.Length];
        // El saltito del principio: una parábola que dura medio segundo.
        float salto = reloj < 0.5f ? Mathf.Sin(reloj / 0.5f * Mathf.PI) * 10f : 0f;
        transform.position = Piezas.Ajustar(posicion + new Vector2(0f, 4f + Mathf.Round(salto)), new Vector2(6f, 8f));
    }
}
