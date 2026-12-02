using System.Collections;           // IEnumerator, para las corrutinas
using System.Collections.Generic;   // List
using UnityEngine;                  // Lo básico de Unity
using UnityEngine.SceneManagement;  // Para cambiar de escena

// Lo que pasa cuando marcas el último punto: el rival se rompe en trocitos,
// tu pala se queda algunos, gira hasta quedar tumbada abajo y el resto de
// trozos forman los ladrillos de Muro. Al acabar se carga la escena Muro.
//
// El truco para que no se note el cambio de escena: el último fotograma de
// esta animación es EXACTAMENTE igual que el primero de Muro (mismos ladrillos,
// mismo marco, misma pala, misma pelota, en los mismos píxeles). Al cambiar,
// la pantalla no se mueve ni un píxel y parece que todo sigue.

public class RoturaRival : MonoBehaviour
{
    [Header("Piezas de Rebote")]
    [SerializeField] private Transform palaJugador;
    [SerializeField] private Transform palaRival;
    [SerializeField] private GameObject pelota;
    [SerializeField] private GameObject[] scriptsQueParar;   // Las palas dejan de moverse solas.
    [SerializeField] private Transform[] lineas;             // Arriba y abajo.
    [SerializeField] private GameObject[] rayas;             // Las del centro.
    [SerializeField] private GameObject marcador;
    [SerializeField] private FalloRebote fallo;

    [Header("Dibujos")]
    [SerializeField] private Sprite cuadrado;                // El blanco de 4 x 4.
    [SerializeField] private Sprite dibujoPelota;

    [Header("Siguiente juego")]
    [SerializeField] private string escenaSiguiente = "Muro";

    // Colores. Los de las filas son los de los ladrillos de Muro, de arriba a abajo.
    private static readonly Color Fondo = new Color32(27, 26, 32, 255);
    private static readonly Color Crema = new Color32(240, 228, 200, 255);
    private static readonly Color Naranja = new Color32(245, 166, 91, 255);
    private static readonly Color Verde = new Color32(72, 181, 111, 255);
    private static readonly Color[] Filas =
    {
        new Color32(196, 90, 74, 255),
        new Color32(201, 138, 63, 255),
        new Color32(111, 154, 90, 255),
        new Color32(90, 134, 160, 255),
    };

    private const int TrozosParaTi = 6;     // Los que se queda tu pala.
    private const int Ladrillos = 40;       // 4 filas de 10.

    private bool empezada;

    // La llama el partido cuando ganas.
    public void Empezar()
    {
        // Por si acaso nos llaman dos veces.
        if (empezada)
        {
            return;
        }

        empezada = true;
        StartCoroutine(Animar());
    }

    // ------------------------------------------------------------- Ayudas

    // Nuestras medidas son las del dibujo: x de 0 a 480 hacia la derecha, y de 0 a 270
    // hacia ABAJO. En Unity el centro es (0, 0) y la y crece hacia ARRIBA.
    // Esta función traduce de unas a otras.
    private static Vector3 Mundo(float x, float y)
    {
        return new Vector3(x - 240f, 135f - y, 0f);
    }

    // SmoothStep convierte un avance de 0 a 1 en uno suave, que arranca y frena despacio.
    // Clamp01 evita que se salga de 0 a 1 aunque le pasemos un tiempo de antes o de después.
    private static float Suave(float t)
    {
        return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
    }

    // Crea un rectángulo de color, con el centro en (x, y) en medidas del dibujo.
    private SpriteRenderer Rectangulo(float x, float y, float ancho, float alto, Color color, int orden)
    {
        SpriteRenderer r = new GameObject("Trozo").AddComponent<SpriteRenderer>();
        r.transform.SetParent(transform, false);
        r.sprite = cuadrado;
        r.color = color;
        r.sortingOrder = orden;
        Colocar(r.transform, x, y, ancho, alto);
        return r;
    }

    // Mueve y redimensiona un rectángulo. El dibujo mide 4 x 4: por eso dividimos entre 4.
    private static void Colocar(Transform t, float x, float y, float ancho, float alto)
    {
        t.position = Mundo(Mathf.Round(x * 2f) / 2f, Mathf.Round(y * 2f) / 2f);
        t.localScale = new Vector3(ancho / 4f, alto / 4f, 1f);
    }

    // ---------------------------------------------------------- Animación

    private IEnumerator Animar()
    {
        // Todo se queda quieto: la pelota desaparece y las palas dejan de obedecer.
        pelota.SetActive(false);
        foreach (GameObject o in scriptsQueParar)
        {
            foreach (MonoBehaviour m in o.GetComponents<MonoBehaviour>())
            {
                m.enabled = false;
            }
        }

        // ---- 1. El rival tiembla y se agrieta (1,2 segundos).
        Vector3 sitioRival = palaRival.position;
        var grietas = new List<SpriteRenderer>();
        float t = 0f;

        while (t < 1.2f)
        {
            t += Time.deltaTime;

            // Un saltito de 1 píxel cada 0,2 segundos.
            float salto = (int)(t / 0.2f) % 2 == 0 ? 0f : 1f;
            palaRival.position = sitioRival + new Vector3(salto, 0f, 0f);

            // Cada 0,2 segundos, una grieta verde más.
            while (grietas.Count < Mathf.Min(6, (int)(t / 0.2f)))
            {
                float y = 135f - sitioRival.y - 16f + grietas.Count * 6f;
                grietas.Add(Rectangulo(sitioRival.x + 240f, y, 8f, 1f, Verde, 3));
            }

            foreach (SpriteRenderer g in grietas)
            {
                Vector3 p = g.transform.position;
                g.transform.position = new Vector3(sitioRival.x + salto, p.y, 0f);
            }

            yield return null;
        }

        foreach (SpriteRenderer g in grietas)
        {
            Destroy(g.gameObject);
        }

        // ---- 2. Estalla en 46 trozos.
        palaRival.gameObject.SetActive(false);

        int total = TrozosParaTi + Ladrillos;
        var trozos = new SpriteRenderer[total];
        var salida = new Vector2[total];      // Donde empieza cada trozo.
        var vuelo = new Vector2[total];       // Hasta donde sale volando.
        float izquierda = sitioRival.x + 240f - 4f;
        float arriba = 135f - sitioRival.y - 20f;

        for (int i = 0; i < total; i++)
        {
            // La pala (8 x 40) partida en 2 columnas y 23 filas de trozos de 4 x 2.
            salida[i] = new Vector2(izquierda + (i % 2) * 4f + 2f, arriba + Mathf.Round((i / 2) * 40f / 23f) + 1f);

            // Cada trozo sale en una dirección y con una fuerza al azar.
            float angulo = Random.Range(0f, 2f * Mathf.PI);
            float fuerza = Random.Range(30f, 90f);
            vuelo[i] = salida[i] + new Vector2(-40f + Mathf.Cos(angulo) * fuerza, Mathf.Sin(angulo) * fuerza);

            trozos[i] = Rectangulo(salida[i].x, salida[i].y, 4f, 2f, Crema, 3);
        }

        // ---- De aquí al final, todo va con un mismo reloj (segundos desde el último punto).
        // Así cada parte empieza y acaba cuando le toca, aunque se solapen.
        t = 1.2f;
        bool campoBorrado = false;
        var tapas = new List<SpriteRenderer>();
        Vector3 sitioPala = palaJugador.position;
        SpriteRenderer[] marco = null;
        SpriteRenderer bola = null;

        while (t < 7.4f)
        {
            t += Time.deltaTime;

            // 2. Los trozos salen volando y frenan (de 1,2 a 2,3).
            float estallido = Suave((t - 1.2f) / 1.1f);

            // 3. El campo se borra a bloques (de 2,4 a 3,4).
            float borrado = Suave((t - 2.4f) / 1f);

            if (borrado > 0f && !campoBorrado)
            {
                campoBorrado = true;
                fallo.Apagar();
            }

            BorrarCampo(borrado, tapas);

            for (int i = 0; i < total; i++)
            {
                Vector2 donde = Vector2.Lerp(salida[i], vuelo[i], estallido);

                if (i < TrozosParaTi)
                {
                    // Estos van a tu pala y se vuelven naranjas por el camino.
                    float ir = Suave((t - 2.4f) / 0.9f);
                    Vector2 pala = new Vector2(24f, 135f + (i - 3) * 6f);
                    donde = Vector2.Lerp(donde, pala, ir);
                    trozos[i].color = Color.Lerp(Crema, Naranja, ir);
                    trozos[i].gameObject.SetActive(ir < 1f);
                    Colocar(trozos[i].transform, donde.x, donde.y, 4f, 2f);
                }
                else
                {
                    // Estos van a su ladrillo y crecen. Cada columna sale un poco después.
                    int ladrillo = ((i - TrozosParaTi) * 7) % Ladrillos;
                    int fila = ladrillo / 10;
                    int columna = ladrillo % 10;
                    Vector2 sitio = new Vector2(22f + 44f * columna + 20f, 40f + 16f * fila + 6f);

                    float crecer = Suave((t - 5f - (i % 10) * 0.08f) / 1.4f);
                    donde = Vector2.Lerp(donde, sitio, crecer);
                    trozos[i].color = Color.Lerp(Crema, Filas[fila], crecer);
                    Colocar(trozos[i].transform, donde.x, donde.y, Mathf.Lerp(4f, 40f, crecer), Mathf.Lerp(2f, 12f, crecer));
                }
            }

            // 4. Tu pala gira en arco hasta quedar tumbada abajo (de 3,4 a 5).
            float giro = Suave((t - 3.4f) / 1.6f);
            float px = Mathf.Lerp(24f, 240f, giro) - Mathf.Sin(giro * Mathf.PI) * 30f;
            float py = Mathf.Lerp(135f, 250f, giro) + Mathf.Sin(giro * Mathf.PI) * 25f;
            palaJugador.position = giro > 0f ? Mundo(px, py) : sitioPala;
            palaJugador.rotation = Quaternion.Euler(0f, 0f, giro * 90f);

            // 5. El marco de Muro se dibuja desde el centro (de 5 a 6,2).
            float m = Suave((t - 5f) / 1.2f);

            if (m > 0f)
            {
                if (marco == null)
                {
                    marco = new[]
                    {
                        Rectangulo(240f, 22f, 0f, 4f, Crema, 1),
                        Rectangulo(4f, 270f, 4f, 0f, Crema, 1),
                        Rectangulo(476f, 270f, 4f, 0f, Crema, 1),
                    };
                }

                float ancho = Mathf.Round(236f * m) * 2f;
                float alto = Mathf.Round(250f * m);
                Colocar(marco[0].transform, 240f, 22f, ancho, 4f);
                Colocar(marco[1].transform, 4f, 270f - alto / 2f, 4f, alto);
                Colocar(marco[2].transform, 476f, 270f - alto / 2f, 4f, alto);
            }

            // 6. Aparece la pelota sobre tu pala.
            if (t > 6.9f && bola == null)
            {
                bola = new GameObject("Pelota").AddComponent<SpriteRenderer>();
                bola.sprite = dibujoPelota;
                bola.color = Crema;
                bola.sortingOrder = 2;
                bola.transform.position = Mundo(240.5f, 240.5f);
            }

            yield return null;
        }

        // Todo encaja con el principio de Muro: cambiamos de escena.
        SceneManager.LoadScene(escenaSiguiente);
    }

    // Tapa las líneas con cuadrados del color del fondo, poco a poco y al azar,
    // y apaga las rayas y el marcador. "avance" va de 0 (todo) a 1 (nada).
    private void BorrarCampo(float avance, List<SpriteRenderer> tapas)
    {
        if (avance <= 0f)
        {
            return;
        }

        // 60 bloques por línea. Ponemos tantos como toque según el avance.
        int queToca = Mathf.RoundToInt(avance * 120f);

        while (tapas.Count < queToca)
        {
            int n = tapas.Count;

            // Saltamos de 37 en 37: así los bloques no salen en orden, parecen al azar.
            int bloque = (n * 37) % 60;
            float y = n % 2 == 0 ? 14f : 256f;
            tapas.Add(Rectangulo(bloque * 8f + 4f, y, 8f, 4f, Fondo, 1));
        }

        for (int i = 0; i < rayas.Length; i++)
        {
            rayas[i].SetActive(i * 37 % rayas.Length >= avance * rayas.Length);
        }

        marcador.SetActive(avance < 0.5f);

        // Al final quitamos las líneas de verdad y las tapas, que ya no hacen falta.
        if (avance >= 1f)
        {
            foreach (Transform l in lineas)
            {
                l.gameObject.SetActive(false);
            }

            foreach (SpriteRenderer tapa in tapas)
            {
                tapa.gameObject.SetActive(false);
            }
        }
    }
}
