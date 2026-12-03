using UnityEngine;  // Lo básico de Unity

// Una balita de la pala (power-up "Disparar", solo en el modo minijuegos).
// Sube recta y rompe el primer ladrillo que toca. Si llega arriba, se va.

public class BalaMuro : MonoBehaviour
{
    private const float Velocidad = 260f;           // Píxeles por segundo.
    private static readonly Vector2 Medio = new Vector2(1f, 3f);  // Mide 2 x 6.
    private const float Techo = 135f;

    private Muro muro;
    private Vector2 posicion;

    // La crea el muro: dónde sale y con quién habla.
    public static void Crear(Muro m, Sprite cuadrado, Vector2 desde)
    {
        SpriteRenderer r = Piezas.Crear(cuadrado, new Color32(79, 209, 197, 255), 4, m.transform, "Bala");
        // El cuadrado mide 4 x 4: lo estiramos a 2 x 6.
        r.transform.localScale = new Vector3(0.5f, 1.5f, 1f);
        BalaMuro b = r.gameObject.AddComponent<BalaMuro>();
        b.muro = m;
        b.posicion = desde;
    }

    private void Update()
    {
        posicion.y += Velocidad * Time.deltaTime;
        transform.position = new Vector3(Mathf.Round(posicion.x), Mathf.Round(posicion.y), 0f);

        if (posicion.y > Techo)
        {
            Destroy(gameObject);
            return;
        }

        // ¿Toca algún ladrillo? Lo rompe y la bala desaparece.
        Vector2 medioL = muro.MedioLadrillo;
        foreach (Transform l in muro.LadrillosEnPie)
        {
            Vector2 c = l.position;
            if (Mathf.Abs(posicion.x - c.x) <= medioL.x + Medio.x && Mathf.Abs(posicion.y - c.y) <= medioL.y + Medio.y)
            {
                muro.Romper(l, null);
                Destroy(gameObject);
                return;   // Romper cambia la lista: no seguimos recorriéndola.
            }
        }
    }
}
