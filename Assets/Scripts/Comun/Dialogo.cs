using System.Collections;  // IEnumerator, para las corrutinas
using UnityEngine;         // Lo básico de Unity
using UnityEngine.UI;      // Text, el texto de la interfaz

// Diálogos fuera de la intro: el virus escribe en verde, letra a letra,
// y el protagonista habla en su caja, como en la intro.
// Se usa desde otros scripts con "yield return dialogo.Virus(...)" y
// "yield return dialogo.Protagonista(...)": la corrutina que lo llama
// espera a que termine cada frase.

public class Dialogo : MonoBehaviour
{
    [Header("Virus")]
    [SerializeField] private Text textoVirus;

    [Tooltip("Letras por segundo del virus. Más lento que el protagonista: da más miedo.")]
    [SerializeField] private float letrasVirus = 9f;

    [Tooltip("Segundos que se queda la frase del virus cuando ha terminado.")]
    [SerializeField] private float pausaVirus = 2.5f;

    [Header("Protagonista")]
    [SerializeField] private GameObject caja;
    [SerializeField] private Text textoCaja;
    [SerializeField] private GameObject flecha;

    [Tooltip("Letras por segundo del protagonista.")]
    [SerializeField] private float letrasProtagonista = 20f;

    private void Awake()
    {
        // Al empezar no se ve nada.
        textoVirus.text = "";
        caja.SetActive(false);
    }

    // Pone el texto del virus arriba del todo, centrado, y le deja partir la
    // frase en varias líneas si no cabe en "ancho". Lo usa Reino, donde la
    // frase es larga y el jefe ocupa el centro de la pantalla. "bajada" son
    // los píxeles que deja libres por arriba (en la pelea final, para no
    // tapar los ladrillos de las fases).
    public void VirusArriba(float ancho, float bajada = 6f)
    {
        RectTransform rt = textoVirus.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);  // Arriba, en el centro.
        rt.pivot = new Vector2(0.5f, 1f);                     // Se coloca por su borde de arriba.
        rt.anchoredPosition = new Vector2(0f, -bajada);
        rt.sizeDelta = new Vector2(ancho, 40f);
        textoVirus.horizontalOverflow = HorizontalWrapMode.Wrap;  // Salta de línea al llegar al borde.
        textoVirus.verticalOverflow = VerticalWrapMode.Overflow;
    }

    // El virus escribe su frase con un cursor "_" detrás. No se puede saltar:
    // el virus habla cuando quiere.
    public IEnumerator Virus(string frase)
    {
        frase = Idioma.T(frase);   // Al idioma elegido.
        if (string.IsNullOrEmpty(frase))
        {
            yield break;   // En este idioma no se dice nada.
        }
        if (Minijuegos.Activo)
        {
            yield break;   // En el modo minijuegos no hay historia: se juega y ya.
        }
        float letras = 0f;
        while (letras < frase.Length)
        {
            letras += letrasVirus * Time.deltaTime;

            // Substring(0, n) coge las n primeras letras de la frase.
            int visibles = Mathf.Min((int)letras, frase.Length);
            textoVirus.text = frase.Substring(0, visibles) + "_";
            yield return null;
        }

        textoVirus.text = frase + "_";
        yield return new WaitForSeconds(pausaVirus);
        textoVirus.text = "";
    }

    // El protagonista habla en su caja. Si pulsas mientras escribe, sale la
    // frase entera; cuando está entera, aparece la flecha y al pulsar se cierra.
    public IEnumerator Protagonista(string frase)
    {
        frase = Idioma.T(frase);
        if (string.IsNullOrEmpty(frase))
        {
            yield break;
        }
        if (Minijuegos.Activo)
        {
            yield break;
        }
        caja.SetActive(true);
        flecha.SetActive(false);

        float letras = 0f;
        while (letras < frase.Length)
        {
            // Pulsar adelanta: ponemos todas las letras de golpe.
            if (Pulsado())
            {
                letras = frase.Length;
            }

            letras += letrasProtagonista * Time.deltaTime;
            int visibles = Mathf.Min((int)letras, frase.Length);
            textoCaja.text = frase.Substring(0, visibles);

            // Esperamos al siguiente fotograma. Así la misma pulsación no
            // sirve también para cerrar la caja.
            yield return null;
        }

        textoCaja.text = frase;
        flecha.SetActive(true);

        // Esperamos hasta que pulse.
        while (!Pulsado())
        {
            yield return null;
        }

        caja.SetActive(false);
    }

    // ¿Ha pulsado algo en este fotograma? Ratón, dedo, espacio o Enter.
    // Con la pausa abierta no cuenta nada: si no, tocar el botón de pausa
    // también pasaría el diálogo.
    private static bool Pulsado()
    {
        if (Pausa.Bloquea)
        {
            return false;
        }
        return Input.GetMouseButtonDown(0)
            || Input.GetKeyDown(KeyCode.Space)
            || Input.GetKeyDown(KeyCode.Return);
    }
}
