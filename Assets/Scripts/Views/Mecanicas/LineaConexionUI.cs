using UnityEngine;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views.Mecanicas
{
    /// <summary>
    /// Componente UI reutilizable que dibuja una línea gruesa y luminosa entre dos puntos
    /// locales de un contenedor (ideal para juegos de unir parejas / conectar conceptos).
    /// </summary>
    public sealed class LineaConexionUI : MonoBehaviour
    {
        private RectTransform _rect;
        private Image _imagen;
        private float _grosor = 12f;

        public static LineaConexionUI Crear(RectTransform padre, string nombre, Color color, float grosor = 12f)
        {
            GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Image), typeof(Outline));
            go.transform.SetParent(padre, false);

            LineaConexionUI linea = go.AddComponent<LineaConexionUI>();
            linea._rect = go.transform as RectTransform;
            linea._rect.anchorMin = new Vector2(0.5f, 0.5f);
            linea._rect.anchorMax = new Vector2(0.5f, 0.5f);
            linea._rect.pivot = new Vector2(0f, 0.5f);
            linea._grosor = grosor;

            linea._imagen = go.GetComponent<Image>();
            linea._imagen.color = color;
            linea._imagen.raycastTarget = false;

            Outline borde = go.GetComponent<Outline>();
            borde.effectColor = new Color(0.18f, 0.12f, 0.04f, 0.45f);
            borde.effectDistance = new Vector2(2f, -2f);
            return linea;
        }

        public void ActualizarExtremos(Vector2 inicioLocal, Vector2 finLocal)
        {
            if (_rect == null) return;
            Vector2 delta = finLocal - inicioLocal;
            float distancia = delta.magnitude;
            float angulo = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

            _rect.anchoredPosition = inicioLocal;
            _rect.sizeDelta = new Vector2(Mathf.Max(6f, distancia), _grosor);
            _rect.localEulerAngles = new Vector3(0f, 0f, angulo);
        }

        public void EstablecerColor(Color color)
        {
            if (_imagen != null) _imagen.color = color;
        }
    }
}
