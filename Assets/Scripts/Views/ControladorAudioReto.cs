using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views
{
    /// <summary>
    /// Controlador centralizado de audio de voz, formato de progreso y controles uGUI
    /// compartidos entre los niveles 1 y 2. Mantiene un único canal activo de locución para
    /// impedir que dos audios de voz se reproduzcan simultáneamente.
    /// </summary>
    public static class ControladorAudioReto
    {
        private static readonly Color COLOR_LECTURA_ACTIVA = new Color(0.8f, 1f, 0.82f, 1f);
        private static readonly Vector3 ESCALA_LECTURA_ACTIVA = new Vector3(1.06f, 1.06f, 1f);

        private static AudioSource _fuenteVozActiva;

        public static void Reproducir(AudioSource fuente, AudioClip clip)
        {
            if (fuente == null || clip == null) return;

            if (_fuenteVozActiva != null && _fuenteVozActiva != fuente && _fuenteVozActiva.isPlaying)
            {
                _fuenteVozActiva.Stop();
            }

            fuente.Stop();
            fuente.volume = PanelConfiguracionAccesibilidad.VolumenLectura;
            fuente.clip = clip;
            fuente.Play();
            _fuenteVozActiva = fuente;
        }

        public static void Alternar(AudioSource fuente, AudioClip clip)
        {
            if (fuente == null || clip == null) return;
            if (fuente.isPlaying && fuente.clip == clip)
            {
                Detener(fuente);
                return;
            }

            Reproducir(fuente, clip);
        }

        public static void Detener(AudioSource fuente)
        {
            if (fuente != null && fuente.isPlaying) fuente.Stop();
            if (_fuenteVozActiva == fuente) _fuenteVozActiva = null;
        }

        /// <summary>Detiene cualquier locución de voz activa antes de cambiar de escena o salir.</summary>
        public static void DetenerVozGlobal()
        {
            if (_fuenteVozActiva != null)
            {
                if (_fuenteVozActiva.isPlaying) _fuenteVozActiva.Stop();
                _fuenteVozActiva = null;
            }
        }

        public static void AplicarEstiloBotonLectura(Button boton, bool activo)
        {
            if (boton == null) return;
            if (boton.targetGraphic != null)
            {
                boton.targetGraphic.color = activo ? COLOR_LECTURA_ACTIVA : Color.white;
            }

            if (boton.transform is RectTransform rect)
            {
                rect.localScale = activo ? ESCALA_LECTURA_ACTIVA : Vector3.one;
            }
        }

        public static string FormatearProgreso(int escenaActual, int totalEscenas)
        {
            return "<color=#FFD43B>" + escenaActual + "</color> de " + totalEscenas;
        }

        public static void EnfocarControl(Selectable control)
        {
            if (!Application.isPlaying || control == null || EventSystem.current == null) return;
            if (!control.gameObject.activeInHierarchy || !control.interactable) return;
            EventSystem.current.SetSelectedGameObject(control.gameObject);
        }

        public static void Activar(GameObject objeto, bool activo)
        {
            if (objeto != null && objeto.activeSelf != activo) objeto.SetActive(activo);
        }

        public static void Activar(Component componente, bool activo)
        {
            if (componente != null) Activar(componente.gameObject, activo);
        }

        public static void Escuchar(Button boton, UnityAction accion)
        {
            if (boton == null) return;
            boton.onClick.RemoveListener(accion);
            boton.onClick.AddListener(accion);
        }

        public static void Olvidar(Button boton, UnityAction accion)
        {
            if (boton != null) boton.onClick.RemoveListener(accion);
        }
    }
}
