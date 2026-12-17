using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace GuardianesAmazonicos.Views
{
    /// <summary>
    /// Controlador reutilizable para la reproducción local de videos en Lengua de Señas
    /// Ecuatoriana (LSEC) desde StreamingAssets/LSEC. Compartido entre vistas de bienvenida
    /// y vistas de actividades.
    /// </summary>
    public sealed class ControladorVideoSenas
    {
        public const string CARPETA_LSEC = "LSEC";
        private const string MENSAJE_PENDIENTE_DEFECTO =
            "El video en lengua de señas de esta actividad está pendiente de grabación.";

        private VideoPlayer _reproductor;
        private string _urlPreparada;

        public static bool ExisteVideo(string archivoVideo)
        {
            if (string.IsNullOrWhiteSpace(archivoVideo)) return false;
            string ruta = Path.Combine(Application.streamingAssetsPath, CARPETA_LSEC, archivoVideo);
            return File.Exists(ruta);
        }

        public bool PrepararYReproducir(
            VideoPlayer reproductor,
            RawImage pantallaVideo,
            TMP_Text textoEstado,
            Button botonReproducir,
            string archivoVideo,
            string mensajePendiente = MENSAJE_PENDIENTE_DEFECTO)
        {
            _reproductor = reproductor;
            bool disponible = Preparar(reproductor, archivoVideo);

            if (botonReproducir != null) botonReproducir.interactable = disponible;

            if (disponible)
            {
                if (pantallaVideo != null) pantallaVideo.enabled = true;
                if (textoEstado != null) textoEstado.text = string.Empty;
                IniciarReproduccion(reproductor);
            }
            else
            {
                if (pantallaVideo != null) pantallaVideo.enabled = false;
                if (textoEstado != null) textoEstado.text = mensajePendiente;
            }

            return disponible;
        }

        public void AlternarReproduccion(VideoPlayer reproductor, RawImage pantallaVideo, TMP_Text textoEstado)
        {
            if (reproductor == null) return;
            if (reproductor.clip == null && string.IsNullOrEmpty(reproductor.url)) return;

            if (reproductor.isPlaying)
            {
                reproductor.Pause();
                return;
            }

            if (pantallaVideo != null) pantallaVideo.enabled = true;
            if (textoEstado != null) textoEstado.text = string.Empty;
            IniciarReproduccion(reproductor);
        }

        public void Detener(VideoPlayer reproductor, RawImage pantallaVideo)
        {
            VideoPlayer objetivo = reproductor != null ? reproductor : _reproductor;
            if (objetivo != null)
            {
                objetivo.prepareCompleted -= AlCompletarPreparacion;
                if (objetivo.isPlaying || objetivo.isPaused) objetivo.Stop();
            }

            if (pantallaVideo != null) pantallaVideo.enabled = false;
        }

        private bool Preparar(VideoPlayer reproductor, string archivoVideo)
        {
            if (reproductor == null) return false;
            if (reproductor.clip != null && string.IsNullOrWhiteSpace(archivoVideo))
            {
                reproductor.isLooping = true;
                reproductor.aspectRatio = VideoAspectRatio.FitInside;
                return true;
            }

            if (string.IsNullOrWhiteSpace(archivoVideo)) return false;

            string ruta = Path.Combine(Application.streamingAssetsPath, CARPETA_LSEC, archivoVideo);
            if (!File.Exists(ruta)) return false;

            bool cambioArchivo = !string.Equals(_urlPreparada, ruta, System.StringComparison.OrdinalIgnoreCase);
            if (cambioArchivo || !string.Equals(reproductor.url, ruta, System.StringComparison.OrdinalIgnoreCase))
            {
                reproductor.Stop();
                _urlPreparada = null;
            }

            reproductor.clip = null;
            reproductor.source = VideoSource.Url;
            reproductor.url = ruta;
            reproductor.isLooping = true;
            reproductor.aspectRatio = VideoAspectRatio.FitInside;
            return true;
        }

        private void IniciarReproduccion(VideoPlayer reproductor)
        {
            if (reproductor == null) return;
            if (reproductor.isPrepared && string.Equals(_urlPreparada, reproductor.url, System.StringComparison.OrdinalIgnoreCase))
            {
                reproductor.Play();
                return;
            }

            reproductor.prepareCompleted -= AlCompletarPreparacion;
            reproductor.prepareCompleted += AlCompletarPreparacion;
            reproductor.Prepare();
        }

        private void AlCompletarPreparacion(VideoPlayer reproductor)
        {
            reproductor.prepareCompleted -= AlCompletarPreparacion;
            _urlPreparada = reproductor.url;
            reproductor.Play();
        }
    }
}
