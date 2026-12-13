using System.Collections.Generic;       // Dictionary: una lista de parejas nombre → valor.
using System.Globalization;             // Para escribir los números igual en todos los idiomas.
using System.Runtime.InteropServices;   // DllImport: llamar a funciones que no son de C#.
using UnityEngine;

// ---------------------------------------------------------------------------
// Guardado
// Todo lo que el juego recuerda (mundo, oro, skins, récords...) pasa por aquí.
//
// ¿Por qué no usar PlayerPrefs directamente? En la web, PlayerPrefs guarda en
// una carpeta que depende de la dirección exacta del juego. itch.io cambia esa
// dirección con cada versión que se sube, y la partida parecería borrada.
//
// Solución: en la web se guarda en dos sitios.
//   1. PlayerPrefs, como siempre.
//   2. localStorage del navegador, con un nombre fijo que no cambia nunca.
// Al leer se mira primero el segundo, y si no hay nada, el primero.
//
// En el editor y en las versiones de PC solo se usa PlayerPrefs.
// Se usa igual que PlayerPrefs: Guardado.GetInt, Guardado.SetInt...
// ---------------------------------------------------------------------------
public static class Guardado
{
    // Va delante de cada nombre. En itch.io todos los juegos comparten la misma
    // libreta, así que esto evita mezclarse con los de otra gente.
    // ¡NO CAMBIAR! Si cambia, los jugadores pierden su partida.
    private const string Prefijo = "PNGPonyNotGenuine.";

    // Lo que ya se ha leído, para no preguntar al navegador en cada fotograma.
    // Si un nombre está con valor null, es que en el navegador no hay nada.
    private static readonly Dictionary<string, string> leido = new Dictionary<string, string>();

    // Estas líneas solo existen en la versión web (y no en el editor).
#if UNITY_WEBGL && !UNITY_EDITOR
    // Las tres funciones están en Assets/Plugins/WebGL/GuardadoWeb.jslib.
    [DllImport("__Internal")] private static extern void GuardadoWeb_Poner(string clave, string valor);
    [DllImport("__Internal")] private static extern string GuardadoWeb_Leer(string clave);
    [DllImport("__Internal")] private static extern void GuardadoWeb_Borrar(string clave);
#else
    // Fuera de la web no hacen nada: se usa solo PlayerPrefs.
    private static void GuardadoWeb_Poner(string clave, string valor) { }
    private static string GuardadoWeb_Leer(string clave) { return ""; }
    private static void GuardadoWeb_Borrar(string clave) { }
#endif

    // ----- Números -----

    public static int GetInt(string clave, int siNoHay)
    {
        string texto = Leer(clave);

        // TryParse intenta convertir el texto en número; da false si no puede.
        if (texto != null && int.TryParse(texto, NumberStyles.Integer, CultureInfo.InvariantCulture, out int numero))
        {
            return numero;
        }
        return PlayerPrefs.GetInt(clave, siNoHay);
    }

    public static void SetInt(string clave, int valor)
    {
        PlayerPrefs.SetInt(clave, valor);
        Apuntar(clave, valor.ToString(CultureInfo.InvariantCulture));
    }

    // ----- Textos -----

    public static string GetString(string clave, string siNoHay)
    {
        string texto = Leer(clave);
        return texto ?? PlayerPrefs.GetString(clave, siNoHay);   // ?? = "y si es null, esto otro".
    }

    public static void SetString(string clave, string valor)
    {
        PlayerPrefs.SetString(clave, valor);
        Apuntar(clave, valor);
    }

    // ----- Borrar y guardar -----

    public static void DeleteKey(string clave)
    {
        PlayerPrefs.DeleteKey(clave);
        GuardadoWeb_Borrar(Prefijo + clave);
        leido.Remove(clave);
    }

    // Hace que PlayerPrefs guarde ya. El navegador guarda solo, al momento.
    public static void Save()
    {
        PlayerPrefs.Save();
    }

    // ----- Por dentro -----

    // Lo que hay en el navegador con ese nombre, o null si no hay nada.
    private static string Leer(string clave)
    {
        if (!leido.TryGetValue(clave, out string texto))
        {
            texto = GuardadoWeb_Leer(Prefijo + clave);
            if (string.IsNullOrEmpty(texto))
            {
                texto = null;
            }
            leido[clave] = texto;
        }
        return texto;
    }

    // Guarda la copia del navegador.
    private static void Apuntar(string clave, string valor)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        leido[clave] = valor;
#endif
        GuardadoWeb_Poner(Prefijo + clave, valor);
    }
}
