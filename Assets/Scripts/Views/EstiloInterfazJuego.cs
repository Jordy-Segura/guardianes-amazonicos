using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views
{
    /// <summary>
    /// Fábrica reutilizable de paneles y botones con el estilo visual oficial de
    /// Guardianes Amazónicos (marco dorado con hojas amazónicas y botones cápsula brillantes).
    /// Compartida por Configuración, Confirmación de Salida y futuros modales.
    /// </summary>
    public static class EstiloInterfazJuego
    {
        public enum VarianteBoton
        {
            Verde,
            Rojo,
            Dorado
        }

        private const string RUTA_PANEL_MODAL = "UI/PanelModalJuego";
        private const string RUTA_BOTON_VERDE = "UI/BotonPildoraVerde";
        private const string RUTA_BOTON_ROJO = "UI/BotonPildoraRoja";
        private const string RUTA_BOTON_DORADO = "UI/BotonPildoraDorada";
        private const string RUTA_FUENTE_OFICIAL = "Fonts & Materials/LiberationSans SDF";

        public static readonly Color FondoOscurecido = new Color(0.03f, 0.12f, 0.08f, 0.72f);
        public static readonly Color TintaOscura = new Color32(0x24, 0x1B, 0x0E, 0xFF);
        public static readonly Color TintaSuave = new Color32(0x3B, 0x33, 0x26, 0xFF);
        public static readonly Color VerdeRespaldo = new Color(0.16f, 0.56f, 0.22f, 1f);
        public static readonly Color RojoRespaldo = new Color(0.80f, 0.24f, 0.18f, 1f);
        public static readonly Color DoradoRespaldo = new Color(0.92f, 0.68f, 0.14f, 1f);

        private static Sprite _panelModal;
        private static Sprite _botonVerde;
        private static Sprite _botonRojo;
        private static Sprite _botonDorado;
        private static TMP_FontAsset _fuenteOficial;

        /// <summary>Devuelve siempre la tipografía oficial unificada del juego (LiberationSans SDF).</summary>
        public static TMP_FontAsset ResolverFuenteOficial(TMP_FontAsset preferida = null)
        {
            if (_fuenteOficial == null)
            {
                _fuenteOficial = Resources.Load<TMP_FontAsset>(RUTA_FUENTE_OFICIAL);
            }

            if (_fuenteOficial != null) return _fuenteOficial;
            return preferida != null ? preferida : TMP_Settings.defaultFontAsset;
        }

        public static GameObject CrearContenedorModal(
            RectTransform raiz,
            string nombrePanel,
            string nombreTarjeta,
            Vector2 tamanoTarjeta,
            int ordenCapa,
            out RectTransform tarjetaRect)
        {
            GameObject panelGo = new GameObject(nombrePanel, typeof(RectTransform), typeof(Image));
            panelGo.transform.SetParent(raiz, false);
            RectTransform panel = panelGo.transform as RectTransform;
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = Vector2.one;
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;

            if (ordenCapa > 0)
            {
                Canvas canvasModal = panelGo.AddComponent<Canvas>();
                canvasModal.overrideSorting = true;
                canvasModal.sortingOrder = ordenCapa;
                panelGo.AddComponent<GraphicRaycaster>();
            }

            Image fondo = panelGo.GetComponent<Image>();
            fondo.color = FondoOscurecido;
            fondo.raycastTarget = true;

            GameObject tarjetaGo = new GameObject(nombreTarjeta, typeof(RectTransform), typeof(Image));
            tarjetaGo.transform.SetParent(panel, false);
            tarjetaRect = tarjetaGo.transform as RectTransform;
            tarjetaRect.anchorMin = new Vector2(0.5f, 0.5f);
            tarjetaRect.anchorMax = new Vector2(0.5f, 0.5f);
            tarjetaRect.pivot = new Vector2(0.5f, 0.5f);
            tarjetaRect.anchoredPosition = Vector2.zero;
            tarjetaRect.sizeDelta = tamanoTarjeta;

            Image imgTarjeta = tarjetaGo.GetComponent<Image>();
            Sprite spriteMarco = CargarPanelModal();
            if (spriteMarco != null)
            {
                imgTarjeta.sprite = spriteMarco;
                imgTarjeta.type = Image.Type.Sliced;
                imgTarjeta.color = Color.white;
            }
            else
            {
                imgTarjeta.color = new Color(1f, 0.972f, 0.91f, 1f);
            }

            return panelGo;
        }

        public static Button CrearBotonPildora(
            RectTransform padre,
            string nombre,
            string etiqueta,
            Vector2 pos,
            Vector2 tamano,
            VarianteBoton variante,
            TMP_FontAsset fuente,
            float tamanoTexto = 26f)
        {
            GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(padre, false);
            RectTransform rect = go.transform as RectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = tamano;

            Image imagen = go.GetComponent<Image>();
            Sprite spriteBoton = CargarSpriteBoton(variante);
            if (spriteBoton != null)
            {
                imagen.sprite = spriteBoton;
                imagen.type = Image.Type.Sliced;
                imagen.color = Color.white;
            }
            else
            {
                imagen.color = ColorRespaldo(variante);
            }

            imagen.raycastTarget = true;

            Button boton = go.GetComponent<Button>();
            boton.targetGraphic = imagen;

            Color colorTexto = variante == VarianteBoton.Dorado ? TintaOscura : Color.white;
            TMP_Text tmp = CrearTexto(rect, "Texto", etiqueta, Vector2.zero, tamano, tamanoTexto,
                colorTexto, TextAlignmentOptions.Center, fuente, true);

            if (variante != VarianteBoton.Dorado)
            {
                Shadow sombra = tmp.gameObject.AddComponent<Shadow>();
                sombra.effectColor = new Color(0f, 0f, 0f, 0.45f);
                sombra.effectDistance = new Vector2(0f, -2f);
            }

            return boton;
        }

        public static TMP_Text CrearTexto(
            RectTransform padre,
            string nombre,
            string texto,
            Vector2 pos,
            Vector2 tamano,
            float tamanoFuente,
            Color color,
            TextAlignmentOptions alineacion,
            TMP_FontAsset fuente,
            bool relativo = false)
        {
            GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(padre, false);
            RectTransform rect = go.transform as RectTransform;
            if (relativo)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = new Vector2(14f, 6f);
                rect.offsetMax = new Vector2(-14f, -6f);
            }
            else
            {
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = pos;
                rect.sizeDelta = tamano;
            }

            TMP_Text tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = texto;
            TMP_FontAsset fuenteFinal = ResolverFuenteOficial(fuente);
            if (fuenteFinal != null) tmp.font = fuenteFinal;
            tmp.fontSize = tamanoFuente;
            tmp.fontSizeMin = 14f;
            tmp.fontSizeMax = tamanoFuente;
            tmp.enableAutoSizing = true;
            tmp.overflowMode = TextOverflowModes.Truncate;
            tmp.color = color;
            tmp.alignment = alineacion;
            tmp.fontStyle = relativo ? FontStyles.Bold : FontStyles.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Sprite CargarPanelModal()
        {
            if (_panelModal == null) _panelModal = Resources.Load<Sprite>(RUTA_PANEL_MODAL);
            return _panelModal;
        }

        private static Sprite CargarSpriteBoton(VarianteBoton variante)
        {
            switch (variante)
            {
                case VarianteBoton.Rojo:
                    if (_botonRojo == null) _botonRojo = Resources.Load<Sprite>(RUTA_BOTON_ROJO);
                    return _botonRojo;
                case VarianteBoton.Dorado:
                    if (_botonDorado == null) _botonDorado = Resources.Load<Sprite>(RUTA_BOTON_DORADO);
                    return _botonDorado;
                default:
                    if (_botonVerde == null) _botonVerde = Resources.Load<Sprite>(RUTA_BOTON_VERDE);
                    return _botonVerde;
            }
        }

        private static Color ColorRespaldo(VarianteBoton variante)
        {
            switch (variante)
            {
                case VarianteBoton.Rojo: return RojoRespaldo;
                case VarianteBoton.Dorado: return DoradoRespaldo;
                default: return VerdeRespaldo;
            }
        }
    }
}
