using System.Collections;          // IEnumerator, para las corrutinas
using System.Collections.Generic;  // List
using UnityEngine;                 // Lo básico de Unity
using UnityEngine.SceneManagement; // SceneManager, para cambiar de escena

// El final del Muro. Cuando rompes el último ladrillo:
//   0,0 - 0,8 s  el ladrillo tiembla, parpadea en blanco y se agrieta;
//   0,8 - 2,9 s  se parte en 10 trozos: 6 vuelan a tu pala y se vuelven
//                naranjas, y 4 se apagan en verde;
//   1,8 - 2,7 s  tu pala se encoge hasta ser el cuerpo de una nave y los
//                6 trozos se colocan como alas;
//   2,7 s        salen el morro, los motores y la cabina;
//   3,0 - 4,0 s  el marco se borra a bloques.
// Todo va con un único reloj, como la rotura del rival en Rebote.

public class FinalMuro : MonoBehaviour
{
    [SerializeField] private Sprite cuadrado;      // El dibujo blanco de 4 x 4.
    [SerializeField] private Transform pala;
    [SerializeField] private PalaMuro control;     // Para quitarte el control.
    [SerializeField] private FalloMuro fallo;
    [SerializeField] private Transform marco;      // El marco de verdad (3 barras).
    [SerializeField] private Dialogo dialogo;

    [Tooltip("Segundos que dura la rotura hasta que la nave está formada.")]
    [SerializeField] private float duracion = 4.6f;

    [Tooltip("La escena que se carga al terminar.")]
    [SerializeField] private string escenaSiguiente = "03_Enjambre";

    [Tooltip("Segundos que tarda la nave en subir al centro.")]
    [SerializeField] private float subida = 1f;

    // "\n" dentro de un texto es un salto de línea.
    [Header("Textos")]
    [TextArea] [SerializeField] private string fraseVirus =
        "> Te estás acercando demasiado...\n> A ver qué tal se te da esto.";
    [TextArea] [SerializeField] private string fraseProtagonista =
        "¿Alas?\nNo recuerdo haber tomado ninguna bebida energética hoy.";

    private static readonly Color Crema = new Color32(240, 228, 200, 255);
    private static readonly Color Naranja = new Color32(245, 166, 91, 255);
    private static readonly Color VerdeOscuro = new Color32(31, 107, 63, 255);

    private float cx;  // Centro de la nave en x (donde estaba tu pala).
    private const float ArribaNave = -95f;   // Borde de arriba de la nave.

    // La nave se dibuja en casillas de 2 x 2 píxeles. Mide 12 x 8 casillas:
    //   .....##.....   morro
    //   .....##.....
    //   ....####....   cuerpo (tu pala encogida)
    //   .#..####..#.
    //   .##.####.##.   alas: los trozos del ladrillo
    //   .##########.
    //   .#..####..#.
    //   ....#..#....   motores
    // Cada ala es (columna, fila, ancho, alto), en casillas.
    private static readonly int[,] Alas =
    {
        { 1, 3, 1, 4 }, { 2, 4, 1, 2 }, { 3, 5, 1, 1 },
        { 10, 3, 1, 4 }, { 9, 4, 1, 2 }, { 8, 5, 1, 1 },
    };

    // La llama el muro. "pelota" es la que ha roto el último ladrillo.
    public void Empezar(Transform ultimo, PelotaMuro pelota)
    {
        StartCoroutine(Final(ultimo, pelota));
    }

    private IEnumerator Final(Transform ultimo, PelotaMuro pelota)
    {
        // Ya no puedes mover la pala: la nave se forma donde la tengas.
        control.enabled = false;
        cx = Mathf.Clamp(Mathf.Round(pala.position.x), -200f, 200f);

        fallo.Apagar();

        // El último ladrillo vuelve a verse: queremos que se vea romper.
        Vector2 centro = ultimo.position;
        Color colorLadrillo = ultimo.GetComponent<SpriteRenderer>().color;
        ultimo.gameObject.SetActive(true);

        // Grietas del ladrillo (3 rayas) y un destello blanco encima.
        SpriteRenderer[] grietas = { Crear(VerdeOscuro, 4), Crear(VerdeOscuro, 4), Crear(VerdeOscuro, 4) };
        SpriteRenderer destello = Crear(Crema, 4);

        // Los 10 trozos: 5 columnas y 2 filas de 8 x 6 píxeles.
        // Cada uno sale disparado hacia un ángulo al azar.
        SpriteRenderer[] trozos = new SpriteRenderer[10];
        Vector2[] inicio = new Vector2[10];
        Vector2[] lejos = new Vector2[10];
        for (int k = 0; k < 10; k++)
        {
            trozos[k] = Crear(colorLadrillo, 3);
            trozos[k].gameObject.SetActive(false);
            inicio[k] = new Vector2(centro.x - 20f + (k % 5) * 8f, centro.y + 6f - (k / 5) * 6f);
            float angulo = Random.value * 2f * Mathf.PI;
            lejos[k] = inicio[k] + new Vector2(Mathf.Cos(angulo) * 40f, Mathf.Sin(angulo) * 30f - 10f);
        }

        // El marco se cambia por bloques sueltos, para poder borrarlo a trozos.
        List<SpriteRenderer> bloques = new List<SpriteRenderer>();
        List<float> turnos = new List<float>();   // Cuándo se borra cada bloque (0 a 1).
        for (float x = -236f; x < 236f; x += 8f)
        {
            bloques.Add(Bloque(x, 115f, 8f, 4f));
        }
        for (float y = 115f; y > -135f; y -= 8f)
        {
            bloques.Add(Bloque(-238f, y, 4f, 8f));
            bloques.Add(Bloque(234f, y, 4f, 8f));
        }
        foreach (SpriteRenderer b in bloques)
        {
            turnos.Add(Random.value);
        }
        marco.gameObject.SetActive(false);

        // Las piezas nuevas de la nave: morro, dos motores, cabina y chispas.
        SpriteRenderer morro = Crear(Naranja, 3);
        SpriteRenderer motor1 = Crear(Naranja, 3);
        SpriteRenderer motor2 = Crear(Naranja, 3);
        SpriteRenderer cabina = Crear(Crema, 4);
        SpriteRenderer chispa1 = Crear(Crema, 3);
        SpriteRenderer chispa2 = Crear(Crema, 3);

        SpriteRenderer dibujoPala = pala.GetComponent<SpriteRenderer>();
        // La pala se convierte en la nave: con una skin puesta, primero vuelve
        // a ser el cuadradito naranja de siempre para poder estirarla.
        dibujoPala.sprite = cuadrado;
        dibujoPala.color = Naranja;
        Vector2 palaInicio = pala.position;

        float t = 0f;
        while (t < duracion)
        {
            // --- La pelota se esfuma justo después de tocar el ladrillo.
            pelota.gameObject.SetActive(t < 0.15f);

            // --- El ladrillo: tiembla, se agrieta y parpadea hasta 0,8 s.
            bool ladrilloVivo = t < 0.8f;
            float tiembla = (int)(t * 12f) % 2 == 1 ? 1f : 0f;
            ultimo.gameObject.SetActive(ladrilloVivo);
            ultimo.position = new Vector3(centro.x + tiembla, centro.y, 0f);

            float izq = centro.x + tiembla - 20f;
            float arriba = centro.y + 6f;
            bool grieta = ladrilloVivo && t > 0.3f;
            Colocar(grietas[0], izq + 12f, arriba - 5f, 9f, 1f, grieta);
            Colocar(grietas[1], izq + 20f, arriba - 3f, 1f, 3f, grieta);
            Colocar(grietas[2], izq + 21f, arriba - 7f, 7f, 1f, grieta);
            Colocar(destello, izq, arriba, 40f, 12f, ladrilloVivo && (int)(t * 10f) % 3 == 0);

            // --- Los trozos, desde 0,8 s.
            if (!ladrilloVivo)
            {
                float sale = Suave((t - 0.8f) / 0.6f);
                for (int k = 0; k < 10; k++)
                {
                    // Lerp va de un punto a otro: con 0 está en el primero y con 1 en el segundo.
                    Vector2 p = Vector2.Lerp(inicio[k], lejos[k], sale);

                    if (k < 6)
                    {
                        // Estos vuelan a su sitio en el ala y se vuelven naranjas.
                        float va = Suave((t - 1.5f - k * 0.06f) / 1.1f);
                        Rect ala = Casilla(Alas[k, 0], Alas[k, 1], Alas[k, 2], Alas[k, 3]);
                        p = Vector2.Lerp(p, new Vector2(ala.x, ala.y), va);
                        float w = Mathf.Lerp(8f, ala.width, va);
                        float h = Mathf.Lerp(6f, ala.height, va);
                        trozos[k].color = Color.Lerp(colorLadrillo, Naranja, va);
                        Colocar(trozos[k], p.x, p.y, w, h, true);
                    }
                    else
                    {
                        // Los que sobran se apagan en verde y desaparecen.
                        float apaga = Suave((t - 1.4f) / 0.8f);
                        trozos[k].color = Color.Lerp(colorLadrillo, VerdeOscuro, apaga);
                        Colocar(trozos[k], p.x, p.y, 8f, 6f, apaga < 1f);
                    }
                }
            }

            // --- Tu pala se encoge hasta ser el cuerpo (8 x 10 píxeles).
            float g = Suave((t - 1.8f) / 0.9f);
            Rect cuerpo = Casilla(4, 2, 4, 5);
            float pw = Mathf.Lerp(40f, cuerpo.width, g);
            float ph = Mathf.Lerp(8f, cuerpo.height, g);
            float pIzq = Mathf.Lerp(palaInicio.x - 20f, cuerpo.x, g);
            float pArriba = Mathf.Lerp(palaInicio.y + 4f, cuerpo.y, g);
            Colocar(dibujoPala, pIzq, pArriba, pw, ph, true);

            // --- Al acabar de encogerse le salen el morro, los motores y la cabina.
            bool lista = g >= 1f;
            Colocar(morro, Casilla(5, 0, 2, 2), lista);
            Colocar(motor1, Casilla(4, 7, 1, 1), lista);
            Colocar(motor2, Casilla(7, 7, 1, 1), lista);
            Colocar(cabina, cx - 1f, ArribaNave - 6f, 2f, 2f, lista);

            // --- Los motores echan chispas: ya puede volar.
            bool chispa = t > 2.9f && (int)(t * 6f) % 2 == 1;
            Colocar(chispa1, Casilla(4, 8, 1, 1), chispa);
            Colocar(chispa2, Casilla(7, 8, 1, 1), chispa);

            // --- El marco se borra a bloques de 3 a 4 s.
            float borra = Suave((t - 3f) / 1f);
            for (int i = 0; i < bloques.Count; i++)
            {
                bloques[i].gameObject.SetActive(turnos[i] >= borra);
            }

            t += Time.deltaTime;
            yield return null;
        }

        // --- La nave sube al centro de la pantalla para hablar: abajo la
        // taparía la caja del diálogo. Juntamos todas sus piezas en una lista
        // y las movemos a la vez.
        List<Transform> nave = new List<Transform> { pala, morro.transform, motor1.transform,
            motor2.transform, cabina.transform, chispa1.transform, chispa2.transform };
        for (int k = 0; k < 6; k++)
        {
            nave.Add(trozos[k].transform);
        }

        // Guardamos dónde está cada pieza para sumarle la subida.
        List<Vector3> desde = new List<Vector3>();
        foreach (Transform pieza in nave)
        {
            desde.Add(pieza.position);
        }

        // El centro de la nave está en y = -103; el de la pantalla, en 0.
        float alto = 103f;
        float s = 0f;
        while (s < subida)
        {
            s += Time.deltaTime;
            float y = Mathf.Round(Suave(s / subida) * alto);
            for (int i = 0; i < nave.Count; i++)
            {
                nave[i].position = desde[i] + new Vector3(0f, y, 0f);
            }

            // Los motores siguen echando chispas mientras sube.
            bool chispa = (int)((t + s) * 6f) % 2 == 1;
            chispa1.gameObject.SetActive(chispa);
            chispa2.gameObject.SetActive(chispa);
            yield return null;
        }
        chispa1.gameObject.SetActive(false);
        chispa2.gameObject.SetActive(false);

        // --- Primero habla el virus y luego el protagonista.
        // "yield return" de otra corrutina espera a que esa termine.
        yield return new WaitForSeconds(0.6f);
        if (dialogo != null)
        {
            yield return dialogo.Virus(fraseVirus);
            yield return new WaitForSeconds(0.5f);
            yield return dialogo.Protagonista(fraseProtagonista);
        }

        // --- A Enjambre. Le pasamos la x de la nave para que allí aparezca
        // en el mismo sitio y no se note el cambio de escena.
        yield return new WaitForSeconds(0.4f);
        Viaje.NaveX = cx;
        SceneManager.LoadScene(escenaSiguiente);
    }

    // Una casilla de la nave (columna, fila, ancho, alto) en píxeles del mundo.
    // Rect guarda x e y como la esquina de arriba a la izquierda.
    private Rect Casilla(int columna, int fila, int ancho, int alto)
    {
        return new Rect(cx - 12f + columna * 2f, ArribaNave - fila * 2f, ancho * 2f, alto * 2f);
    }

    // Una curva suave entre 0 y 1: empieza despacio, acelera y frena al final.
    private static float Suave(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * (3f - 2f * x);
    }

    private SpriteRenderer Bloque(float izq, float arriba, float ancho, float alto)
    {
        SpriteRenderer b = Crear(Crema, 1);
        Colocar(b, izq, arriba, ancho, alto, true);
        return b;
    }

    private void Colocar(SpriteRenderer p, Rect r, bool visible)
    {
        Colocar(p, r.x, r.y, r.width, r.height, visible);
    }

    // Coloca una pieza a partir de su esquina de arriba a la izquierda,
    // redondeando a píxeles enteros para que no quede borrosa.
    private void Colocar(SpriteRenderer p, float izq, float arriba, float ancho, float alto, bool visible)
    {
        p.gameObject.SetActive(visible);
        izq = Mathf.Round(izq);
        arriba = Mathf.Round(arriba);
        ancho = Mathf.Max(1f, Mathf.Round(ancho));
        alto = Mathf.Max(1f, Mathf.Round(alto));
        p.transform.position = new Vector3(izq + ancho / 2f, arriba - alto / 2f, 0f);
        p.transform.localScale = new Vector3(ancho / 4f, alto / 4f, 1f);
    }

    private SpriteRenderer Crear(Color color, int orden)
    {
        SpriteRenderer r = new GameObject("Pieza").AddComponent<SpriteRenderer>();
        r.transform.SetParent(transform, false);
        r.sprite = cuadrado;
        r.color = color;
        r.sortingOrder = orden;
        return r;
    }
}
