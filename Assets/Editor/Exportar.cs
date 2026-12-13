using System.Linq;            // Where, Select y ToArray (para listas)
using UnityEditor;            // Cosas del editor: menús y exportar
using UnityEditor.Build.Reporting;   // El informe de la exportación
using UnityEngine;            // Debug.Log

// Exporta el juego para la web (WebGL) en la carpeta Builds/Web.
// Está en la carpeta "Editor", así que solo existe dentro de Unity: no va
// dentro del juego exportado.
//
// Se puede usar de dos maneras:
//   - En Unity, desde el menú de arriba: PNG > Exportar para la web.
//   - Desde fuera, con Unity cerrado (modo "batch", sin ventana):
//       Unity.exe -batchmode -quit -projectPath <carpeta> -executeMethod Exportar.Web
//
// Siempre exporta la versión "de verdad" (sin Development Build), así que
// los atajos de prueba (P, F10, F11, F12...) no van dentro.

public static class Exportar
{
    private const string Carpeta = "Builds/Web";

    [MenuItem("PNG/Exportar para la web")]
    public static void Web()
    {
        // Las escenas marcadas en la lista de exportación (File > Build Profiles),
        // en el mismo orden: la primera (el menú) es la que se abre al empezar.
        string[] escenas = EditorBuildSettings.scenes
            .Where(e => e.enabled)
            .Select(e => e.path)
            .ToArray();

        BuildPlayerOptions opciones = new BuildPlayerOptions
        {
            scenes = escenas,
            locationPathName = Carpeta,
            target = BuildTarget.WebGL,
            options = BuildOptions.None   // None = sin Development Build.
        };

        BuildReport informe = BuildPipeline.BuildPlayer(opciones);
        BuildSummary resumen = informe.summary;

        // Lo que ha pasado, en la consola (y en el registro si va sin ventana).
        Debug.Log("Exportar: " + resumen.result + ", " + escenas.Length + " escenas, "
                  + (resumen.totalSize / 1024 / 1024) + " MB, "
                  + resumen.totalErrors + " errores, en "
                  + resumen.totalTime.TotalSeconds.ToString("0") + " s.");

        // Sin ventana, si sale mal, Unity termina con un código de error
        // para que se note desde fuera.
        if (Application.isBatchMode && resumen.result != BuildResult.Succeeded)
        {
            EditorApplication.Exit(1);
        }
    }
}
