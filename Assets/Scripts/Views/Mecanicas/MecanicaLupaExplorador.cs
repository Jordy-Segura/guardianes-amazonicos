using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views.Mecanicas
{
    /// <summary>
    /// Mecánica creativa para Nivel 1 · Escena 5 (HU-05: Identificar al jaguar).
    /// Convierte la escena de la selva en un gran tablero interactivo de exploración
    /// con una lupa mágica que sigue el cursor/toque; el estudiante busca y toca
    /// directamente al jaguar entre los animales de la selva.
    /// </summary>
    public sealed class MecanicaLupaExplorador : MecanicaRetoBase
    {
        private struct ZonaAnimal
        {
            public int indiceOpcion;
            public string nombre;
            public Vector2 anchorMin;
            public Vector2 anchorMax;
            public bool esCorrecto;
            public RectTransform rect;
            public Image anillo;
        }

        private ZonaAnimal[] _zonas;
        private RectTransform _marcoContenedor;
        private RectTransform _lupaRect;
        private TMP_Text _bannerTexto;
        private bool _lupaSiguiendoCursor;
        private bool _resueltoLocal;

        protected override void ConstruirMecanica()
        {
            _marcoContenedor = Vista.ObtenerMarcoContenedor();
            if (_marcoContenedor == null) return;

            // Ampliar el tablero de la selva y su marco dorado juntos
            RedimensionarMarcoYEscena(new Vector2(835f, -172f), new Vector2(1005f, 676f));

            RectTransform tablero = Vista.ObtenerMarcoEscena();
            if (tablero == null) tablero = _marcoContenedor;

            // Zona interactiva que detecta movimiento de la lupa sobre toda la selva
            DetectorMovimientoLupa detector = tablero.gameObject.GetComponent<DetectorMovimientoLupa>();
            if (detector == null) detector = tablero.gameObject.AddComponent<DetectorMovimientoLupa>();
            detector.Inicializar(tablero, MoverLupaA);

            Sprite spriteAnillo = CargarProp("prop_anillo");
            _zonas = new[]
            {
                new ZonaAnimal
                {
                    indiceOpcion = 0,
                    nombre = "Mono",
                    anchorMin = new Vector2(0.05f, 0.42f),
                    anchorMax = new Vector2(0.33f, 0.89f),
                    esCorrecto = false
                },
                new ZonaAnimal
                {
                    indiceOpcion = 1,
                    nombre = "Jaguar",
                    anchorMin = new Vector2(0.35f, 0.14f),
                    anchorMax = new Vector2(0.68f, 0.67f),
                    esCorrecto = true
                },
                new ZonaAnimal
                {
                    indiceOpcion = 2,
                    nombre = "Guacamayo",
                    anchorMin = new Vector2(0.71f, 0.25f),
                    anchorMax = new Vector2(0.95f, 0.88f),
                    esCorrecto = false
                }
            };

            for (int i = 0; i < _zonas.Length; i++)
            {
                int idx = i;
                GameObject go = new GameObject("ZonaAnimal_" + _zonas[i].nombre, typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(tablero, false);
                RectTransform rt = go.transform as RectTransform;
                rt.anchorMin = _zonas[i].anchorMin;
                rt.anchorMax = _zonas[i].anchorMax;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                Image hit = go.GetComponent<Image>();
                hit.color = new Color(1f, 1f, 1f, 0.004f);
                hit.raycastTarget = true;

                // Anillo de detección suave
                GameObject anilloGo = new GameObject("AnilloDeteccion", typeof(RectTransform), typeof(Image));
                anilloGo.transform.SetParent(rt, false);
                RectTransform art = anilloGo.transform as RectTransform;
                art.anchorMin = new Vector2(0.06f, 0.06f);
                art.anchorMax = new Vector2(0.94f, 0.94f);
                art.offsetMin = Vector2.zero;
                art.offsetMax = Vector2.zero;

                Image imgAnillo = anilloGo.GetComponent<Image>();
                imgAnillo.sprite = spriteAnillo;
                imgAnillo.preserveAspect = true;
                imgAnillo.color = new Color(1f, 0.95f, 0.45f, 0.0f);
                imgAnillo.raycastTarget = false;

                Button btn = go.GetComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => AlTocarAnimal(idx));

                HoverZonaAnimal hover = go.AddComponent<HoverZonaAnimal>();
                hover.Inicializar(encima =>
                {
                    if (_resueltoLocal || imgAnillo == null) return;
                    imgAnillo.color = encima
                        ? new Color(1f, 0.92f, 0.28f, 0.85f)
                        : new Color(1f, 0.95f, 0.45f, 0.0f);
                });

                _zonas[i].rect = rt;
                _zonas[i].anillo = imgAnillo;
            }

            // Lupa de explorador sobre la selva
            GameObject lupaGo = new GameObject("LupaExplorador", typeof(RectTransform), typeof(Image));
            lupaGo.transform.SetParent(tablero, false);
            _lupaRect = lupaGo.transform as RectTransform;
            _lupaRect.anchorMin = new Vector2(0.5f, 0.5f);
            _lupaRect.anchorMax = new Vector2(0.5f, 0.5f);
            _lupaRect.pivot = new Vector2(0.39f, 0.61f); // Centro exacto del cristal de prop_lupa_explorador
            _lupaRect.sizeDelta = new Vector2(215f, 215f);
            _lupaRect.anchoredPosition = new Vector2(-120f, 40f);

            Image imgLupa = lupaGo.GetComponent<Image>();
            imgLupa.sprite = CargarProp("prop_lupa_explorador");
            imgLupa.preserveAspect = true;
            imgLupa.raycastTarget = false;

            // Banner de instrucción creativo debajo del tablero
            _bannerTexto = CrearBannerInstruccion(
                ContenedorMecanica,
                new Vector2(860f, -878f),
                new Vector2(955f, 82f),
                "Explora la selva con la lupa y toca al JAGUAR");
        }

        private void Update()
        {
            if (_lupaRect == null || _resueltoLocal || _lupaSiguiendoCursor) return;
            if (PanelConfiguracionAccesibilidad.MovimientoReducidoActivo) return;

            // Movimiento suave de invitación mientras el niño aún no mueve el cursor sobre la selva
            float t = Time.unscaledTime;
            _lupaRect.anchoredPosition = new Vector2(
                Mathf.Sin(t * 0.95f) * 230f,
                Mathf.Cos(t * 1.35f) * 85f);
        }

        private void MoverLupaA(Vector2 posicionLocalEnTablero)
        {
            if (_lupaRect == null || _resueltoLocal) return;
            _lupaSiguiendoCursor = true;
            _lupaRect.anchoredPosition = posicionLocalEnTablero;
        }

        private void AlTocarAnimal(int indiceZona)
        {
            if (_resueltoLocal || Presenter.EstaResuelto || _zonas == null || indiceZona < 0 || indiceZona >= _zonas.Length) return;

            ZonaAnimal zona = _zonas[indiceZona];
            Presenter.ReproducirPronunciacionOpcion(zona.indiceOpcion);

            if (zona.esCorrecto)
            {
                _resueltoLocal = true;
                if (zona.anillo != null) zona.anillo.color = new Color(0.28f, 0.95f, 0.38f, 0.95f);
                if (_bannerTexto != null) _bannerTexto.text = "¡Excelente! Encontraste al JAGUAR en la selva";

                if (_lupaRect != null && zona.rect != null)
                {
                    _lupaRect.position = zona.rect.position;
                }

                if (Efectos != null && zona.rect != null)
                {
                    Efectos.LanzarDestellos(zona.rect, Vector2.zero, new Color(1f, 0.90f, 0.25f, 1f), 16);
                }

                StartCoroutine(CompletarTrasBrillo(zona.indiceOpcion));
                return;
            }

            if (zona.anillo != null) zona.anillo.color = new Color(0.95f, 0.25f, 0.22f, 0.92f);
            if (_bannerTexto != null) _bannerTexto.text = "Ese es el " + zona.nombre + ". ¡Sigue buscando al jaguar con manchas!";
            ReportarError(zona.indiceOpcion);
        }

        private IEnumerator CompletarTrasBrillo(int indiceCorrecto)
        {
            float espera = PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.15f : 0.65f;
            yield return new WaitForSecondsRealtime(espera);
            CompletarReto(indiceCorrecto);
        }

        protected override void AlReintentar()
        {
            _resueltoLocal = false;
            if (_zonas != null)
            {
                for (int i = 0; i < _zonas.Length; i++)
                {
                    if (_zonas[i].anillo != null) _zonas[i].anillo.color = new Color(1f, 0.95f, 0.45f, 0f);
                }
            }
            if (_bannerTexto != null) _bannerTexto.text = "Explora la selva con la lupa y toca al JAGUAR";
        }

        private sealed class DetectorMovimientoLupa : MonoBehaviour, IPointerMoveHandler, IPointerEnterHandler
        {
            private RectTransform _tablero;
            private System.Action<Vector2> _alMover;

            public void Inicializar(RectTransform tablero, System.Action<Vector2> alMover)
            {
                _tablero = tablero;
                _alMover = alMover;
            }

            public void OnPointerEnter(PointerEventData eventData) => Reportar(eventData);
            public void OnPointerMove(PointerEventData eventData) => Reportar(eventData);

            private void Reportar(PointerEventData eventData)
            {
                if (_tablero == null || _alMover == null) return;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_tablero, eventData.position, eventData.enterEventCamera, out Vector2 local))
                {
                    _alMover(local);
                }
            }
        }

        private sealed class HoverZonaAnimal : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            private System.Action<bool> _alCambiar;
            public void Inicializar(System.Action<bool> alCambiar) => _alCambiar = alCambiar;
            public void OnPointerEnter(PointerEventData eventData) => _alCambiar?.Invoke(true);
            public void OnPointerExit(PointerEventData eventData) => _alCambiar?.Invoke(false);
        }
    }
}
