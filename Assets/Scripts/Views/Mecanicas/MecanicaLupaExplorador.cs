using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views.Mecanicas
{
    /// <summary>
    /// Minijuego creativo para Nivel 1 · Escena 5 (HU-05: Identificar al jaguar).
    /// Paso 1: Explorar la selva con la lupa dorada y tocar al jaguar entre los animales.
    /// Paso 2: Formar el nombre del jaguar («JA - GUAR») tocando las sílabas en orden.
    /// Incluye lectura en voz alta y lengua de señas sincronizadas sección por sección.
    /// </summary>
    public sealed class MecanicaLupaExplorador : MecanicaRetoBase
    {
        private struct ZonaAnimal
        {
            public int indiceOpcion;
            public string nombre;
            public string claveAudioError;
            public Vector2 anchorMin;
            public Vector2 anchorMax;
            public bool esJaguar;
            public RectTransform rect;
            public Image anillo;
        }

        private static readonly string[] FICHAS_SILABAS = { "GUAR", "MO", "JA", "LO" };
        private static readonly string[] PALABRA_OBJETIVO = { "JA", "GUAR" };

        private RectTransform _tablero;
        private RectTransform _lupaRect;
        private ZonaAnimal[] _zonas;
        private TMP_Text _bannerTexto;
        private GameObject _panelSilabas;
        private TMP_Text[] _textosCasillas;
        private Image[] _fondosCasillas;
        private Button[] _botonesFichas;
        private int _pasoSilaba;
        private bool _lupaSiguiendoCursor;
        private bool _jaguarEncontrado;
        private bool _resueltoLocal;

        protected override void ConstruirMecanica()
        {
            // Marco y fotografía en relación 16:9 exacta para llenar el 100% del borde dorado sin huecos
            RedimensionarMarcoYEscena(new Vector2(856f, -158f), new Vector2(960f, 540f), marcoBloqueaRaycast: false);

            _tablero = Vista.ObtenerMarcoEscena();
            if (_tablero == null) _tablero = Vista.ObtenerMarcoContenedor();
            if (_tablero == null) return;

            DetectorMovimientoLupa detector = _tablero.gameObject.GetComponent<DetectorMovimientoLupa>();
            if (detector == null) detector = _tablero.gameObject.AddComponent<DetectorMovimientoLupa>();
            detector.Inicializar(_tablero, MoverLupaA);

            Sprite spriteAnillo = CargarProp("prop_anillo");
            _zonas = new[]
            {
                new ZonaAnimal
                {
                    indiceOpcion = 0,
                    nombre = "Mono",
                    claveAudioError = "s05_es_mono",
                    anchorMin = new Vector2(0.06f, 0.42f),
                    anchorMax = new Vector2(0.33f, 0.88f),
                    esJaguar = false
                },
                new ZonaAnimal
                {
                    indiceOpcion = 1,
                    nombre = "Jaguar",
                    claveAudioError = null,
                    anchorMin = new Vector2(0.35f, 0.14f),
                    anchorMax = new Vector2(0.67f, 0.68f),
                    esJaguar = true
                },
                new ZonaAnimal
                {
                    indiceOpcion = 2,
                    nombre = "Guacamayo",
                    claveAudioError = "s05_es_guacamayo",
                    anchorMin = new Vector2(0.71f, 0.25f),
                    anchorMax = new Vector2(0.94f, 0.88f),
                    esJaguar = false
                }
            };

            for (int i = 0; i < _zonas.Length; i++)
            {
                int idx = i;
                GameObject go = new GameObject("ZonaAnimal_" + _zonas[i].nombre, typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(_tablero, false);
                RectTransform rt = go.transform as RectTransform;
                rt.anchorMin = _zonas[i].anchorMin;
                rt.anchorMax = _zonas[i].anchorMax;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                Image hit = go.GetComponent<Image>();
                hit.color = new Color(1f, 1f, 1f, 0.004f);
                hit.raycastTarget = true;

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
                imgAnillo.color = new Color(1f, 0.92f, 0.30f, 0f);
                imgAnillo.raycastTarget = false;

                Button btn = go.GetComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => AlTocarAnimal(idx));

                HoverZona hover = go.AddComponent<HoverZona>();
                hover.Inicializar(encima =>
                {
                    if (_jaguarEncontrado || imgAnillo == null) return;
                    imgAnillo.color = encima
                        ? new Color(1f, 0.92f, 0.25f, 0.82f)
                        : new Color(1f, 0.92f, 0.30f, 0f);
                });

                _zonas[i].rect = rt;
                _zonas[i].anillo = imgAnillo;
            }

            // Lupa de explorador dorada con cristal translúcido
            GameObject lupaGo = new GameObject("LupaExplorador", typeof(RectTransform), typeof(Image));
            lupaGo.transform.SetParent(_tablero, false);
            _lupaRect = lupaGo.transform as RectTransform;
            _lupaRect.anchorMin = new Vector2(0.5f, 0.5f);
            _lupaRect.anchorMax = new Vector2(0.5f, 0.5f);
            _lupaRect.pivot = new Vector2(0.39f, 0.61f);
            _lupaRect.sizeDelta = new Vector2(182f, 182f);
            _lupaRect.anchoredPosition = new Vector2(-110f, 30f);

            Image imgLupa = lupaGo.GetComponent<Image>();
            imgLupa.sprite = CargarProp("prop_lupa_explorador");
            imgLupa.preserveAspect = true;
            imgLupa.raycastTarget = false;

            // Banner limpio sin hojas tapando el texto
            _bannerTexto = CrearBannerInstruccion(
                ContenedorMecanica,
                new Vector2(856f, -712f),
                new Vector2(960f, 64f),
                "Paso 1: Mueve la lupa por la selva y toca al JAGUAR",
                claveAudioAlTocar: "s05_paso1");

            // Panel limpio del Paso 2 (armar nombre JA - GUAR)
            ConstruirPanelSilabas();
            _panelSilabas.SetActive(false);
        }

        private void Update()
        {
            if (_lupaRect == null || _jaguarEncontrado || _lupaSiguiendoCursor) return;
            if (PanelConfiguracionAccesibilidad.MovimientoReducidoActivo) return;

            float t = Time.unscaledTime;
            _lupaRect.anchoredPosition = new Vector2(
                Mathf.Sin(t * 0.85f) * 210f,
                Mathf.Cos(t * 1.15f) * 65f);
        }

        private void MoverLupaA(Vector2 localPos)
        {
            if (_lupaRect == null || _jaguarEncontrado) return;
            _lupaSiguiendoCursor = true;
            _lupaRect.anchoredPosition = localPos;
        }

        private void AlTocarAnimal(int indice)
        {
            if (_jaguarEncontrado || _resueltoLocal || _zonas == null || indice < 0 || indice >= _zonas.Length) return;

            ZonaAnimal zona = _zonas[indice];
            if (zona.esJaguar)
            {
                _jaguarEncontrado = true;
                if (zona.anillo != null) zona.anillo.color = new Color(0.24f, 0.92f, 0.36f, 0.95f);
                if (_lupaRect != null && zona.rect != null) _lupaRect.position = zona.rect.position;
                if (Efectos != null && zona.rect != null)
                {
                    Efectos.LanzarDestellos(zona.rect, Vector2.zero, new Color(1f, 0.90f, 0.25f, 1f), 14);
                }

                string msgPaso2 = "¡Encontraste al jaguar! Paso 2: Toca las sílabas para formar JA - GUAR";
                if (_bannerTexto != null) _bannerTexto.text = msgPaso2;
                if (_panelSilabas != null) _panelSilabas.SetActive(true);
                HablarYTraducirSeccion("s05_paso2", "paso2", "Paso 2 · Formar nombre", msgPaso2);
                return;
            }

            if (zona.anillo != null) zona.anillo.color = new Color(0.92f, 0.28f, 0.22f, 0.88f);
            string aviso = "Ese es el " + zona.nombre + ". Busca al felino amarillo con manchas oscuras.";
            if (_bannerTexto != null) _bannerTexto.text = aviso;
            HablarYTraducirSeccion(zona.claveAudioError, "error", "Sigue buscando", aviso);
        }

        private void ConstruirPanelSilabas()
        {
            RectTransform prt = CrearPanelLimpio(ContenedorMecanica, "PanelRompecabezasSilabas", new Vector2(856f, -786f), new Vector2(960f, 224f));
            _panelSilabas = prt.gameObject;

            _textosCasillas = new TMP_Text[2];
            _fondosCasillas = new Image[2];
            for (int i = 0; i < 2; i++)
            {
                RectTransform slotRt = CrearPanelLimpio(prt, "CasillaSilaba_" + i, new Vector2(226f + i * 268f, -18f), new Vector2(240f, 82f), new Color(1f, 0.99f, 0.94f, 1f));
                _fondosCasillas[i] = slotRt.GetComponent<Image>();

                GameObject tGo = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
                tGo.transform.SetParent(slotRt, false);
                RectTransform trt = tGo.transform as RectTransform;
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = Vector2.zero;
                trt.offsetMax = Vector2.zero;
                TextMeshProUGUI tmp = tGo.GetComponent<TextMeshProUGUI>();
                tmp.font = Fuente;
                tmp.text = "___";
                tmp.fontSize = 38f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = new Color(0.55f, 0.45f, 0.25f, 0.85f);
                _textosCasillas[i] = tmp;
            }

            _botonesFichas = new Button[FICHAS_SILABAS.Length];
            for (int i = 0; i < FICHAS_SILABAS.Length; i++)
            {
                int idx = i;
                string silaba = FICHAS_SILABAS[i];
                Button btn = EstiloInterfazJuego.CrearBotonPildora(
                    prt,
                    "FichaSilaba_" + silaba,
                    silaba,
                    new Vector2(48f + i * 222f, -118f),
                    new Vector2(198f, 82f),
                    EstiloInterfazJuego.VarianteBoton.Dorado,
                    Fuente,
                    34f);
                btn.onClick.AddListener(() => AlTocarSilaba(idx, silaba));
                _botonesFichas[i] = btn;
            }
        }

        private void AlTocarSilaba(int indiceFicha, string silaba)
        {
            if (_resueltoLocal || !_jaguarEncontrado || _pasoSilaba >= PALABRA_OBJETIVO.Length) return;

            if (silaba == PALABRA_OBJETIVO[_pasoSilaba])
            {
                _textosCasillas[_pasoSilaba].text = silaba;
                _textosCasillas[_pasoSilaba].color = VerdeSelva;
                _fondosCasillas[_pasoSilaba].color = new Color(0.80f, 0.98f, 0.76f, 1f);
                _botonesFichas[indiceFicha].interactable = false;

                if (Efectos != null)
                {
                    Efectos.LanzarDestellos(_fondosCasillas[_pasoSilaba].rectTransform, Vector2.zero, VerdeBrillo, 10);
                }

                _pasoSilaba++;
                if (_pasoSilaba >= PALABRA_OBJETIVO.Length)
                {
                    _resueltoLocal = true;
                    string fin = "¡JA - GUAR! Encontraste al jaguar y formaste su nombre";
                    if (_bannerTexto != null) _bannerTexto.text = fin;
                    StartCoroutine(CelebrarFinal());
                }
                else
                {
                    string sig = "¡Muy bien, JA! Ahora toca la segunda sílaba para completar JA - GUAR";
                    if (_bannerTexto != null) _bannerTexto.text = sig;
                    HablarYTraducirSeccion("s05_silaba_ja_ok", "paso2", "Paso 2 · Siguiente sílaba", sig);
                }
                return;
            }

            string pista = _pasoSilaba == 0
                ? "¡Casi! El nombre del jaguar empieza con la sílaba JA"
                : "¡Casi! Después de JA sigue la sílaba GUAR para formar JA-GUAR";
            if (_bannerTexto != null) _bannerTexto.text = pista;
            HablarYTraducirSeccion(_pasoSilaba == 0 ? "s05_err_silaba1" : "s05_err_silaba2", "pista", "Pista de sílabas", pista);
            StartCoroutine(SacudirBoton(_botonesFichas[indiceFicha].transform as RectTransform));
        }

        private IEnumerator SacudirBoton(RectTransform rt)
        {
            if (rt == null || PanelConfiguracionAccesibilidad.MovimientoReducidoActivo) yield break;
            Vector2 origen = rt.anchoredPosition;
            float t = 0f;
            while (t < 0.25f)
            {
                t += Time.unscaledDeltaTime;
                rt.anchoredPosition = origen + new Vector2(Mathf.Sin(t * 45f) * 10f * (1f - t / 0.25f), 0f);
                yield return null;
            }
            rt.anchoredPosition = origen;
        }

        private IEnumerator CelebrarFinal()
        {
            yield return new WaitForSecondsRealtime(PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.2f : 0.65f);
            CompletarReto(Configuracion.IndiceCorrecto);
        }

        private sealed class DetectorMovimientoLupa : MonoBehaviour, IPointerMoveHandler, IPointerEnterHandler
        {
            private RectTransform _tablero;
            private System.Action<Vector2> _alMover;
            public void Inicializar(RectTransform tablero, System.Action<Vector2> alMover) { _tablero = tablero; _alMover = alMover; }
            public void OnPointerEnter(PointerEventData e) => Reportar(e);
            public void OnPointerMove(PointerEventData e) => Reportar(e);
            private void Reportar(PointerEventData e)
            {
                if (_tablero != null && _alMover != null &&
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(_tablero, e.position, e.enterEventCamera, out Vector2 loc))
                {
                    _alMover(loc);
                }
            }
        }

        private sealed class HoverZona : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            private System.Action<bool> _cb;
            public void Inicializar(System.Action<bool> cb) => _cb = cb;
            public void OnPointerEnter(PointerEventData e) => _cb?.Invoke(true);
            public void OnPointerExit(PointerEventData e) => _cb?.Invoke(false);
        }
    }
}
