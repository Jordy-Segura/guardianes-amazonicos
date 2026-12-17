using System;
using GuardianesAmazonicos.Views;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GuardianesAmazonicos.Presenters
{
    /// <summary>
    /// Navegación centralizada para los niveles 1 y 2 (Regresar, Avanzar, Inicio y
    /// Siguiente). Garantiza detener la voz activa antes de cambiar de escena y evita
    /// recargas accidentales o saltos fuera del índice de Build Profiles.
    /// </summary>
    public static class NavegacionNiveles
    {
        public static bool HayAnterior()
        {
            return SceneManager.GetActiveScene().buildIndex > 0;
        }

        public static bool HaySiguiente(string nombreEscena)
        {
            if (EsEscenaDestinoValida(nombreEscena))
            {
                return true;
            }

            int siguiente = SceneManager.GetActiveScene().buildIndex + 1;
            return siguiente > 0 && siguiente < SceneManager.sceneCountInBuildSettings;
        }

        public static bool CargarSiguiente(string nombreEscena)
        {
            if (EsEscenaDestinoValida(nombreEscena))
            {
                ControladorAudioReto.DetenerVozGlobal();
                SceneManager.LoadScene(nombreEscena);
                return true;
            }

            int siguiente = SceneManager.GetActiveScene().buildIndex + 1;
            if (siguiente <= 0 || siguiente >= SceneManager.sceneCountInBuildSettings)
            {
                return false;
            }

            ControladorAudioReto.DetenerVozGlobal();
            SceneManager.LoadScene(siguiente);
            return true;
        }

        public static bool CargarAnterior()
        {
            int anterior = SceneManager.GetActiveScene().buildIndex - 1;
            if (anterior < 0)
            {
                return false;
            }

            ControladorAudioReto.DetenerVozGlobal();
            SceneManager.LoadScene(anterior);
            return true;
        }

        public static void CargarInicio()
        {
            if (SceneManager.sceneCountInBuildSettings <= 0) return;
            if (SceneManager.GetActiveScene().buildIndex == 0) return;

            ControladorAudioReto.DetenerVozGlobal();
            SceneManager.LoadScene(0);
        }

        private static bool EsEscenaDestinoValida(string nombreEscena)
        {
            if (string.IsNullOrWhiteSpace(nombreEscena)) return false;
            if (string.Equals(SceneManager.GetActiveScene().name, nombreEscena, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return Application.CanStreamedLevelBeLoaded(nombreEscena);
        }
    }
}
