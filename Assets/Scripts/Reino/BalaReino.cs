using UnityEngine;  // Lo básico de Unity

// Una perla del caracol: va en línea recta, se rompe contra las paredes y te
// quita un corazón si te da. Con un tajo la puedes romper.

public class BalaReino : MonoBehaviour
{
    private Reino reino;
    private Vector2 posicion;
    private Vector2 velocidad;
    private float vida = 3f;

    public Vector2 Posicion => posicion;

    public void Lanzar(Reino r, Sprite sprite, Vector2 desde, Vector2 vel)
    {
        reino = r;
        posicion = desde;
        velocidad = vel;
        SpriteRenderer d = gameObject.AddComponent<SpriteRenderer>();
        d.sprite = sprite;
        d.sortingOrder = 390;
        transform.position = Piezas.Ajustar(posicion, new Vector2(4f, 4f));
    }

    private void Update()
    {
        if (!reino.Jugando)
        {
            return;
        }
        posicion += velocidad * Time.deltaTime;
        transform.position = Piezas.Ajustar(posicion, new Vector2(4f, 4f));
        vida -= Time.deltaTime;

        CuboReino j = reino.Jugador;
        bool tocaJugador = Piezas.Choca(posicion, new Vector2(4f, 4f), j.Posicion + new Vector2(0f, 5f), new Vector2(10f, 12f));
        if (tocaJugador)
        {
            j.Golpe(posicion);
        }
        if (tocaJugador || vida <= 0f || reino.Choca(posicion - new Vector2(0f, 5f), new Vector2(2f, 2f)))
        {
            reino.Trocitos(posicion, new Color32(255, 240, 200, 255), 4);
            Destroy(gameObject);
        }
    }
}
