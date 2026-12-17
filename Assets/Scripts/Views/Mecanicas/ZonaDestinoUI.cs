using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views.Mecanicas
{
    /// <summary>
    /// Zona receptora interactiva reutilizable (canasta, tacho de reciclaje, animal u hoyo de siembra).
    /// Resalta suavemente al acercar un <see cref="ElementoArrastrableUI"/> y también acepta clic
    /// directo cuando el estudiante usa el modo accesible tocar-y-soltar.
    /// </summary>
    public sealed class ZonaDestinoUI : MonoBehaviour, IPointerClickHandler
    {
        public string Id { get; private set; }
        public bool Ocupada { get; set; }
        public RectTransform Rect => _rect != null ? _rect : (_rect = transform as RectTransform);

        public event Action<ZonaDestinoUI> OnZonaTocada;

        private RectTransform _rect;
        private Image _resaltado;
        private Color _colorResaltadoNormal = new Color(1f, 0.92f, 0.35f, 0.35f);
        private Color _colorResaltadoActivo = new Color(0.45f, 1f, 0.42f, 0.78f);
        private Vector3 _escalaBase = Vector3.one;
        private bool _resaltada;
        private bool _pulsoGuia;
        private Coroutine _animacion;

        public void Configurar(string id, Image resaltado = null, Color? colorNormal = null, Color? colorActivo = null)
        {
            Id = id;
            _rect = transform as RectTransform;
            _escalaBase = transform.localScale;
            _resaltado = resaltado;
            if (colorNormal.HasValue) _colorResaltadoNormal = colorNormal.Value;
            if (colorActivo.HasValue) _colorResaltadoActivo = colorActivo.Value;
            MostrarResaltado(false);
        }

        public void MostrarPulsoGuia(bool activo)
        {
            _pulsoGuia = activo;
            if (!activo && !_resaltada)
            {
                transform.localScale = _escalaBase;
                if (_resaltado != null) _resaltado.color = _colorResaltadoNormal;
            }
        }

        public void MostrarResaltado(bool activo)
        {
            _resaltada = activo;
            if (_resaltado != null)
            {
                _resaltado.gameObject.SetActive(activo || _pulsoGuia);
                _resaltado.color = activo ? _colorResaltadoActivo : _colorResaltadoNormal;
            }

            transform.localScale = activo ? _escalaBase * 1.08f : _escalaBase;
        }

        public bool ContienePuntoPantalla(Vector2 puntoPantalla, Camera camara = null, float margenExtra = 36f)
        {
            if (Rect == null || !gameObject.activeInHierarchy) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Rect, puntoPantalla, camara, out Vector2 local))
            {
                return false;
            }

            Rect r = Rect.rect;
            return local.x >= r.xMin - margenExtra && local.x <= r.xMax + margenExtra &&
                   local.y >= r.yMin - margenExtra && local.y <= r.yMax + margenExtra;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (Ocupada) return;
            OnZonaTocada?.Invoke(this);
        }

        public void ReproducirReboteAcierto()
        {
            if (!gameObject.activeInHierarchy) return;
            if (_animacion != null) StopCoroutine(_animacion);
            _animacion = StartCoroutine(AnimarRebote());
        }

        public void ReproducirSacudidaError()
        {
            if (!gameObject.activeInHierarchy) return;
            if (_animacion != null) StopCoroutine(_animacion);
            _animacion = StartCoroutine(AnimarSacudida());
        }

        private void Update()
        {
            if (!_pulsoGuia || _resaltada || Ocupada) return;
            if (PanelConfiguracionAccesibilidad.MovimientoReducidoActivo) return;

            float pulso = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.6f);
            transform.localScale = _escalaBase * Mathf.Lerp(0.98f, 1.05f, pulso);
            if (_resaltado != null)
            {
                _resaltado.gameObject.SetActive(true);
                Color c = _colorResaltadoNormal;
                c.a = Mathf.Lerp(0.28f, 0.72f, pulso);
                _resaltado.color = c;
            }
        }

        private IEnumerator AnimarRebote()
        {
            float dur = PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.12f : 0.38f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                float bump = 1f + Mathf.Sin(u * Mathf.PI) * 0.16f;
                transform.localScale = _escalaBase * bump;
                yield return null;
            }

            transform.localScale = _escalaBase;
            _animacion = null;
        }

        private IEnumerator AnimarSacudida()
        {
            if (PanelConfiguracionAccesibilidad.MovimientoReducidoActivo)
            {
                _animacion = null;
                yield break;
            }

            Vector2 origen = Rect.anchoredPosition;
            float t = 0f;
            while (t < 0.30f)
            {
                t += Time.unscaledDeltaTime;
                float dx = Mathf.Sin(t * 42f) * 12f * (1f - t / 0.30f);
                Rect.anchoredPosition = origen + new Vector2(dx, 0f);
                yield return null;
            }

            Rect.anchoredPosition = origen;
            _animacion = null;
        }
    }
}
