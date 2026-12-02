using UnityEngine;  // Application, Mathf, Screen

// Calcula cuánto hay que ampliar nuestro dibujo de 480 x 270 para esta pantalla.
// Lo usan la interfaz (EscalaPixel) y la cámara (CamaraPixel). Al estar la cuenta
// en un solo sitio, las dos amplían siempre lo mismo.

// "static" significa que esta clase no se pone en ningún objeto: se usa
// directamente escribiendo su nombre, por ejemplo Escala.Calcular().
public static class Escala
{
    // "const" es un valor que nunca cambia. "public" deja que lo usen otros scripts.
    public const float AnchoBase = 480f;
    public const float AltoBase = 270f;

    // Devuelve cuántas veces hay que ampliar el dibujo.
    public static float Calcular()
    {
        // Cuántas veces cabe a lo ancho y a lo alto.
        // Nos quedamos con la menor (Min) para que no se salga por ningún lado.
        float escala = Mathf.Min(Screen.width / AnchoBase, Screen.height / AltoBase);

        // En PC quitamos los decimales (Floor): 2,7 pasa a ser 2. Así todos los
        // píxeles salen iguales y el dibujo queda perfecto.
        // En móvil los dejamos: la pantalla es pequeña y preferimos llenarla.
        // Sus píxeles son tan diminutos que apenas se nota la diferencia.
        // El símbolo ! significa "no", y && significa "y".
        if (!Application.isMobilePlatform && escala >= 1f)
        {
            escala = Mathf.Floor(escala);
        }

        // Evita una escala de 0, por ejemplo con la ventana minimizada.
        return Mathf.Max(escala, 0.1f);
    }
}
