using System.Collections;
using UnityEngine;

namespace GuardianesAmazonicos.Views
{
    /// <summary>
    /// Centraliza los mensajes estándar y las animaciones de retroalimentación (acierto,
    /// reacción amable al error y entrada de celebración) para mantener un comportamiento
    /// consistente en los niveles 1 y 2 respetando la opción de Movimiento reducido.
    /// </summary>
    public static class GestorRetroalimentacionReto
    {
        public const string FELICITACION_DEFECTO = "¡Lo lograste!";
        public const string CORRECCION_DEFECTO = "Esa no es la respuesta. Observa otra vez y vuelve a intentarlo.";
        public const string SIN_SIGUIENTE_DEFECTO = "¡Progreso guardado! La siguiente actividad se agregará pronto.";

        private const float DURACION_REACCION_ERROR = 0.36f;

        public static string ResolverFelicitacion(string personalizado)
        {
            return !string.IsNullOrWhiteSpace(personalizado) ? personalizado : FELICITACION_DEFECTO;
        }

        public static string ResolverCorreccion(string personalizado)
        {
            return !string.IsNullOrWhiteSpace(personalizado) ? personalizado : CORRECCION_DEFECTO;
        }

        public static IEnumerator AnimarReaccionIncorrecta(RectTransform rect)
        {
            float tiempo = 0f;
            while (tiempo < DURACION_REACCION_ERROR && rect != null)
            {
                tiempo += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(tiempo / DURACION_REACCION_ERROR);
                float angulo = Mathf.Sin(t * Mathf.PI * 3f) * 4.5f * (1f - t);
                float escala = 1f + Mathf.Sin(t * Mathf.PI) * 0.035f;
                rect.localEulerAngles = new Vector3(0f, 0f, angulo);
                rect.localScale = new Vector3(escala, escala, 1f);
                yield return null;
            }

            RestaurarTransform(rect);
        }

        public static IEnumerator AnimarEntradaCelebracion(RectTransform contenido, float duracion)
        {
            if (contenido != null && !PanelConfiguracionAccesibilidad.MovimientoReducidoActivo)
            {
                float tiempo = 0f;
                while (tiempo < duracion && contenido != null)
                {
                    tiempo += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(tiempo / duracion);
                    float curva = 1f - (1f - t) * (1f - t);
                    contenido.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, curva);
                    yield return null;
                }
            }

            if (contenido != null) contenido.localScale = Vector3.one;
        }

        public static void RestaurarTransform(RectTransform rect)
        {
            if (rect == null) return;
            rect.localEulerAngles = Vector3.zero;
            rect.localScale = Vector3.one;
        }
    }
}
