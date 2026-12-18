using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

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
            public string sufijoSenasError;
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
        private RoundedRectangleGraphic[] _fondosCasillas;
        private Button[] _botonesFichas;
        private int _pasoSilaba;
        private bool _lupaSiguiendoCursor;
        private bool _jaguarEncontrado;
        private bool _resueltoLocal;

        protected override void ConstruirMecanica()
        {
            // Marco, máscara (ImagenPrincipal) y foto (EscenaPregunta) en 16:9 exacto sin huecos
            RedimensionarMarcoYEscena(new Vector2(856f, -158f), new Vector2(960f, 540f), marcoBloqueaRaycast: false);

            _tablero = ObtenerTableroEscena();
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
                    sufijoSenasError = "es_mono",
                    anchorMin = new Vector2(0.08f, 0.44f),
                    anchorMax = new Vector2(0.32f, 0.86f),
                    esJaguar = false
                },
                new ZonaAnimal
                {
                    indiceOpcion = 1,
                    nombre = "Jaguar",
                    claveAudioError = null,
                    sufijoSenasError = null,
                    anchorMin = new Vector2(0.36f, 0.16f),
                    anchorMax = new Vector2(0.66f, 0.66f),
                    esJaguar = true
                },
                new ZonaAnimal
                {
                    indiceOpcion = 2,
                    nombre = "Guacamayo",
                    claveAudioError = "s05_es_guacamayo",
                    sufijoSenasError = "es_guacamayo",
                    anchorMin = new Vector2(0.72f, 0.28f),
                    anchorMax = new Vector2(0.93f, 0.86f),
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

                // Anillo discreto que aparece solo al seleccionar/acertar (la lupa es el indicador al explorar)
                GameObject anilloGo = new GameObject("AnilloDeteccion", typeof(RectTransform), typeof(Image));
                anilloGo.transform.SetParent(rt, false);
                RectTransform art = anilloGo.transform as RectTransform;
                art.anchorMin = new Vector2(0.5f, 0.5f);
                art.anchorMax = new Vector2(0.5f, 0.5f);
                art.pivot = new Vector2(0.5f, 0.5f);
                art.anchoredPosition = Vector2.zero;
                art.sizeDelta = new Vector2(146f, 146f);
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
                    if (_jaguarEncontrado) return;
                    LimpiarAnillosError();
                    if (imgAnillo != null)
                    {
                        imgAnillo.color = encima
                            ? new Color(1f, 0.92f, 0.25f, 0.58f)
                            : new Color(1f, 0.92f, 0.30f, 0f);
                    }
                });

                _zonas[i].rect = rt;
                _zonas[i].anillo = imgAnillo;
            }

            // Lupa dorada recortada dentro de la máscara (centro geométrico exacto del cristal: 0.3973, 0.6824)
            GameObject lupaGo = new GameObject("LupaExplorador", typeof(RectTransform), typeof(Image));
            lupaGo.transform.SetParent(_tablero, false);
            _lupaRect = lupaGo.transform as RectTransform;
            _lupaRect.anchorMin = new Vector2(0.5f, 0.5f);
            _lupaRect.anchorMax = new Vector2(0.5f, 0.5f);
            _lupaRect.pivot = new Vector2(0.3973f, 0.6824f);
            _lupaRect.sizeDelta = new Vector2(210f, 210f);
            _lupaRect.anchoredPosition = new Vector2(-110f, 20f);

            Image imgLupa = lupaGo.GetComponent<Image>();
            imgLupa.sprite = CargarProp("prop_lupa_explorador");
            imgLupa.preserveAspect = true;
            imgLupa.raycastTarget = false;

            // Banner limpio sin hojas tapando el texto (reproduce el paso actual en voz + LSEC al tocarlo)
            _bannerTexto = CrearBannerInstruccion(
                ContenedorMecanica,
                new Vector2(856f, -712f),
                new Vector2(960f, 64f),
                "Paso 1: Mueve la lupa por la selva y toca al JAGUAR");
            if (_bannerTexto != null && _bannerTexto.transform.parent != null)
            {
                GameObject bannerObj = _bannerTexto.transform.parent.gameObject;
                RoundedRectangleGraphic g = bannerObj.GetComponent<RoundedRectangleGraphic>();
                if (g != null) g.raycastTarget = true;
                Button btnBanner = bannerObj.GetComponent<Button>() ?? bannerObj.AddComponent<Button>();
                btnBanner.transition = Selectable.Transition.None;
                btnBanner.onClick.AddListener(() =>
                {
                    if (_jaguarEncontrado)
                        HablarYTraducirSeccion("s05_paso2", "paso2", "Paso 2 · Formar nombre", _bannerTexto.text);
                    else
                        HablarYTraducirSeccion("s05_paso1", null, "Instrucción", _bannerTexto.text);
                });
            }

            // Panel limpio del Paso 2 (armar nombre JA - GUAR)
            ConstruirPanelSilabas();
            _panelSilabas.SetActive(false);
        }

        private void Update()
        {
            if (_lupaRect == null || _jaguarEncontrado || _tablero == null) return;

            // Seguir 1:1 al cursor/dedo real en cada frame (incluso encima de las zonas de animales)
            if (IntentarLeerPosicionPuntero(out Vector2 posPantalla))
            {
                Canvas canvas = _tablero.GetComponentInParent<Canvas>();
                Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                    ? canvas.worldCamera
                    : null;

                if (RectTransformUtility.RectangleContainsScreenPoint(_tablero, posPantalla, cam) &&
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(_tablero, posPantalla, cam, out Vector2 loc))
                {
                    _lupaSiguiendoCursor = true;
                    _lupaRect.anchoredPosition = loc;
                    return;
                }
            }

            if (_lupaSiguiendoCursor || PanelConfiguracionAccesibilidad.MovimientoReducidoActivo) return;

            float t = Time.unscaledTime;
            _lupaRect.anchoredPosition = new Vector2(
                Mathf.Sin(t * 0.85f) * 210f,
                Mathf.Cos(t * 1.15f) * 65f);
        }

        private static bool IntentarLeerPosicionPuntero(out Vector2 posicion)
        {
#if ENABLE_INPUT_SYSTEM
            if (Pointer.current != null)
            {
                posicion = Pointer.current.position.ReadValue();
                return true;
            }
            if (Mouse.current != null)
            {
                posicion = Mouse.current.position.ReadValue();
                return true;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            posicion = Input.mousePosition;
            return true;
#endif
            posicion = Vector2.zero;
            return false;
        }

        private void MoverLupaA(Vector2 localPos)
        {
            if (_lupaRect == null || _jaguarEncontrado) return;
            _lupaSiguiendoCursor = true;
            _lupaRect.anchoredPosition = localPos;
        }

        private void LimpiarAnillosError()
        {
            if (_zonas == null) return;
            for (int i = 0; i < _zonas.Length; i++)
            {
                if (_zonas[i].esJaguar && _jaguarEncontrado) continue;
                if (_zonas[i].anillo != null)
                {
                    _zonas[i].anillo.color = new Color(1f, 0.92f, 0.30f, 0f);
                }
            }
        }

        private IEnumerator DestellarAnilloError(Image anillo)
        {
            if (anillo == null) yield break;
            float dur = 0.72f;
            float t = 0f;
            while (t < dur && !_jaguarEncontrado)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                float alfa = u < 0.35f ? 0.85f : Mathf.Lerp(0.85f, 0f, (u - 0.35f) / 0.65f);
                anillo.color = new Color(0.94f, 0.28f, 0.22f, alfa);
                yield return null;
            }
            if (!_jaguarEncontrado && anillo != null)
            {
                anillo.color = new Color(1f, 0.92f, 0.30f, 0f);
            }
        }

        private void AlTocarAnimal(int indice)
        {
            if (_jaguarEncontrado || _resueltoLocal || _zonas == null || indice < 0 || indice >= _zonas.Length) return;

            ZonaAnimal zona = _zonas[indice];
            if (zona.esJaguar)
            {
                _jaguarEncontrado = true;
                LimpiarAnillosError();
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

            LimpiarAnillosError();
            if (zona.anillo != null) StartCoroutine(DestellarAnilloError(zona.anillo));
            string aviso = "Ese es el " + zona.nombre + ". Busca al felino amarillo con manchas oscuras.";
            if (_bannerTexto != null) _bannerTexto.text = aviso;
            ReaccionarErrorSuave(aviso, zona.claveAudioError, zona.sufijoSenasError, "Sigue buscando");
        }

        private void ConstruirPanelSilabas()
        {
            RectTransform prt = CrearPanelLimpio(ContenedorMecanica, "PanelRompecabezasSilabas", new Vector2(856f, -786f), new Vector2(960f, 224f));
            _panelSilabas = prt.gameObject;

            _textosCasillas = new TMP_Text[2];
            _fondosCasillas = new RoundedRectangleGraphic[2];
            for (int i = 0; i < 2; i++)
            {
                RectTransform slotRt = CrearPanelLimpio(prt, "CasillaSilaba_" + i, new Vector2(226f + i * 268f, -18f), new Vector2(240f, 82f), new Color(1f, 0.99f, 0.94f, 1f));
                Transform relleno = slotRt.Find("Relleno");
                _fondosCasillas[i] = relleno != null ? relleno.GetComponent<RoundedRectangleGraphic>() : slotRt.GetComponent<RoundedRectangleGraphic>();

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
                if (_fondosCasillas[_pasoSilaba] != null)
                {
                    _fondosCasillas[_pasoSilaba].color = new Color(0.82f, 0.98f, 0.78f, 1f);
                }
                _botonesFichas[indiceFicha].interactable = false;

                if (Efectos != null && _fondosCasillas[_pasoSilaba] != null)
                {
                    Efectos.LanzarDestellos(_fondosCasillas[_pasoSilaba].rectTransform, Vector2.zero, VerdeBrillo, 10);
                }

                _pasoSilaba++;
                if (_pasoSilaba >= PALABRA_OBJETIVO.Length)
                {
                    _resueltoLocal = true;
                    string fin = "¡JA - GUAR! Encontraste al jaguar y formaste su nombre";
                    if (_bannerTexto != null) _bannerTexto.text = fin;
                    if (Presenter != null && RetoSeleccionView.ModoSenasActivo)
                    {
                        Presenter.NotificarSeccionSenas("acierto", "¡JA - GUAR!", fin);
                    }
                    StartCoroutine(CelebrarFinal());
                }
                else
                {
                    string sig = "¡Muy bien, JA! Ahora toca la segunda sílaba para completar JA - GUAR";
                    if (_bannerTexto != null) _bannerTexto.text = sig;
                    HablarYTraducirSeccion("s05_silaba_ja_ok", "silaba_ja_ok", "Paso 2 · Siguiente sílaba", sig);
                }
                return;
            }

            string pista = _pasoSilaba == 0
                ? "¡Casi! El nombre del jaguar empieza con la sílaba JA"
                : "¡Casi! Después de JA sigue la sílaba GUAR para formar JA-GUAR";
            if (_bannerTexto != null) _bannerTexto.text = pista;
            ReaccionarErrorSuave(pista, _pasoSilaba == 0 ? "s05_err_silaba1" : "s05_err_silaba2", _pasoSilaba == 0 ? "err_silaba1" : "err_silaba2", "Pista de sílabas");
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
