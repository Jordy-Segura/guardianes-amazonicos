using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views.Mecanicas
{
    /// <summary>
    /// Componente UI reutilizable que permite arrastrar y soltar elementos hacia una
    /// <see cref="ZonaDestinoUI"/>, e incluye modo accesible «tocar para elegir y tocar destino»
    /// para estudiantes que prefieren o necesitan clics en lugar de arrastre continuo.
    /// </summary>
    public sealed class ElementoArrastrableUI : MonoBehaviour,
        IBeginDragHandler, IDragHandler, IEndDragHandler,
        IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public string Id { get; private set; }
        public int IndiceOpcion { get; private set; }
        public bool EsCorrecto { get; private set; }
        public bool Bloqueado { get; set; }
        public bool SeleccionadoPorToque { get; private set; }

        public event Action<ElementoArrastrableUI> OnInicioArrastre;
        public event Action<ElementoArrastrableUI, Vector2> OnArrastrando;
        public event Action<ElementoArrastrableUI, PointerEventData> OnSoltado;
        public event Action<ElementoArrastrableUI> OnTocado;

        private RectTransform _rect;
        private RectTransform _capaArrastre;
        private Transform _padreOriginal;
        private int _siblingOriginal;
        private Vector2 _posicionOriginal;
        private Vector3 _escalaBase = Vector3.one;
        private CanvasGroup _grupo;
        private Image _haloSeleccion;
        private Coroutine _rutinaRetorno;
        private bool _arrastrando;
        private float _faseFlotacion;
        private bool _flotarSuave = true;

        public void Configurar(
            string id,
            int indiceOpcion,
            bool esCorrecto,
            RectTransform capaArrastre,
            Image haloSeleccion = null,
            bool flotarSuave = true)
        {
            Id = id;
            IndiceOpcion = indiceOpcion;
            EsCorrecto = esCorrecto;
            _capaArrastre = capaArrastre;
            _haloSeleccion = haloSeleccion;
            _flotarSuave = flotarSuave;

            _rect = transform as RectTransform;
            _padreOriginal = transform.parent;
            _siblingOriginal = transform.GetSiblingIndex();
            _posicionOriginal = _rect != null ? _rect.anchoredPosition : Vector2.zero;
            _escalaBase = transform.localScale;
            _faseFlotacion = UnityEngine.Random.Range(0f, Mathf.PI * 2f);

            _grupo = GetComponent<CanvasGroup>();
            if (_grupo == null) _grupo = gameObject.AddComponent<CanvasGroup>();

            MarcarSeleccionToque(false);
        }

        public void ActualizarOrigenActual()
        {
            if (_rect == null) _rect = transform as RectTransform;
            _padreOriginal = transform.parent;
            _siblingOriginal = transform.GetSiblingIndex();
            _posicionOriginal = _rect.anchoredPosition;
        }

        public void MarcarSeleccionToque(bool activo)
        {
            SeleccionadoPorToque = activo;
            if (_haloSeleccion != null) _haloSeleccion.gameObject.SetActive(activo);
            if (!_arrastrando)
            {
                transform.localScale = activo ? _escalaBase * 1.10f : _escalaBase;
            }
        }

        private void Update()
        {
            if (!_flotarSuave || _arrastrando || Bloqueado || _rutinaRetorno != null || _rect == null) return;
            if (PanelConfiguracionAccesibilidad.MovimientoReducidoActivo) return;

            float dy = Mathf.Sin(Time.unscaledTime * 2.2f + _faseFlotacion) * 4.5f;
            _rect.anchoredPosition = _posicionOriginal + new Vector2(0f, dy);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (Bloqueado || _arrastrando) return;
            transform.localScale = _escalaBase * (SeleccionadoPorToque ? 1.13f : 1.07f);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (Bloqueado || _arrastrando) return;
            transform.localScale = SeleccionadoPorToque ? _escalaBase * 1.10f : _escalaBase;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (Bloqueado || _arrastrando) return;
            OnTocado?.Invoke(this);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (Bloqueado || _rect == null) return;
            if (_rutinaRetorno != null)
            {
                StopCoroutine(_rutinaRetorno);
                _rutinaRetorno = null;
            }

            _arrastrando = true;
            _grupo.blocksRaycasts = false;
            _grupo.alpha = 0.96f;

            if (_capaArrastre != null && transform.parent != _capaArrastre)
            {
                Vector3 posMundo = _rect.position;
                transform.SetParent(_capaArrastre, true);
                _rect.position = posMundo;
            }
            transform.SetAsLastSibling();
            transform.localScale = _escalaBase * 1.14f;

            OnInicioArrastre?.Invoke(this);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_arrastrando || _rect == null) return;
            RectTransform refPadre = transform.parent as RectTransform;
            if (refPadre != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    refPadre, eventData.position, eventData.pressEventCamera, out Vector2 puntoLocal))
            {
                _rect.localPosition = puntoLocal;
            }

            OnArrastrando?.Invoke(this, eventData.position);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_arrastrando) return;
            _arrastrando = false;
            _grupo.blocksRaycasts = true;
            _grupo.alpha = 1f;

            OnSoltado?.Invoke(this, eventData);
        }

        /// <summary>Devuelve el elemento suavemente con efecto elástico a su posición de origen.</summary>
        public void VolverAOrigenSuave(bool conSacudida = false)
        {
            if (!gameObject.activeInHierarchy || _rect == null)
            {
                RestaurarInmediato();
                return;
            }

            if (_rutinaRetorno != null) StopCoroutine(_rutinaRetorno);
            _rutinaRetorno = StartCoroutine(AnimarRetorno(conSacudida));
        }

        public void RestaurarInmediato()
        {
            if (_rutinaRetorno != null)
            {
                StopCoroutine(_rutinaRetorno);
                _rutinaRetorno = null;
            }

            if (_padreOriginal != null && transform.parent != _padreOriginal)
            {
                transform.SetParent(_padreOriginal, false);
                transform.SetSiblingIndex(_siblingOriginal);
            }

            if (_rect != null) _rect.anchoredPosition = _posicionOriginal;
            transform.localScale = _escalaBase;
            transform.localEulerAngles = Vector3.zero;
            if (_grupo != null)
            {
                _grupo.blocksRaycasts = true;
                _grupo.alpha = 1f;
            }
            MarcarSeleccionToque(false);
        }

        private IEnumerator AnimarRetorno(bool conSacudida)
        {
            if (conSacudida && !PanelConfiguracionAccesibilidad.MovimientoReducidoActivo)
            {
                Vector3 posBase = _rect.localPosition;
                float ts = 0f;
                while (ts < 0.24f)
                {
                    ts += Time.unscaledDeltaTime;
                    float dx = Mathf.Sin(ts * 48f) * 14f * (1f - ts / 0.24f);
                    _rect.localPosition = posBase + new Vector3(dx, 0f, 0f);
                    yield return null;
                }
            }

            Vector3 inicioMundo = _rect.position;
            if (_padreOriginal != null && transform.parent != _padreOriginal)
            {
                transform.SetParent(_padreOriginal, true);
                transform.SetSiblingIndex(_siblingOriginal);
                _rect.position = inicioMundo;
            }

            Vector2 inicioLocal = _rect.anchoredPosition;
            Vector3 escalaInicio = transform.localScale;
            float dur = PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.08f : 0.28f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                float ease = 1f - (1f - u) * (1f - u) * (1f - u);
                _rect.anchoredPosition = Vector2.Lerp(inicioLocal, _posicionOriginal, ease);
                transform.localScale = Vector3.Lerp(escalaInicio, _escalaBase, ease);
                yield return null;
            }

            _rect.anchoredPosition = _posicionOriginal;
            transform.localScale = _escalaBase;
            transform.localEulerAngles = Vector3.zero;
            MarcarSeleccionToque(false);
            _rutinaRetorno = null;
        }
    }
}
