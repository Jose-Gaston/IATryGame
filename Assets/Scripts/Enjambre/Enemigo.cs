using UnityEngine;  // Lo básico de Unity

// Un bicho de la formación: mosca, polilla o escarabajo. Mueve las alas
// (cambia entre dos dibujos) y parpadea cuando le das. No decide adónde va:
// Enjambre lo coloca cada fotograma en su hueco de la formación.

public class Enemigo : MonoBehaviour
{
    // Su hueco respecto al centro de la formación, en píxeles.
    public Vector2 Sitio { get; private set; }
    public int Fila { get; private set; }
    public int Columna { get; private set; }

    // El color de su fila, para las chispas al explotar.
    public Color Color { get; private set; }

    // Dónde está ahora mismo (su centro) y lo que mide.
    public Vector2 Posicion { get; private set; }
    public Vector2 Tam { get; private set; }

    // La caja con la que le dan: un píxel menos por cada lado que el dibujo,
    // para que no muera por rozarle una antena.
    public Vector2 Caja => Tam - new Vector2(2f, 2f);

    // Para la entrada en la pantalla: de dónde sale y cuánto espera.
    public Vector2 Origen { get; set; }
    public float Retraso { get; set; }
    public bool EnSitio { get; set; }

    // Un salto de lado que le mete el fallo. Normalmente es (0, 0).
    public Vector2 Salto { get; set; }

    public SpriteRenderer Dibujo { get; private set; }

    // Su color en el modo minijuegos (MonstruosColor): 0 normal, 1 blanco,
    // 2 verde, 3 azul, 4 lila, 5 dorado.
    public int Nivel { get; set; }

    // En el reto del jefe final, los bichos se parten en dos al morir.
    // Las mitades ya no se parten más.
    public bool Mitad { get; set; }

    // Sus dos dibujos (alas arriba y abajo), para poder hacer copias.
    public Sprite AlaArriba => alaArriba;
    public Sprite AlaAbajo => alaAbajo;

    private Sprite alaArriba;
    private Sprite alaAbajo;
    private int vida;
    private float desfase;    // Para que no aleteen todos a la vez.
    private float parpadeo;   // Segundos que le quedan parpadeando tras un golpe.

    public void Preparar(Sprite a, Sprite b, Color color, int golpes, int fila, int columna, Vector2 sitio)
    {
        Dibujo = GetComponent<SpriteRenderer>();
        alaArriba = a;
        alaAbajo = b;
        Color = color;
        vida = golpes;
        Fila = fila;
        Columna = columna;
        Sitio = sitio;

        // rect.size es lo que mide el dibujo en píxeles.
        Tam = a.rect.size;
        desfase = Random.value;
    }

    // Lo pone en un sitio de la pantalla (más el salto del fallo, si lo hay).
    public void Colocar(Vector2 centro)
    {
        Posicion = centro;
        transform.position = Piezas.Ajustar(centro + Salto, Tam);
    }

    // Le has dado. Devuelve true si se ha quedado sin vida.
    public bool Tocado()
    {
        vida--;
        parpadeo = 0.15f;
        return vida <= 0;
    }

    // Quita todo lo que le hace el fallo: salto, deformación y color.
    public void Normal()
    {
        Salto = Vector2.zero;
        transform.localScale = Vector3.one;
        Dibujo.color = Color.white;
    }

    private void Update()
    {
        // Cambia de dibujo 2,5 veces por segundo. "% 2" da 0 o 1, alternando.
        int fotograma = (int)((Time.time + desfase) * 2.5f) % 2;
        Dibujo.sprite = fotograma == 0 ? alaArriba : alaAbajo;

        // Tras un golpe, se apaga y se enciende muy rápido.
        if (parpadeo > 0f)
        {
            parpadeo -= Time.deltaTime;
            Dibujo.enabled = parpadeo <= 0f || (int)(parpadeo * 30f) % 2 == 0;
        }
    }
}
