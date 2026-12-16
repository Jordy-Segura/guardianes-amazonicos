using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Video;

namespace GuardianesAmazonicos.Views
{
    /// <summary>
    /// Recuadro flotante reutilizable (Picture-in-Picture) que muestra a la intérprete oficial
    /// de Lengua de Señas Ecuatoriana (LSEC) sin alterar la apariencia del Guardián ni bloquear
    /// la interacción con las preguntas, tarjetas o botones de la escena.
    /// </summary>
    public sealed class RecuadroSenasFlotante : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        private const int ANCHO_TEXTURA = 480;
        private const int ALTO_TEXTURA = 496;
        private const float ALTO_CABECERA = 44f;
        private const float MARGEN_INTERIOR = 8f;
        private const int ORDEN_CAPA = 25;

        private static readonly Vector2 POS_ACTIVIDAD = new Vector2(552f, -455f);
        private static readonly Vector2 TAM_ACTIVIDAD = new Vector2(352f, 412f);
        private static readonly Vector2 POS_BIENVENIDA = new Vector2(1492f, -555f);
        private static readonly Vector2 TAM_BIENVENIDA = new Vector2(380f, 442f);

        private static readonly Color32 COLOR_FONDO = new Color32(0x16, 0x4A, 0x36, 0xFA);
        private static readonly Color32 COLOR_CABECERA = new Color32(0x11, 0x3A, 0x2A, 0xFF);
        private static readonly Color32 COLOR_BORDE = new Color32(0xF4, 0xC6, 0x3E, 0xFF);
        private static readonly Color32 COLOR_BOTON_PAUSA = new Color32(0x28, 0x7A, 0x52, 0xFF);
        private static readonly Color32 COLOR_BOTON_CERRAR = new Color32(0xC9, 0x4A, 0x38, 0xFF);

        private const string MENSAJE_PENDIENTE =
            "El video en lengua de señas de esta actividad está pendiente de grabación.";

        private readonly ControladorVideoSenas _controladorVideo = new ControladorVideoSenas();

        private RectTransform _rect;
        private RectTransform _contenedorPadre;
        private RawImage _pantallaVideo;
        private VideoPlayer _reproductor;
        private RenderTexture _texturaVideo;
        private TMP_Text _textoEstado;
        private Button _botonPausa;
        private TMP_Text _textoBotonPausa;
        private Action _alCerrar;
        private Vector2 _desfaseArrastre;
        private bool _visible;

        public bool Visible => _visible && gameObject.activeSelf;

        /// <summary>Crea o recupera el recuadro flotante LSEC sobre el Canvas raíz de la escena.</summary>
        public static RecuadroSenasFlotante ObtenerOCrear(
            Transform referenciaEnEscena,
            TMP_FontAsset fuente,
            Action alCerrar)
        {
            RectTransform padre = ResolverContenedorCanvas(referenciaEnEscena);
            if (padre == null) return null;

            RecuadroSenasFlotante existente = padre.GetComponentInChildren<RecuadroSenasFlotante>(true);
            if (existente != null)
            {
                existente._alCerrar = alCerrar;
                return existente;
            }

            GameObject go = new GameObject("RecuadroSenasFlotanteLSEC", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(padre, false);

            RecuadroSenasFlotante recuadro = go.AddComponent<RecuadroSenasFlotante>();
            recuadro.Construir(padre, fuente, alCerrar);
            return recuadro;
        }

        public void Mostrar(string archivoVideo, bool modoBienvenida)
        {
            AplicarPosicion(modoBienvenida);
            _visible = true;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();

            bool disponible = _controladorVideo.PrepararYReproducir(
                _reproductor, _pantallaVideo, _textoEstado, _botonPausa, archivoVideo, MENSAJE_PENDIENTE);

            ActualizarEtiquetaPausa(disponible);
        }

        public void Ocultar()
        {
            if (!_visible && !gameObject.activeSelf) return;
            _visible = false;
            _controladorVideo.Detener(_reproductor, _pantallaVideo);
            gameObject.SetActive(false);
        }

        public void AlternarPausa()
        {
            if (!_visible || _reproductor == null) return;
            bool estabaReproduciendo = _reproductor.isPlaying;
            _controladorVideo.AlternarReproduccion(_reproductor, _pantallaVideo, _textoEstado);
            ActualizarEtiquetaPausa(!estabaReproduciendo);
        }

        public void OnBeginDrag(PointerEventData evento)
        {
            if (_contenedorPadre == null || _rect == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _contenedorPadre, evento.position, evento.pressEventCamera, out Vector2 puntoLocal))
            {
                Vector2 posEsquina = PuntoLocalAEsquinaSuperiorIzquierda(puntoLocal);
                _desfaseArrastre = _rect.anchoredPosition - posEsquina;
            }
        }

        public void OnDrag(PointerEventData evento)
        {
            if (_contenedorPadre == null || _rect == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _contenedorPadre, evento.position, evento.pressEventCamera, out Vector2 puntoLocal))
            {
                return;
            }

            Vector2 destino = PuntoLocalAEsquinaSuperiorIzquierda(puntoLocal) + _desfaseArrastre;
            Rect limites = _contenedorPadre.rect;
            float maxX = Mathf.Max(16f, limites.width - _rect.sizeDelta.x - 16f);
            float minY = -Mathf.Max(16f, limites.height - _rect.sizeDelta.y - 16f);

            destino.x = Mathf.Clamp(destino.x, 16f, maxX);
            destino.y = Mathf.Clamp(destino.y, minY, -16f);
            _rect.anchoredPosition = destino;
        }

        private void OnDestroy()
        {
            _controladorVideo.Detener(_reproductor, _pantallaVideo);
            if (_texturaVideo != null)
            {
                _texturaVideo.Release();
                Destroy(_texturaVideo);
                _texturaVideo = null;
            }
        }

        // ----- Construcción visual del recuadro flotante -----

        private void Construir(RectTransform padre, TMP_FontAsset fuente, Action alCerrar)
        {
            _contenedorPadre = padre;
            _alCerrar = alCerrar;
            _rect = transform as RectTransform;
            _rect.anchorMin = new Vector2(0f, 1f);
            _rect.anchorMax = new Vector2(0f, 1f);
            _rect.pivot = new Vector2(0f, 1f);

            Canvas canvasPropio = gameObject.AddComponent<Canvas>();
            canvasPropio.overrideSorting = true;
            canvasPropio.sortingOrder = ORDEN_CAPA;
            gameObject.AddComponent<GraphicRaycaster>();

            Image fondo = GetComponent<Image>();
            fondo.color = COLOR_FONDO;
            fondo.raycastTarget = true;

            Outline borde = gameObject.AddComponent<Outline>();
            borde.effectColor = COLOR_BORDE;
            borde.effectDistance = new Vector2(3f, -3f);

            Shadow sombra = gameObject.AddComponent<Shadow>();
            sombra.effectColor = new Color(0f, 0f, 0f, 0.35f);
            sombra.effectDistance = new Vector2(0f, -6f);

            ConstruirCabecera(fuente);
            ConstruirVisorVideo(fuente);

            AplicarPosicion(false);
            gameObject.SetActive(false);
        }

        private void ConstruirCabecera(TMP_FontAsset fuente)
        {
            GameObject barra = new GameObject("CabeceraSenas", typeof(RectTransform), typeof(Image));
            barra.transform.SetParent(_rect, false);
            RectTransform rectBarra = barra.transform as RectTransform;
            rectBarra.anchorMin = new Vector2(0f, 1f);
            rectBarra.anchorMax = new Vector2(1f, 1f);
            rectBarra.pivot = new Vector2(0.5f, 1f);
            rectBarra.anchoredPosition = Vector2.zero;
            rectBarra.sizeDelta = new Vector2(0f, ALTO_CABECERA);
            barra.GetComponent<Image>().color = COLOR_CABECERA;

            TMP_Text titulo = CrearTexto("TituloSenas", rectBarra, "Señas LSEC", 20f, COLOR_BORDE, fuente);
            RectTransform rectTitulo = titulo.rectTransform;
            rectTitulo.anchorMin = new Vector2(0f, 0f);
            rectTitulo.anchorMax = new Vector2(1f, 1f);
            rectTitulo.offsetMin = new Vector2(14f, 0f);
            rectTitulo.offsetMax = new Vector2(-132f, 0f);
            titulo.alignment = TextAlignmentOptions.MidlineLeft;

            _botonPausa = CrearBotonCabecera(
                "BotonPausaSenas", rectBarra, new Vector2(-54f, 0f), new Vector2(72f, 30f),
                COLOR_BOTON_PAUSA, "Pausa", fuente, out _textoBotonPausa);
            _botonPausa.onClick.AddListener(AlternarPausa);

            Button botonCerrar = CrearBotonCabecera(
                "BotonCerrarSenas", rectBarra, new Vector2(-10f, 0f), new Vector2(34f, 30f),
                COLOR_BOTON_CERRAR, "X", fuente, out _);
            botonCerrar.onClick.AddListener(SolicitarCierre);
        }

        private void ConstruirVisorVideo(TMP_FontAsset fuente)
        {
            GameObject contenedorVideo = new GameObject("VisorVideoLSEC", typeof(RectTransform), typeof(RawImage));
            contenedorVideo.transform.SetParent(_rect, false);
            RectTransform rectVideo = contenedorVideo.transform as RectTransform;
            rectVideo.anchorMin = Vector2.zero;
            rectVideo.anchorMax = Vector2.one;
            rectVideo.offsetMin = new Vector2(MARGEN_INTERIOR, MARGEN_INTERIOR);
            rectVideo.offsetMax = new Vector2(-MARGEN_INTERIOR, -(ALTO_CABECERA + 4f));

            _texturaVideo = new RenderTexture(ANCHO_TEXTURA, ALTO_TEXTURA, 0, RenderTextureFormat.ARGB32)
            {
                name = "RT_SenasFlotanteLSEC"
            };
            _texturaVideo.Create();

            _pantallaVideo = contenedorVideo.GetComponent<RawImage>();
            _pantallaVideo.texture = _texturaVideo;
            _pantallaVideo.color = Color.white;
            _pantallaVideo.raycastTarget = false;

            _reproductor = contenedorVideo.AddComponent<VideoPlayer>();
            _reproductor.playOnAwake = false;
            _reproductor.isLooping = true;
            _reproductor.renderMode = VideoRenderMode.RenderTexture;
            _reproductor.targetTexture = _texturaVideo;
            _reproductor.audioOutputMode = VideoAudioOutputMode.None;

            _textoEstado = CrearTexto("TextoEstadoLSEC", _rect, string.Empty, 18f, Color.white, fuente);
            RectTransform rectEstado = _textoEstado.rectTransform;
            rectEstado.anchorMin = Vector2.zero;
            rectEstado.anchorMax = Vector2.one;
            rectEstado.offsetMin = new Vector2(18f, 18f);
            rectEstado.offsetMax = new Vector2(-18f, -(ALTO_CABECERA + 12f));
            _textoEstado.alignment = TextAlignmentOptions.Center;
            _textoEstado.textWrappingMode = TextWrappingModes.Normal;
        }

        private void AplicarPosicion(bool modoBienvenida)
        {
            if (_rect == null) return;
            _rect.anchoredPosition = modoBienvenida ? POS_BIENVENIDA : POS_ACTIVIDAD;
            _rect.sizeDelta = modoBienvenida ? TAM_BIENVENIDA : TAM_ACTIVIDAD;
        }

        private void SolicitarCierre()
        {
            Ocultar();
            _alCerrar?.Invoke();
        }

        private void ActualizarEtiquetaPausa(bool reproduciendo)
        {
            if (_textoBotonPausa != null)
            {
                _textoBotonPausa.text = reproduciendo ? "Pausa" : "Ver";
            }
        }

        private Vector2 PuntoLocalAEsquinaSuperiorIzquierda(Vector2 puntoLocal)
        {
            Rect r = _contenedorPadre.rect;
            return new Vector2(puntoLocal.x - r.xMin, puntoLocal.y - r.yMax);
        }

        private static RectTransform ResolverContenedorCanvas(Transform referencia)
        {
            if (referencia == null) return null;
            Canvas canvas = referencia.GetComponentInParent<Canvas>();
            if (canvas != null) return canvas.rootCanvas.transform as RectTransform;
            return referencia as RectTransform;
        }

        private static Button CrearBotonCabecera(
            string nombre,
            RectTransform padre,
            Vector2 posDerecha,
            Vector2 tamano,
            Color32 colorFondo,
            string etiqueta,
            TMP_FontAsset fuente,
            out TMP_Text textoOut)
        {
            GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(padre, false);
            RectTransform r = go.transform as RectTransform;
            r.anchorMin = new Vector2(1f, 0.5f);
            r.anchorMax = new Vector2(1f, 0.5f);
            r.pivot = new Vector2(1f, 0.5f);
            r.anchoredPosition = posDerecha;
            r.sizeDelta = tamano;

            Image img = go.GetComponent<Image>();
            img.color = colorFondo;

            Button boton = go.GetComponent<Button>();
            boton.targetGraphic = img;

            textoOut = CrearTexto("Texto", r, etiqueta, 16f, Color.white, fuente);
            RectTransform rt = textoOut.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            textoOut.alignment = TextAlignmentOptions.Center;

            return boton;
        }

        private static TMP_Text CrearTexto(
            string nombre, RectTransform padre, string contenido, float tamano, Color color, TMP_FontAsset fuente)
        {
            GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(padre, false);
            TMP_Text texto = go.GetComponent<TextMeshProUGUI>();
            if (fuente != null) texto.font = fuente;
            texto.text = contenido;
            texto.fontSize = tamano;
            texto.fontStyle = FontStyles.Bold;
            texto.color = color;
            texto.overflowMode = TextOverflowModes.Truncate;
            texto.raycastTarget = false;
            return texto;
        }
    }
}
