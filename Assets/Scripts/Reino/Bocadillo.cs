using System.Collections;  // IEnumerator
using UnityEngine;         // Lo básico de Unity
using UnityEngine.UI;      // Image, Text

// El bocadillo de cómic que sale encima de quien habla (el pingüino), para que
// se vea que habla él y no el protagonista. Se crea por código dentro de la
// interfaz: un borde oscuro, el interior crema, una colita y el texto, que se
// escribe letra a letra.

public class Bocadillo : MonoBehaviour
{
    private const float Ancho = 172f;
    private static readonly Color Borde = new Color32(42, 34, 56, 255);
    private static readonly Color Interior = new Color32(255, 248, 230, 255);

    [SerializeField] private float letrasPorSegundo = 26f;

    private RectTransform caja;
    private RectTransform cola;
    private Text texto;
    private string frase;
    private Coroutine escribiendo;

    // Crea el bocadillo dentro de "pantalla" (el rectángulo de 480 x 270 de la interfaz).
    public static Bocadillo Crear(Transform pantalla, Font fuente)
    {
        GameObject g = new GameObject("Bocadillo", typeof(RectTransform));
        g.transform.SetParent(pantalla, false);
        Bocadillo b = g.AddComponent<Bocadillo>();
        b.caja = (RectTransform)g.transform;
        b.caja.anchorMin = b.caja.anchorMax = new Vector2(0.5f, 0.5f);
        b.caja.pivot = new Vector2(0.5f, 0f);   // Se coloca por su borde de abajo.

        Rect(b.caja, "Borde", Borde, Vector2.zero, Vector2.zero);
        Rect(b.caja, "Interior", Interior, new Vector2(1f, 1f), new Vector2(-1f, -1f));

        // La colita: tres escalones que se estrechan hacia abajo.
        GameObject c = new GameObject("Cola", typeof(RectTransform));
        c.transform.SetParent(g.transform, false);
        b.cola = (RectTransform)c.transform;
        b.cola.anchorMin = b.cola.anchorMax = new Vector2(0f, 0f);
        b.cola.pivot = new Vector2(0.5f, 1f);
        b.cola.sizeDelta = new Vector2(9f, 6f);
        for (int k = 0; k < 3; k++)
        {
            float ancho = 9f - k * 3f;
            Image borde = Rect(b.cola, "B" + k, Borde, Vector2.zero, Vector2.zero);
            Pegar(borde.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -k * 2f + 1f), new Vector2(ancho, 3f));
            if (ancho > 2f)
            {
                Image dentro = Rect(b.cola, "I" + k, Interior, Vector2.zero, Vector2.zero);
                Pegar(dentro.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -k * 2f + 1f), new Vector2(ancho - 2f, 2f));
            }
        }

        GameObject t = new GameObject("Texto", typeof(RectTransform));
        t.transform.SetParent(g.transform, false);
        b.texto = t.AddComponent<Text>();
        b.texto.font = fuente;
        b.texto.fontSize = 11;
        b.texto.color = Borde;
        b.texto.alignment = TextAnchor.UpperLeft;
        b.texto.horizontalOverflow = HorizontalWrapMode.Wrap;
        b.texto.verticalOverflow = VerticalWrapMode.Overflow;
        RectTransform rt = b.texto.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(6f, 4f);
        rt.offsetMax = new Vector2(-6f, -4f);

        g.SetActive(false);
        return b;
    }

    // Un rectángulo de color que ocupa todo su padre menos los márgenes.
    private static Image Rect(Transform padre, string nombre, Color color, Vector2 min, Vector2 max)
    {
        GameObject g = new GameObject(nombre, typeof(RectTransform));
        g.transform.SetParent(padre, false);
        Image i = g.AddComponent<Image>();
        i.color = color;
        RectTransform r = i.rectTransform;
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = min;
        r.offsetMax = max;
        return i;
    }

    private static void Pegar(RectTransform r, Vector2 ancla, Vector2 pos, Vector2 tam)
    {
        r.anchorMin = r.anchorMax = ancla;
        r.pivot = new Vector2(0.5f, 1f);
        r.anchoredPosition = pos;
        r.sizeDelta = tam;
    }

    // Enseña la frase con la colita apuntando a "punta" (en coordenadas del
    // mundo, que aquí coinciden con las de la pantalla porque la cámara no se mueve).
    public void Decir(string nueva, Vector2 punta)
    {
        nueva = Idioma.T(nueva);   // Al idioma elegido.
        if (gameObject.activeSelf && frase == nueva)
        {
            return;
        }
        frase = nueva;
        gameObject.SetActive(true);

        // Medimos cuánto alto ocupa la frase entera para hacer la caja a su medida.
        caja.sizeDelta = new Vector2(Ancho, 40f);
        texto.text = nueva;
        float alto = Mathf.Ceil(texto.preferredHeight) + 9f;
        caja.sizeDelta = new Vector2(Ancho, alto);

        // La caja queda encima de la punta, sin salirse de la pantalla.
        float x = Mathf.Clamp(punta.x, -240f + Ancho / 2f + 4f, 240f - Ancho / 2f - 4f);
        caja.anchoredPosition = new Vector2(Mathf.Round(x), Mathf.Round(punta.y + 6f));
        cola.anchoredPosition = new Vector2(Mathf.Round(punta.x - x + Ancho / 2f), 1f);

        if (escribiendo != null)
        {
            StopCoroutine(escribiendo);
        }
        escribiendo = StartCoroutine(Escribir());
    }

    public void Ocultar()
    {
        if (escribiendo != null)
        {
            StopCoroutine(escribiendo);
            escribiendo = null;
        }
        frase = null;
        gameObject.SetActive(false);
    }

    private IEnumerator Escribir()
    {
        float letras = 0f;
        while (letras < frase.Length)
        {
            letras += letrasPorSegundo * Time.deltaTime;
            texto.text = frase.Substring(0, Mathf.Min((int)letras, frase.Length));
            yield return null;
        }
        texto.text = frase;
        escribiendo = null;
    }
}
