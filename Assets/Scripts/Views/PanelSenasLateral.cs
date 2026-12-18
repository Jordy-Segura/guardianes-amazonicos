using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace GuardianesAmazonicos.Views
{
    /// <summary>
    /// Panel lateral izquierdo de Lengua de Señas Ecuatoriana (LSEC).
    /// Construido con marcos vectoriales redondeados limpios (sin desbordes) y RenderTexture
    /// Full HD (1080x968). Oculta temporalmente los elementos del lado izquierdo sin bloquear
    /// el área interactiva derecha y actualiza video y subtítulo sección por sección.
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

            // Marco dorado vectorial limpio (718x918) en el costado izquierdo
            RectTransform rt = RoundedRectangleGraphic.CrearPanelConBorde(
                raizCanvas,
                "PanelSenasLateralLSEC",
                new Vector2(18f, -134f),
                new Vector2(718f, 918f),
                new Color(1f, 0.985f, 0.93f, 0.99f),
                new Color(0.95f, 0.72f, 0.14f, 1f),
                radio: 26f,
                grosorBorde: 7f);

            GameObject go = rt.gameObject;
            PanelSenasLateral panel = go.AddComponent<PanelSenasLateral>();

            Canvas canvas = go.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 28;
            go.AddComponent<GraphicRaycaster>();

            // Permitir raycast sobre el propio panel para que no atraviesen clics al fondo izquierdo
            RoundedRectangleGraphic fondo = go.GetComponent<RoundedRectangleGraphic>();
            if (fondo != null) fondo.raycastTarget = true;

            panel.ConstruirContenido(rt, EstiloInterfazJuego.ResolverFuenteOficial(fuente), alCerrar);
            go.SetActive(false);
            return panel;
        }

        private void ConstruirContenido(RectTransform contenedor, TMP_FontAsset fuente, Action alCerrar)
        {
            _panelRaiz = contenedor.gameObject;
            _alCerrar = alCerrar;

            // 1. Encabezado verde redondeado perfectamente contenido dentro del marco dorado
            RectTransform hrt = RoundedRectangleGraphic.CrearPanelConBorde(
                contenedor,
                "EncabezadoSenas",
                new Vector2(22f, -20f),
                new Vector2(674f, 50f),
                new Color(0.11f, 0.48f, 0.26f, 1f),
                new Color(0.08f, 0.36f, 0.19f, 1f),
                radio: 16f,
                grosorBorde: 2f);

            GameObject titGo = new GameObject("TituloSeccion", typeof(RectTransform), typeof(TextMeshProUGUI));
            titGo.transform.SetParent(hrt, false);
            RectTransform trt = titGo.transform as RectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(16f, 4f);
            trt.offsetMax = new Vector2(-16f, -4f);
            _tituloSeccion = titGo.GetComponent<TextMeshProUGUI>();
            _tituloSeccion.font = fuente;
            _tituloSeccion.text = "Lengua de Señas (LSEC) · Instrucción";
            _tituloSeccion.fontSize = 23f;
            _tituloSeccion.fontSizeMin = 16f;
            _tituloSeccion.fontSizeMax = 23f;
            _tituloSeccion.enableAutoSizing = true;
            _tituloSeccion.fontStyle = FontStyles.Bold;
            _tituloSeccion.alignment = TextAlignmentOptions.Center;
            _tituloSeccion.color = Color.white;
            _tituloSeccion.raycastTarget = false;

            // 2. Marco del video Full HD (674x604 = relación exacta 1080x968 -> cero barras negras)
            RectTransform vrt = RoundedRectangleGraphic.CrearPanelConBorde(
                contenedor,
                "MarcoVideoLSEC",
                new Vector2(22f, -80f),
                new Vector2(674f, 604f),
                new Color(0.08f, 0.24f, 0.19f, 1f),
                new Color(0.92f, 0.72f, 0.18f, 1f),
                radio: 18f,
                grosorBorde: 4f);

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
            _textoEstado.fontSize = 23f;
            _textoEstado.alignment = TextAlignmentOptions.Center;
            _textoEstado.color = Color.white;
            _textoEstado.raycastTarget = false;

            // 3. Caja de subtítulo redondeada bien contenida
            RectTransform sbrt = RoundedRectangleGraphic.CrearPanelConBorde(
                contenedor,
                "CajaSubtitulo",
                new Vector2(22f, -694f),
                new Vector2(674f, 126f),
                new Color(1f, 0.96f, 0.80f, 1f),
                new Color(0.90f, 0.72f, 0.24f, 1f),
                radio: 16f,
                grosorBorde: 3f);

            GameObject subGo = new GameObject("TextoSubtitulo", typeof(RectTransform), typeof(TextMeshProUGUI));
            subGo.transform.SetParent(sbrt, false);
            RectTransform srt = subGo.transform as RectTransform;
            srt.anchorMin = Vector2.zero;
            srt.anchorMax = Vector2.one;
            srt.offsetMin = new Vector2(18f, 10f);
            srt.offsetMax = new Vector2(-18f, -10f);
            _textoSubtitulo = subGo.GetComponent<TextMeshProUGUI>();
            _textoSubtitulo.font = fuente;
            _textoSubtitulo.text = string.Empty;
            _textoSubtitulo.fontSize = 21f;
            _textoSubtitulo.fontSizeMin = 15f;
            _textoSubtitulo.fontSizeMax = 21f;
            _textoSubtitulo.enableAutoSizing = true;
            _textoSubtitulo.fontStyle = FontStyles.Bold;
            _textoSubtitulo.alignment = TextAlignmentOptions.Center;
            _textoSubtitulo.color = EstiloInterfazJuego.TintaOscura;
            _textoSubtitulo.raycastTarget = false;

            // 4. Botones inferiores perfectamente centrados con margen inferior cómodo dentro del marco
            _botonRepetir = EstiloInterfazJuego.CrearBotonPildora(
                contenedor,
                "BotonRepetirSenas",
                "REPETIR SEÑAS",
                new Vector2(36f, -834f),
                new Vector2(308f, 60f),
                EstiloInterfazJuego.VarianteBoton.Dorado,
                fuente,
                21f);
            _botonRepetir.onClick.AddListener(Repetir);

            _botonCerrar = EstiloInterfazJuego.CrearBotonPildora(
                contenedor,
                "BotonCerrarSenasLateral",
                "CERRAR",
                new Vector2(374f, -834f),
                new Vector2(308f, 60f),
                EstiloInterfazJuego.VarianteBoton.Rojo,
                fuente,
                21f);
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

        private const float LIMITE_IZQ_ZONA_DERECHA = 758f;
        private const float LIMITE_DER_ZONA_DERECHA = 1898f;
        private const float CENTRO_ZONA_DERECHA = 1328f;

        /// <summary>
        /// Centra de forma matemática y sin recortes los elementos móviles de un modal
        /// (Bienvenida, Pista, Celebración o Recompensa) dentro de la mitad derecha libre
        /// [758..1898] cuando el panel lateral LSEC está visible. Oculta el personaje guía
        /// izquierdo y mantiene fijos los fondos a pantalla completa.
        /// </summary>
        public static void AjustarContenedorEnZonaDerecha(
            GameObject contenedor,
            bool desplazar,
            Dictionary<RectTransform, Vector2> cachePosiciones)
        {
            if (contenedor == null) return;
            AjustarBloqueEnZonaDerecha(new[] { contenedor }, desplazar, cachePosiciones);
        }

        /// <summary>
        /// Desplaza como un solo bloque rígido los elementos móviles de uno o más contenedores
        /// hermanos (por ejemplo Bienvenida + ImagenPresentacion en CapaBase) para mantener su
        /// alineación relativa exacta dentro de la zona derecha [758..1898].
        /// </summary>
        public static void AjustarBloqueEnZonaDerecha(
            GameObject[] contenedores,
            bool desplazar,
            Dictionary<RectTransform, Vector2> cachePosiciones)
        {
            if (contenedores == null || contenedores.Length == 0 || cachePosiciones == null) return;

            List<RectTransform> moviles = new List<RectTransform>();
            HashSet<Transform> procesados = new HashSet<Transform>();
            HashSet<Transform> contenedoresSet = new HashSet<Transform>();
            for (int c = 0; c < contenedores.Length; c++)
            {
                if (contenedores[c] != null) contenedoresSet.Add(contenedores[c].transform);
            }

            float minX = float.MaxValue;
            float maxX = float.MinValue;

            for (int c = 0; c < contenedores.Length; c++)
            {
                GameObject contenedor = contenedores[c];
                if (contenedor == null) continue;

                foreach (Transform hijo in contenedor.transform)
                {
                    if (hijo == null || !procesados.Add(hijo) || contenedoresSet.Contains(hijo)) continue;
                    string n = hijo.name;

                    if (EsFondoFijo(n)) continue;

                    if (EsPersonajeIzquierdo(n))
                    {
                        hijo.gameObject.SetActive(!desplazar);
                        continue;
                    }

                    RectTransform rt = hijo as RectTransform;
                    if (rt == null) continue;

                    float ancho = Mathf.Abs(rt.sizeDelta.x) > 1f ? Mathf.Abs(rt.sizeDelta.x) : rt.rect.width;
                    // Ignorar capas de fondo o contenedores que cubren toda la pantalla (ancho >= 1750 px)
                    if (ancho >= 1750f || (rt.anchorMin.x < 0.05f && rt.anchorMax.x > 0.95f)) continue;

                    if (!cachePosiciones.ContainsKey(rt))
                    {
                        cachePosiciones[rt] = rt.anchoredPosition;
                    }

                    Vector2 origen = cachePosiciones[rt];
                    moviles.Add(rt);

                    float bordeIzq = origen.x - rt.pivot.x * ancho;
                    float bordeDer = bordeIzq + ancho;
                    if (bordeIzq < minX) minX = bordeIzq;
                    if (bordeDer > maxX) maxX = bordeDer;
                }
            }

            if (moviles.Count == 0) return;

            float deltaX = 0f;
            if (desplazar && minX < maxX)
            {
                float centroActual = (minX + maxX) * 0.5f;
                deltaX = CENTRO_ZONA_DERECHA - centroActual;
                // Garantizar que el bloque no se corte por la derecha ni choque con el panel LSEC
                if (maxX + deltaX > LIMITE_DER_ZONA_DERECHA)
                {
                    deltaX = LIMITE_DER_ZONA_DERECHA - maxX;
                }
                if (minX + deltaX < LIMITE_IZQ_ZONA_DERECHA)
                {
                    deltaX = LIMITE_IZQ_ZONA_DERECHA - minX;
                }
            }

            for (int i = 0; i < moviles.Count; i++)
            {
                RectTransform rt = moviles[i];
                Vector2 origen = cachePosiciones[rt];
                rt.anchoredPosition = desplazar ? new Vector2(origen.x + deltaX, origen.y) : origen;
            }
        }

        private static bool EsFondoFijo(string nombre)
        {
            return nombre.IndexOf("Fondo", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   nombre.IndexOf("Resplandor", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   nombre.IndexOf("Oscurecer", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   nombre.IndexOf("Cabecera", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   nombre.IndexOf("EfectosAmbiente", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool EsPersonajeIzquierdo(string nombre)
        {
            return nombre.IndexOf("Personaje", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   nombre.IndexOf("Guardian", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   nombre.IndexOf("Explorador", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   nombre.IndexOf("Mono", StringComparison.OrdinalIgnoreCase) >= 0;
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
    }
}
