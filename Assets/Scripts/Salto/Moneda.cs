using UnityEngine;  // Lo básico de Unity

// Una moneda que gira. Al tocarla, la coges.
// Con el bug del nivel 2 algunas son "falsas": cuando te acercas tiemblan,
// dan un salto y se convierten en calcetin.png.

public class Moneda : MonoBehaviour
{
    public static readonly Vector2 Tam = new Vector2(6f, 8f);

    private static readonly Color Dorado = new Color32(242, 193, 78, 255);

    private NivelSalto nivel;
    private Sprite[] fotogramas;
    private SpriteRenderer dibujo;
    private Vector2 posicion;
    private float reloj;
    private bool falsa;
    private float temblando = -1f;   // Segundos temblando antes de convertirse (-1 = no).

    // Lo que sale de una moneda falsa. Lo pone el nivel.
    public System.Action<Vector2> AlConvertirse;

    public Vector2 Posicion => posicion;
    public bool Cogible => temblando < 0f;

    public void Preparar(NivelSalto n, Sprite[] f, Vector2 centro, bool esFalsa)
    {
        nivel = n;
        fotogramas = f;
        posicion = centro;
        falsa = esFalsa;
        dibujo = gameObject.AddComponent<SpriteRenderer>();
        dibujo.sortingOrder = 2;
        // Todas giran a la vez, pero cada una empieza en un momento distinto.
        reloj = centro.x * 0.01f;
        Dibujar(Vector2.zero);
    }

    public void Coger()
    {
        nivel.Trocitos(posicion, Dorado, 4);
        Destroy(gameObject);
    }

    private void Update()
    {
        reloj += Time.deltaTime;
        Vector2 tiembla = Vector2.zero;

        if (falsa)
        {
            Vector2 j = nivel.Jugador.Posicion;
            if (temblando < 0f && Mathf.Abs(j.x - posicion.x) < 46f && Mathf.Abs(j.y - posicion.y) < 50f)
            {
                temblando = 0f;
            }
            if (temblando >= 0f)
            {
                temblando += Time.deltaTime;
                tiembla = new Vector2(((int)(temblando * 30f) % 2 == 0) ? 1f : -1f, 0f);
                if (temblando > 0.6f)
                {
                    AlConvertirse?.Invoke(posicion);
                    Destroy(gameObject);
                    return;
                }
            }
        }
        Dibujar(tiembla);
    }

    private void Dibujar(Vector2 desplazamiento)
    {
        dibujo.sprite = fotogramas[(int)(reloj * 8f) % fotogramas.Length];
        transform.position = Piezas.Ajustar(posicion + desplazamiento, Tam);
    }
}
