using System.Collections.Generic;
using UnityEngine;

namespace GuardianesAmazonicos.Views.Mecanicas
{
    /// <summary>
    /// Servicio reutilizable de lectura en voz alta sección por sección.
    /// Carga clips pregrabados (voz oficial es-EC-AndreaNeural) desde Resources/AudioSecciones
    /// y los reproduce por el canal único de <see cref="ControladorAudioReto"/> solo cuando
    /// el modo Lectura está encendido, evitando cualquier superposición de voces.
    /// </summary>
    public static class LocutorSeccionesJuego
    {
        private const string CARPETA_RESOURCES = "AudioSecciones/";
        private static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();

        public static void HablarSeccion(RetoSeleccionView vista, string claveClip)
        {
            if (vista == null || !RetoSeleccionView.ModoLecturaActivo || string.IsNullOrWhiteSpace(claveClip))
            {
                return;
            }

            AudioClip clip = CargarClip(claveClip);
            if (clip != null)
            {
                vista.ReproducirAudio(clip);
            }
        }

        public static void HablarSiempreSiLectura(RetoSeleccionView vista, string claveClip, AudioClip respaldo = null)
        {
            if (vista == null || !RetoSeleccionView.ModoLecturaActivo) return;
            AudioClip clip = !string.IsNullOrWhiteSpace(claveClip) ? CargarClip(claveClip) : null;
            if (clip == null) clip = respaldo;
            if (clip != null) vista.ReproducirAudio(clip);
        }

        public static AudioClip CargarClip(string claveClip)
        {
            if (string.IsNullOrWhiteSpace(claveClip)) return null;
            if (Cache.TryGetValue(claveClip, out AudioClip enCache)) return enCache;

            AudioClip clip = Resources.Load<AudioClip>(CARPETA_RESOURCES + claveClip);
            Cache[claveClip] = clip;
            return clip;
        }
    }
}
