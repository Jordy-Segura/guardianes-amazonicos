using GuardianesAmazonicos.Models;
using GuardianesAmazonicos.Persistence;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views
{
    /// <summary>
    /// Barra de progreso visual reutilizable en la cabecera de los Niveles 1 y 2.
    /// Muestra el llenado proporcional al avance (p. ej. 5 de 12 o 5 de 10), porcentaje
    /// y la insignia meta del nivel (Hoja del Explorador en Nivel 1, Guardián de los
    /// Animales en Nivel 2) iluminada cuando se completa el nivel.
    /// </summary>
    public sealed class BarraProgresoCabecera : MonoBehaviour
    {
        private static readonly Color FondoPista = new Color(1f, 0.97f, 0.86f, 0.95f);
        private static readonly Color BordeDorado = new Color(0.95f, 0.72f, 0.14f, 1f);
        private static readonly Color RellenoVerde = new Color(0.22f, 0.74f, 0.28f, 1f);
        private static readonly Color RellenoBrillo = new Color(0.46f, 0.90f, 0.42f, 0.65f);

        private RectTransform _rectRelleno;
        private TMP_Text _textoPorcentaje;
        private Image _iconoInsigniaN1;
        private Image _iconoInsigniaN2;
        private float _anchoPista;

        public static BarraProgresoCabecera Adjuntar(RectTransform padreCabecera, TMP_FontAsset fuente)
        {
            if (padreCabecera == null) return null;
            BarraProgresoCabecera existente = padreCabecera.GetComponentInChildren<BarraProgresoCabecera>(true);
            if (existente != null) return existente;

            CompactarPlacasSuperiores(padreCabecera);

            GameObject go = new GameObject("BarraProgresoCabecera", typeof(RectTransform), typeof(BarraProgresoCabecera));
            go.transform.SetParent(padreCabecera, false);
            RectTransform rt = go.transform as RectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(594f, -88f);
            rt.sizeDelta = new Vector2(734f, 30f);

            BarraProgresoCabecera barra = go.GetComponent<BarraProgresoCabecera>();
            barra.Construir(rt, EstiloInterfazJuego.ResolverFuenteOficial(fuente));
            return barra;
        }

        private static void CompactarPlacasSuperiores(RectTransform cabecera)
        {
            RectTransform titulo = cabecera.Find("TituloNivel") as RectTransform;
            if (titulo != null)
            {
                titulo.anchoredPosition = new Vector2(titulo.anchoredPosition.x, -4f);
                titulo.sizeDelta = new Vector2(titulo.sizeDelta.x, 82f);
            }

            RectTransform progreso = cabecera.Find("Progreso") as RectTransform;
            if (progreso != null)
            {
                progreso.anchoredPosition = new Vector2(progreso.anchoredPosition.x, -6f);
                progreso.sizeDelta = new Vector2(progreso.sizeDelta.x, 78f);
            }
        }

        private void Construir(RectTransform contenedor, TMP_FontAsset fuente)
        {
            const float anchoBarra = 620f;
            const float altoBarra = 22f;
            _anchoPista = anchoBarra - 6f;

            // 1. Pista dorada redondeada
            RectTransform pista = RoundedRectangleGraphic.CrearPanelConBorde(
                contenedor,
                "PistaProgreso",
                new Vector2(0f, -4f),
                new Vector2(anchoBarra, altoBarra),
                FondoPista,
                BordeDorado,
                radio: 11f,
                grosorBorde: 3f);

            // 2. Relleno verde proporcional
            GameObject relGo = new GameObject("RellenoProgreso", typeof(RectTransform), typeof(CanvasRenderer), typeof(RoundedRectangleGraphic));
            relGo.transform.SetParent(pista, false);
            _rectRelleno = relGo.transform as RectTransform;
            _rectRelleno.anchorMin = new Vector2(0f, 0.5f);
            _rectRelleno.anchorMax = new Vector2(0f, 0.5f);
            _rectRelleno.pivot = new Vector2(0f, 0.5f);
            _rectRelleno.anchoredPosition = new Vector2(3f, 0f);
            _rectRelleno.sizeDelta = new Vector2(28f, altoBarra - 6f);
            RoundedRectangleGraphic gRel = relGo.GetComponent<RoundedRectangleGraphic>();
            gRel.color = RellenoVerde;
            gRel.RadioEsquina = 9f;
            gRel.raycastTarget = false;

            // Brillo superior sutil del relleno
            GameObject brGo = new GameObject("BrilloProgreso", typeof(RectTransform), typeof(CanvasRenderer), typeof(RoundedRectangleGraphic));
            brGo.transform.SetParent(_rectRelleno, false);
            RectTransform brRt = brGo.transform as RectTransform;
            brRt.anchorMin = new Vector2(0f, 0.52f);
            brRt.anchorMax = new Vector2(1f, 0.92f);
            brRt.offsetMin = new Vector2(4f, 0f);
            brRt.offsetMax = new Vector2(-4f, 0f);
            RoundedRectangleGraphic gBr = brGo.GetComponent<RoundedRectangleGraphic>();
            gBr.color = RellenoBrillo;
            gBr.RadioEsquina = 5f;
            gBr.raycastTarget = false;

            // 3. Texto porcentaje centrado sobre la barra
            GameObject txtGo = new GameObject("TextoPorcentaje", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(pista, false);
            RectTransform trt = txtGo.transform as RectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            _textoPorcentaje = txtGo.GetComponent<TextMeshProUGUI>();
            _textoPorcentaje.font = fuente;
            _textoPorcentaje.fontSize = 15f;
            _textoPorcentaje.fontStyle = FontStyles.Bold;
            _textoPorcentaje.alignment = TextAlignmentOptions.Center;
            _textoPorcentaje.color = EstiloInterfazJuego.TintaOscura;
            _textoPorcentaje.raycastTarget = false;

            // 4. Medallones de insignias (Nivel 1: Hoja del Explorador; Nivel 2: Guardián de los Animales)
            _iconoInsigniaN1 = CrearMedallonInsignia(contenedor, "InsigniaCabeceraN1", new Vector2(630f, 0f), "UI/InsigniaNivel1");
            _iconoInsigniaN2 = CrearMedallonInsignia(contenedor, "InsigniaCabeceraN2", new Vector2(682f, 0f), "UI/InsigniaNivel2");
        }

        private static Image CrearMedallonInsignia(RectTransform padre, string nombre, Vector2 posTopLeft, string rutaSprite)
        {
            RectTransform marco = RoundedRectangleGraphic.CrearPanelConBorde(
                padre,
                nombre,
                posTopLeft,
                new Vector2(44f, 30f),
                new Color(1f, 0.98f, 0.90f, 0.96f),
                BordeDorado,
                radio: 10f,
                grosorBorde: 2.5f);

            GameObject imgGo = new GameObject("Icono", typeof(RectTransform), typeof(Image));
            imgGo.transform.SetParent(marco, false);
            RectTransform irt = imgGo.transform as RectTransform;
            irt.anchorMin = Vector2.zero;
            irt.anchorMax = Vector2.one;
            irt.offsetMin = new Vector2(3f, 2f);
            irt.offsetMax = new Vector2(-3f, -2f);

            Image img = imgGo.GetComponent<Image>();
            img.sprite = Resources.Load<Sprite>(rutaSprite);
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        public void Actualizar(int escenaActual, int totalEscenas)
        {
            int total = Mathf.Max(1, totalEscenas);
            int actual = Mathf.Clamp(escenaActual, 0, total);
            float proporcion = Mathf.Clamp01((float)actual / total);

            if (_rectRelleno != null)
            {
                float ancho = Mathf.Max(20f, _anchoPista * proporcion);
                _rectRelleno.sizeDelta = new Vector2(ancho, _rectRelleno.sizeDelta.y);
            }

            if (_textoPorcentaje != null)
            {
                int pct = Mathf.RoundToInt(proporcion * 100f);
                _textoPorcentaje.text = pct + "%";
            }

            ActualizarEstadoInsignias(actual, total);
        }

        private void ActualizarEstadoInsignias(int actual, int total)
        {
            ProgresoEstudianteData progreso = new ServicioProgresoAventura().CargarSeguro();
            string escena = SceneManager.GetActiveScene().name;
            bool esNivel2 = total <= 10 ||
                            escena.IndexOf("HU14", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                            escena.IndexOf("HU15", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                            escena.IndexOf("HU17", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                            escena.IndexOf("HU18", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                            escena.IndexOf("HU19", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                            escena.IndexOf("HU21", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                            escena.IndexOf("HU23", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                            escena.IndexOf("ProtegerHabitat", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                            escena.IndexOf("CuidarRio", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                            escena.IndexOf("RespetarAnimales", System.StringComparison.OrdinalIgnoreCase) >= 0;

            bool tieneN1 = (progreso != null && progreso.Nivel1Completado) ||
                           esNivel2 ||
                           (!esNivel2 && actual >= total);
            bool tieneN2 = (progreso != null && progreso.Nivel2Completado) ||
                           (esNivel2 && actual >= total);

            if (_iconoInsigniaN1 != null)
            {
                _iconoInsigniaN1.color = tieneN1 ? Color.white : new Color(0.55f, 0.55f, 0.52f, 0.35f);
            }

            if (_iconoInsigniaN2 != null)
            {
                _iconoInsigniaN2.transform.parent.gameObject.SetActive(esNivel2 || tieneN2);
                _iconoInsigniaN2.color = tieneN2 ? Color.white : new Color(0.55f, 0.55f, 0.52f, 0.35f);
            }
        }
    }
}
