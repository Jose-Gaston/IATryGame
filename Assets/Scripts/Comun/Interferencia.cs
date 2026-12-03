using UnityEngine;  // Lo básico de Unity

// Tiras verdes y negras que aparecen y desaparecen por la pantalla, como
// cuando una tele pierde la señal. Es la "estética bug" del virus: se usa en
// los mini retos y en los cambios de escena de la pelea final.
//
// Va pegada a la cámara, así se ve siempre aunque la cámara se mueva.
// "Intensidad" va de 0 (nada) a 1 (la pantalla llena de fallos).

public class Interferencia : MonoBehaviour
{
    // Cuántas tiras puede haber a la vez.
    private const int Tiras = 16;

    private static readonly Color Verde = new Color32(72, 181, 111, 140);
    private static readonly Color VerdeClaro = new Color32(159, 232, 184, 120);
    private static readonly Color Negro = new Color32(7, 20, 13, 190);

    // De 0 a 1: cuántos fallos salen. Se puede cambiar en cualquier momento.
    public float Intensidad { get; set; }

    private SpriteRenderer[] tiras;
    private float[] vida;   // Segundos que le quedan a cada tira.

    // Crea la interferencia pegada a una cámara. "orden" decide qué tapa:
    // tiene que ser más alto que el juego y más bajo que los fundidos a negro.
    public static Interferencia Poner(Camera camara, int orden)
    {
        Interferencia i = new GameObject("Interferencia").AddComponent<Interferencia>();
        i.transform.SetParent(camara.transform, false);
        i.transform.localPosition = new Vector3(0f, 0f, 10f);
        i.Crear(orden);
        return i;
    }

    private void Crear(int orden)
    {
        // Un cuadrado blanco de 4 x 4 hecho aquí mismo, así no hace falta
        // ponerle ningún dibujo desde el Inspector. Texture2D.whiteTexture
        // es una textura blanca de 4 x 4 que Unity ya trae.
        Sprite blanco = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 1f);

        tiras = new SpriteRenderer[Tiras];
        vida = new float[Tiras];
        for (int k = 0; k < Tiras; k++)
        {
            tiras[k] = Piezas.Crear(blanco, Verde, orden, transform, "Tira");
            tiras[k].enabled = false;
        }
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        for (int k = 0; k < Tiras; k++)
        {
            vida[k] -= dt;
            if (vida[k] > 0f)
            {
                continue;
            }

            // Se ha acabado: decidimos si sale otra en su lugar. Con más
            // intensidad, más a menudo.
            vida[k] = Random.Range(0.04f, 0.18f);
            bool sale = Random.value < Intensidad * 0.6f;
            tiras[k].enabled = sale;
            if (!sale)
            {
                continue;
            }

            // Una tira fina y larga. Con mucha intensidad, a veces sale un
            // bloque gordo.
            float ancho = Random.Range(30f, 240f);
            float alto = Random.value < Intensidad * 0.4f ? Random.Range(6f, 18f) : Random.Range(1, 4);
            float x = Random.Range(-240f, 240f);
            float y = Random.Range(-135f, 135f);
            float color = Random.value;
            tiras[k].color = color < 0.5f ? Verde : (color < 0.75f ? VerdeClaro : Negro);
            tiras[k].transform.localScale = new Vector3(ancho / 4f, alto / 4f, 1f);
            tiras[k].transform.localPosition = new Vector3(Mathf.Round(x), Mathf.Round(y), 0f);
        }
    }
}
