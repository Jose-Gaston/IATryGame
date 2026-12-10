using UnityEngine;  // Lo básico de Unity

// Una perla del caracol: va en línea recta, se rompe contra las paredes y te
// quita un corazón si te da. Con un tajo la puedes romper.
// En Reino por oleadas también son las esporas de la seta y los cuervos del
// espantapájaros (estos cruzan la pantalla entera sin chocar con nada).

public class BalaReino : MonoBehaviour
{
    private Reino reino;
    private Vector2 posicion;
    private Vector2 velocidad;
    private float vida = 3f;
    private Vector2 tam = new Vector2(4f, 4f);
    private bool atraviesa;                // Los cuervos no chocan con las paredes.
    private Sprite[] aleteo;               // Si tiene dos dibujos, los va alternando.
    private SpriteRenderer dibujo;
    private float reloj;

    public Vector2 Posicion => posicion;

    public void Lanzar(Reino r, Sprite sprite, Vector2 desde, Vector2 vel)
    {
        reino = r;
        posicion = desde;
        velocidad = vel;
        dibujo = gameObject.AddComponent<SpriteRenderer>();
        dibujo.sprite = sprite;
        dibujo.sortingOrder = 390;
        if (sprite != null)
        {
            tam = new Vector2(Mathf.Min(sprite.rect.width, 10f), Mathf.Min(sprite.rect.height, 8f));
        }
        transform.position = Piezas.Ajustar(posicion, sprite != null ? sprite.rect.size : tam);
    }

    // Un cuervo: dos dibujos, cruza la pantalla y no choca con las paredes.
    public void Volar(Sprite[] fotogramas, float segundos)
    {
        aleteo = fotogramas;
        atraviesa = true;
        vida = segundos;
        dibujo.flipX = velocidad.x < 0f;
    }

    private void Update()
    {
        if (!reino.Jugando)
        {
            return;
        }
        posicion += velocidad * EnemigoReino.Lento * Time.deltaTime;
        reloj += Time.deltaTime;
        if (aleteo != null)
        {
            dibujo.sprite = aleteo[(int)(reloj / 0.12f) % aleteo.Length];
        }
        transform.position = Piezas.Ajustar(posicion, dibujo.sprite != null ? dibujo.sprite.rect.size : tam);
        vida -= Time.deltaTime;

        CuboReino j = reino.Jugador;
        bool tocaJugador = !j.Inmune && Piezas.Choca(posicion, tam, j.Posicion + new Vector2(0f, 5f), new Vector2(10f, 12f));
        if (tocaJugador)
        {
            j.Golpe(posicion);
        }
        if (tocaJugador || vida <= 0f || (!atraviesa && reino.Choca(posicion - new Vector2(0f, 5f), new Vector2(2f, 2f))))
        {
            reino.Trocitos(posicion, new Color32(255, 240, 200, 255), 4);
            Destroy(gameObject);
        }
    }
}
