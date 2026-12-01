using System.Collections;   // IEnumerator, necesario para las corrutinas
using UnityEngine;          // Lo básico de Unity

// Al empezar Rebote solo se ve tu pala. Este script dibuja el campo poco a poco:
// las líneas crecen desde el centro, salen las rayas y al final lo demás.

public class AparecerCampo : MonoBehaviour
{
    [Tooltip("Las líneas de arriba y de abajo. Crecen desde el centro.")]
    [SerializeField] private Transform[] lineas;

    [Tooltip("Ancho final de las líneas, en píxeles.")]
    [SerializeField] private float anchoLineas = 480f;

    [Tooltip("Las rayas del centro, de arriba a abajo.")]
    [SerializeField] private GameObject[] rayas;

    [Tooltip("Lo que aparece al final, en orden: marcador, rival y pelota.")]
    [SerializeField] private GameObject[] alFinal;

    [Tooltip("Segundos que espera antes de empezar.")]
    [SerializeField] private float esperaInicial = 0.6f;

    [Tooltip("Segundos que tarda en dibujarse el campo.")]
    [SerializeField] private float duracion = 1.6f;

    [Tooltip("Segundos entre una cosa y la siguiente al final.")]
    [SerializeField] private float pausaEntreCosas = 0.4f;

    private void Awake()
    {
        // Escondemos todo antes de que se vea nada.
        Dibujar(0f);

        foreach (GameObject cosa in alFinal)
        {
            cosa.SetActive(false);
        }
    }

    // Si Start devuelve IEnumerator, Unity lo ejecuta como una corrutina.
    private IEnumerator Start()
    {
        yield return new WaitForSeconds(esperaInicial);

        float tiempo = 0f;

        while (tiempo < duracion)
        {
            tiempo += Time.deltaTime;

            // Pasamos el tiempo a un número entre 0 (nada) y 1 (campo entero).
            Dibujar(Mathf.Clamp01(tiempo / duracion));
            yield return null;
        }

        // Encendemos lo del final, una cosa detrás de otra.
        foreach (GameObject cosa in alFinal)
        {
            yield return new WaitForSeconds(pausaEntreCosas);
            cosa.SetActive(true);
        }
    }

    // Dibuja el campo hasta donde diga "avance".
    private void Dibujar(float avance)
    {
        foreach (Transform linea in lineas)
        {
            // El dibujo mide 4 píxeles, así que para que mida 480 hay que
            // ampliarlo 120 veces: por eso dividimos entre 4. Como crece
            // hacia los dos lados, redondeamos de 2 en 2 píxeles.
            float ancho = Mathf.Round(anchoLineas * avance / 2f) * 2f;
            Vector3 escala = linea.localScale;
            escala.x = ancho / 4f;
            linea.localScale = escala;
        }

        // Cuántas rayas tocan ya. "for" repite contando: i vale 0, 1, 2...
        int visibles = Mathf.RoundToInt(rayas.Length * avance);

        for (int i = 0; i < rayas.Length; i++)
        {
            rayas[i].SetActive(i < visibles);
        }
    }
}
