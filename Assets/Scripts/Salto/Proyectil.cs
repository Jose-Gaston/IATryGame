using UnityEngine;  // Lo básico de Unity

// Lo que disparan el caracol cañón (perlas) y grapadora.png (grapas).
// Va en línea recta en horizontal. Se rompe al chocar con algo sólido o
// al alejarse mucho, y si te toca te hace daño.

public class Proyectil : MonoBehaviour
{
    private NivelSalto nivel;
    private Vector2 posicion;
    private float velocidad;
    private Vector2 tam;
    private float recorrido;
    private SpriteRenderer dibujo;

    public void Lanzar(NivelSalto n, Sprite sprite, Vector2 desde, float vel)
    {
        nivel = n;
        posicion = desde;
        velocidad = vel;
        dibujo = gameObject.AddComponent<SpriteRenderer>();
        dibujo.sprite = sprite;
        dibujo.sortingOrder = 4;
        dibujo.flipX = vel < 0f;
        tam = sprite.rect.size;
        transform.position = Piezas.Ajustar(posicion, tam);
    }

    private void Update()
    {
        float paso = velocidad * Time.deltaTime;
        posicion.x += paso;
        recorrido += Mathf.Abs(paso);
        transform.position = Piezas.Ajustar(posicion, tam);

        CuboSalto j = nivel.Jugador;
        if (Piezas.Choca(posicion, tam, j.Posicion, j.Tam))
        {
            j.Golpe(posicion);
            Destroy(gameObject);
        }
        else if (nivel.Choca(posicion, tam) || recorrido > 400f)
        {
            Destroy(gameObject);
        }
    }
}
