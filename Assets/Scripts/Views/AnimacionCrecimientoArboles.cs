using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views
{
    /// <summary>
    /// Animación reutilizable de reforestación (HU-21): al responder correctamente
    /// «Sembrar árboles», hace brotar y crecer suavemente tres árboles amazónicos
    /// sobre el marco de la escena con balanceo suave de hojas y destellos de luz.
    /// </summary>
    public sealed class AnimacionCrecimientoArboles : MonoBehaviour
    {
        private const float DURACION_CRECIMIENTO = 1.15f;
        private const float RETRASO_ENTRE_ARBOLES = 0.22f;

        private static readonly Vector2[] POSICIONES_NORM =
        {
            new Vector2(0.24f, 0.14f),
            new Vector2(0.50f, 0.10f),
            new Vector2(0.76f, 0.15f)
        };

        private static readonly float[] ESCALAS_FINALES = { 0.88f, 1.06f, 0.90f };

        [SerializeField] private Sprite _spriteArbol;

        private RectTransform _contenedor;
        private RectTransform[] _arboles;
        private Coroutine _rutina;

        public void ConfigurarSprite(Sprite spriteArbol)
        {
            _spriteArbol = spriteArbol;
        }

        public void Reproducir(RectTransform marcoEscena)
        {
            if (marcoEscena == null || _spriteArbol == null) return;
            AsegurarContenedor(marcoEscena);

            if (_rutina != null) StopCoroutine(_rutina);
            _contenedor.gameObject.SetActive(true);
            _contenedor.SetAsLastSibling();

            if (PanelConfiguracionAccesibilidad.MovimientoReducidoActivo || !Application.isPlaying)
            {
                MostrarEstadoFinalInmediato();
                return;
            }

            _rutina = StartCoroutine(AnimarBroteYCrecimiento());
        }

        public void Reiniciar()
        {
            if (_rutina != null)
            {
                StopCoroutine(_rutina);
                _rutina = null;
            }

            if (_contenedor != null) _contenedor.gameObject.SetActive(false);
        }

        private void AsegurarContenedor(RectTransform marcoEscena)
        {
            if (_contenedor != null) return;

            GameObject go = new GameObject("AnimacionCrecimientoArboles", typeof(RectTransform));
            go.transform.SetParent(marcoEscena, false);
            _contenedor = go.transform as RectTransform;
            _contenedor.anchorMin = Vector2.zero;
            _contenedor.anchorMax = Vector2.one;
            _contenedor.offsetMin = Vector2.zero;
            _contenedor.offsetMax = Vector2.zero;

            Rect rect = marcoEscena.rect;
            float ancho = Mathf.Max(400f, rect.width);
            float alto = Mathf.Max(220f, rect.height);
            float tamBase = Mathf.Min(ancho * 0.36f, alto * 0.82f);

            _arboles = new RectTransform[POSICIONES_NORM.Length];
            for (int i = 0; i < POSICIONES_NORM.Length; i++)
            {
                GameObject goArbol = new GameObject("ArbolCreciente_" + i, typeof(RectTransform), typeof(Image));
                goArbol.transform.SetParent(_contenedor, false);
                RectTransform rt = goArbol.transform as RectTransform;
                rt.anchorMin = POSICIONES_NORM[i];
                rt.anchorMax = POSICIONES_NORM[i];
                rt.pivot = new Vector2(0.5f, 0.06f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(tamBase, tamBase * 1.08f);
                rt.localScale = Vector3.zero;

                Image img = goArbol.GetComponent<Image>();
                img.sprite = _spriteArbol;
                img.preserveAspect = true;
                img.raycastTarget = false;
                _arboles[i] = rt;
            }
        }

        private void MostrarEstadoFinalInmediato()
        {
            if (_arboles == null) return;
            for (int i = 0; i < _arboles.Length; i++)
            {
                if (_arboles[i] != null)
                {
                    _arboles[i].localScale = Vector3.one * ESCALAS_FINALES[i];
                    _arboles[i].localEulerAngles = Vector3.zero;
                }
            }
        }

        private IEnumerator AnimarBroteYCrecimiento()
        {
            for (int i = 0; i < _arboles.Length; i++)
            {
                if (_arboles[i] != null) _arboles[i].localScale = Vector3.zero;
            }

            float duracionTotal = DURACION_CRECIMIENTO + RETRASO_ENTRE_ARBOLES * (_arboles.Length - 1);
            float tiempo = 0f;

            while (tiempo < duracionTotal + 0.6f)
            {
                tiempo += Time.unscaledDeltaTime;
                for (int i = 0; i < _arboles.Length; i++)
                {
                    RectTransform arbol = _arboles[i];
                    if (arbol == null) continue;

                    float inicio = i * RETRASO_ENTRE_ARBOLES;
                    float u = Mathf.Clamp01((tiempo - inicio) / DURACION_CRECIMIENTO);
                    float escala = EvaluarEaseOutBack(u) * ESCALAS_FINALES[i];
                    arbol.localScale = new Vector3(escala, escala, 1f);

                    float brisa = u >= 0.8f ? Mathf.Sin((tiempo - inicio) * 3.2f + i) * 2.2f : 0f;
                    arbol.localEulerAngles = new Vector3(0f, 0f, brisa);
                }

                yield return null;
            }

            MostrarEstadoFinalInmediato();
            _rutina = null;
        }

        private static float EvaluarEaseOutBack(float t)
        {
            const float C1 = 1.70158f;
            const float C3 = C1 + 1f;
            float inv = t - 1f;
            return 1f + C3 * inv * inv * inv + C1 * inv * inv;
        }
    }
}
