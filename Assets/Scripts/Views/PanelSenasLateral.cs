using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace GuardianesAmazonicos.Views
{
    /// <summary>
    /// Panel lateral izquierdo de Lengua de Señas Ecuatoriana (LSEC).
    /// Al activarse, aparece en el costado izquierdo (reemplazando temporalmente al personaje guía
    /// y su globo de texto sin tapar ni bloquear el área de juego a la derecha) y actualiza
    /// dinámicamente el video de señas y el subtítulo de ayuda sección por sección.
    /// </summary>
    public sealed class PanelSenasLateral : MonoBehaviour
    {
        private const string MENSAJE_PENDIENTE =
            "Video en lengua de señas en preparación para esta sección.";

        private readonly ControladorVideoSenas _controlador = new ControladorVideoSenas();
        private GameObject _panelRaiz;
        private RawImage _pantalla;
        private VideoPlayer _reproductor;
        private TMP_Text _tituloSeccion;
        private TMP_Text _textoSubtitulo;
        private TMP_Text _textoEstado;
        private Button _botonRepetir;
        private Button _botonCerrar;
        private RenderTexture _renderTexturePropia;
        private string _archivoActual;
        private Action _alCerrar;

        public bool EstaVisible => _panelRaiz != null && _panelRaiz.activeSelf;

        public static PanelSenasLateral Crear(RectTransform raizCanvas, TMP_FontAsset fuente, Action alCerrar)
        {
            if (raizCanvas == null) return null;

            GameObject go = new GameObject("PanelSenasLateralLSEC", typeof(RectTransform), typeof(Image), typeof(PanelSenasLateral));
            go.transform.SetParent(raizCanvas, false);

            // Capa por encima de la actividad, pero SIN fondo oscuro que bloquee el juego a la derecha
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 26;
            go.AddComponent<GraphicRaycaster>();

            RectTransform rt = go.transform as RectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(22f, -132f);
            rt.sizeDelta = new Vector2(786f, 922f);

            Image marco = go.GetComponent<Image>();
            Sprite spriteMarco = Resources.Load<Sprite>("UI/Sprites/TarjetaRespuesta");
            if (spriteMarco == null) spriteMarco = Resources.Load<Sprite>("UI/PanelModalJuego");
            marco.sprite = spriteMarco;
            marco.type = spriteMarco != null ? Image.Type.Sliced : Image.Type.Simple;
            marco.color = new Color(1f, 0.985f, 0.93f, 0.99f);
            marco.raycastTarget = true;

            PanelSenasLateral panel = go.GetComponent<PanelSenasLateral>();
            panel.ConstruirContenido(rt, EstiloInterfazJuego.ResolverFuenteOficial(fuente), alCerrar);
            go.SetActive(false);
            return panel;
        }

        private void ConstruirContenido(RectTransform contenedor, TMP_FontAsset fuente, Action alCerrar)
        {
            _panelRaiz = contenedor.gameObject;
            _alCerrar = alCerrar;

            // Encabezado verde con título y sección actual
            GameObject headerGo = new GameObject("EncabezadoSenas", typeof(RectTransform), typeof(Image));
            headerGo.transform.SetParent(contenedor, false);
            RectTransform hrt = ConfigurarTopLeft(headerGo.transform as RectTransform, new Vector2(24f, -20f), new Vector2(738f, 56f));
            headerGo.GetComponent<Image>().color = new Color(0.11f, 0.48f, 0.26f, 1f);

            GameObject titGo = new GameObject("TituloSeccion", typeof(RectTransform), typeof(TextMeshProUGUI));
            titGo.transform.SetParent(hrt, false);
            RectTransform trt = titGo.transform as RectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(18f, 4f);
            trt.offsetMax = new Vector2(-18f, -4f);
            _tituloSeccion = titGo.GetComponent<TextMeshProUGUI>();
            _tituloSeccion.font = fuente;
            _tituloSeccion.text = "Lengua de Señas (LSEC) · Instrucción";
            _tituloSeccion.fontSize = 24f;
            _tituloSeccion.fontSizeMin = 17f;
            _tituloSeccion.fontSizeMax = 24f;
            _tituloSeccion.enableAutoSizing = true;
            _tituloSeccion.fontStyle = FontStyles.Bold;
            _tituloSeccion.alignment = TextAlignmentOptions.Center;
            _tituloSeccion.color = Color.white;
            _tituloSeccion.raycastTarget = false;

            // Contenedor cuadrado del video Full HD (1080x1080 -> sin barras negras!)
            GameObject videoMarco = new GameObject("MarcoVideoLSEC", typeof(RectTransform), typeof(Image));
            videoMarco.transform.SetParent(contenedor, false);
            RectTransform vrt = ConfigurarTopLeft(videoMarco.transform as RectTransform, new Vector2(36f, -86f), new Vector2(714f, 640f));
            videoMarco.GetComponent<Image>().color = new Color(0.08f, 0.24f, 0.19f, 1f);

            GameObject rawGo = new GameObject("PantallaVideoLSEC", typeof(RectTransform), typeof(RawImage));
            rawGo.transform.SetParent(vrt, false);
            RectTransform rrt = rawGo.transform as RectTransform;
            rrt.anchorMin = Vector2.zero;
            rrt.anchorMax = Vector2.one;
            rrt.offsetMin = new Vector2(6f, 6f);
            rrt.offsetMax = new Vector2(-6f, -6f);
            _pantalla = rawGo.GetComponent<RawImage>();
            _pantalla.color = Color.white;
            _pantalla.raycastTarget = false;

            // RenderTexture dedicada en alta nitidez Full HD (1080x968)
            _renderTexturePropia = new RenderTexture(1080, 968, 0, RenderTextureFormat.ARGB32)
            {
                name = "LSEC_Lateral_FullHD_RT",
                filterMode = FilterMode.Bilinear,
                anisoLevel = 4
            };
            _renderTexturePropia.Create();
            _pantalla.texture = _renderTexturePropia;

            _reproductor = rawGo.AddComponent<VideoPlayer>();
            _reproductor.playOnAwake = false;
            _reproductor.renderMode = VideoRenderMode.RenderTexture;
            _reproductor.targetTexture = _renderTexturePropia;
            _reproductor.audioOutputMode = VideoAudioOutputMode.None;
            _reproductor.isLooping = true;
            _reproductor.aspectRatio = VideoAspectRatio.FitInside;

            // Estado pendiente (solo visible si falta un video)
            GameObject estGo = new GameObject("EstadoVideo", typeof(RectTransform), typeof(TextMeshProUGUI));
            estGo.transform.SetParent(vrt, false);
            RectTransform ert = estGo.transform as RectTransform;
            ert.anchorMin = Vector2.zero;
            ert.anchorMax = Vector2.one;
            ert.offsetMin = new Vector2(24f, 24f);
            ert.offsetMax = new Vector2(-24f, -24f);
            _textoEstado = estGo.GetComponent<TextMeshProUGUI>();
            _textoEstado.font = fuente;
            _textoEstado.text = string.Empty;
            _textoEstado.fontSize = 24f;
            _textoEstado.alignment = TextAlignmentOptions.Center;
            _textoEstado.color = Color.white;
            _textoEstado.raycastTarget = false;

            // Subtítulo claro con lo que se está interpretando en la sección actual
            GameObject subBg = new GameObject("CajaSubtitulo", typeof(RectTransform), typeof(Image));
            subBg.transform.SetParent(contenedor, false);
            RectTransform sbrt = ConfigurarTopLeft(subBg.transform as RectTransform, new Vector2(28f, -736f), new Vector2(730f, 94f));
            subBg.GetComponent<Image>().color = new Color(1f, 0.96f, 0.80f, 1f);

            GameObject subGo = new GameObject("TextoSubtitulo", typeof(RectTransform), typeof(TextMeshProUGUI));
            subGo.transform.SetParent(sbrt, false);
            RectTransform srt = subGo.transform as RectTransform;
            srt.anchorMin = Vector2.zero;
            srt.anchorMax = Vector2.one;
            srt.offsetMin = new Vector2(16f, 8f);
            srt.offsetMax = new Vector2(-16f, -8f);
            _textoSubtitulo = subGo.GetComponent<TextMeshProUGUI>();
            _textoSubtitulo.font = fuente;
            _textoSubtitulo.text = string.Empty;
            _textoSubtitulo.fontSize = 22f;
            _textoSubtitulo.fontSizeMin = 15f;
            _textoSubtitulo.fontSizeMax = 22f;
            _textoSubtitulo.enableAutoSizing = true;
            _textoSubtitulo.fontStyle = FontStyles.Bold;
            _textoSubtitulo.alignment = TextAlignmentOptions.Center;
            _textoSubtitulo.color = EstiloInterfazJuego.TintaOscura;
            _textoSubtitulo.raycastTarget = false;

            // Botones inferiores: Repetir (dorado) y Cerrar (rojo)
            _botonRepetir = EstiloInterfazJuego.CrearBotonPildora(
                contenedor,
                "BotonRepetirSenas",
                "REPETIR SEÑAS",
                new Vector2(44f, -842f),
                new Vector2(328f, 62f),
                EstiloInterfazJuego.VarianteBoton.Dorado,
                fuente,
                22f);
            _botonRepetir.onClick.AddListener(Repetir);

            _botonCerrar = EstiloInterfazJuego.CrearBotonPildora(
                contenedor,
                "BotonCerrarSenasLateral",
                "CERRAR",
                new Vector2(414f, -842f),
                new Vector2(328f, 62f),
                EstiloInterfazJuego.VarianteBoton.Rojo,
                fuente,
                22f);
            _botonCerrar.onClick.AddListener(() => _alCerrar?.Invoke());
        }

        public void Mostrar(string archivoVideo, string nombreSeccion, string textoSeccion)
        {
            if (_panelRaiz == null) return;
            _panelRaiz.SetActive(true);
            _panelRaiz.transform.SetAsLastSibling();
            ActualizarSeccion(archivoVideo, nombreSeccion, textoSeccion);
        }

        public void ActualizarSeccion(string archivoVideo, string nombreSeccion, string textoSeccion)
        {
            if (_tituloSeccion != null)
            {
                string sec = string.IsNullOrWhiteSpace(nombreSeccion) ? "Actividad" : nombreSeccion;
                _tituloSeccion.text = "Lengua de Señas (LSEC) · " + sec;
            }

            if (_textoSubtitulo != null)
            {
                _textoSubtitulo.text = textoSeccion ?? string.Empty;
            }

            if (!string.IsNullOrWhiteSpace(archivoVideo) && _panelRaiz != null && _panelRaiz.activeSelf)
            {
                bool mismoArchivo = string.Equals(_archivoActual, archivoVideo, StringComparison.OrdinalIgnoreCase);
                _archivoActual = archivoVideo;
                if (!mismoArchivo || (_reproductor != null && !_reproductor.isPlaying))
                {
                    _controlador.PrepararYReproducir(
                        _reproductor, _pantalla, _textoEstado, _botonRepetir,
                        archivoVideo, MENSAJE_PENDIENTE);
                }
            }
        }

        public void Repetir()
        {
            if (_reproductor == null || string.IsNullOrWhiteSpace(_archivoActual)) return;
            _reproductor.Stop();
            _controlador.PrepararYReproducir(
                _reproductor, _pantalla, _textoEstado, _botonRepetir,
                _archivoActual, MENSAJE_PENDIENTE);
        }

        public void Ocultar()
        {
            _controlador.Detener(_reproductor, _pantalla);
            _archivoActual = null;
            if (_panelRaiz != null) _panelRaiz.SetActive(false);
        }

        private void OnDestroy()
        {
            _controlador.Detener(_reproductor, _pantalla);
            if (_renderTexturePropia != null)
            {
                _renderTexturePropia.Release();
                Destroy(_renderTexturePropia);
                _renderTexturePropia = null;
            }
        }

        private static RectTransform ConfigurarTopLeft(RectTransform rt, Vector2 pos, Vector2 tam)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = tam;
            return rt;
        }
    }
}
