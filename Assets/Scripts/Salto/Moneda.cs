using UnityEngine;  // Lo básico de Unity

// Una moneda que gira. Al tocarla, la coges.

public class Moneda : MonoBehaviour
{
    public static readonly Vector2 Tam = new Vector2(6f, 8f);

    private static readonly Color Dorado = new Color32(242, 193, 78, 255);

    private NivelSalto nivel;
    private Sprite[] fotogramas;
    private SpriteRenderer dibujo;
    private Vector2 posicion;
    private float reloj;

    public Vector2 Posicion => posicion;

    public void Preparar(NivelSalto n, Sprite[] f, Vector2 centro)
    {
        nivel = n;
        fotogramas = f;
        posicion = centro;
        dibujo = gameObject.AddComponent<SpriteRenderer>();
        dibujo.sortingOrder = 2;
        // Todas giran a la vez, pero cada una empieza en un momento distinto.
        reloj = centro.x * 0.01f;
        Dibujar();
    }

    // Moverla a otro sitio (el imán del Salto infinito la atrae hacia ti).
    public void Mover(Vector2 p)
    {
        posicion = p;
    }

    public void Coger()
    {
        nivel.Trocitos(posicion, Dorado, 4);
        Destroy(gameObject);
    }

    private void Update()
    {
        reloj += Time.deltaTime;
        Dibujar();
    }

    private void Dibujar()
    {
        dibujo.sprite = fotogramas[(int)(reloj * 8f) % fotogramas.Length];
        transform.position = Piezas.Ajustar(posicion, Tam);
    }
}
