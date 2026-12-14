using UnityEngine;  // MonoBehaviour, Input, Camera, Mathf...

// Tu pala. Se mueve arriba y abajo con el teclado (W/S o flechas), con los
// botones de subir y bajar del móvil, o siguiendo el dedo o el ratón
// mientras lo mantienes pulsado.

public class PalaJugador : MonoBehaviour
{
    [Tooltip("Píxeles por segundo que se mueve con el teclado.")]
    [SerializeField] private float velocidad = 200f;

    [Tooltip("Píxeles por segundo como máximo al seguir el dedo. Más alto = más rápida.")]
    [SerializeField] private float velocidadDedo = 400f;

    [Tooltip("Hasta dónde puede subir o bajar el centro de la pala.")]
    [SerializeField] private float limite = 99f;

    // Dónde está la pala de verdad, con decimales. En pantalla la redondeamos
    // a píxeles enteros, pero aquí guardamos el valor exacto para que el
    // movimiento sea suave aunque cada fotograma avance menos de un píxel.
    private float y;

    // Así otros scripts (la pelota) pueden leer la altura, pero no cambiarla.
    // "=>" es una forma corta de escribir una propiedad que devuelve un valor.
    public float Y => y;

    private void Start()
    {
        y = transform.position.y;
        // Si llevas una skin de pala (borrador, ketchup...), se pone ahora.
        Skins.PonerEnPala(GetComponent<SpriteRenderer>(), GrupoSkin.Rebote);
    }

    private void Update()
    {
        // Si el juego está en pausa (o acabas de tocar el botón de pausa), no nos movemos.
        if (Time.timeScale == 0f || Pausa.Bloquea)
        {
            return;
        }

        // En el reto del jefe final, el virus ha cruzado los cables: arriba
        // es abajo y abajo es arriba. "invertir" vale -1 en el reto y 1 normal.
        float invertir = Reto.En(1) ? -1f : 1f;

        // En el móvil, dos botones: subir y bajar.
        ControlesMovil.MostrarFlechas(ControlesMovil.Flechas.SubirBajar);

        // ¿Arrastras el dedo (o el ratón) por el campo, fuera de los botones?
        if (ControlesMovil.Eje.y == 0f && ControlesMovil.DedoLibre(out Vector2 dedo))
        {
            SeguirPuntero(dedo, invertir);
        }
        else
        {
            // "Vertical" ya viene configurado en Unity: W y la flecha arriba dan 1,
            // S y la flecha abajo dan -1, y sin pulsar nada da 0.
            // Los botones del móvil dan lo mismo. Clamp evita ir al doble con los dos.
            float direccion = Mathf.Clamp(Input.GetAxisRaw("Vertical") + ControlesMovil.Eje.y, -1f, 1f);
            y += direccion * invertir * velocidad * Time.deltaTime;
        }

        // Clamp mantiene el valor entre un mínimo y un máximo: no se sale del campo.
        y = Mathf.Clamp(y, -limite, limite);

        // Movemos el dibujo, redondeando para no quedar entre dos píxeles.
        transform.position = new Vector3(transform.position.x, Mathf.Round(y), 0f);
    }

    // Acerca la pala hacia donde está el dedo o el ratón.
    private void SeguirPuntero(Vector2 dedo, float invertir)
    {
        // La pantalla se mide en píxeles reales; el juego, en sus propias unidades.
        // ScreenToWorldPoint traduce de una cosa a la otra.
        Vector3 punto = Camera.main.ScreenToWorldPoint(dedo);

        // MoveTowards avanza hacia el objetivo sin pasarse y sin ir más rápido
        // que el máximo. Así la pala no se teletransporta.
        // En el reto, la pala va al sitio contrario al dedo (punto.y * -1).
        y = Mathf.MoveTowards(y, punto.y * invertir, velocidadDedo * Time.deltaTime);
    }
}
