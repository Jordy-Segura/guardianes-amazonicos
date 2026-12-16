using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views.Mecanicas
{
    /// <summary>
    /// Minijuego creativo para Nivel 1 · Escena 5 (HU-05: Identificar al jaguar).
    /// Combina dos mecánicas distintas (nada de opción múltiple):
    /// Fase 1 — Escondite en la selva: apartar los arbustos de hojas tropicales hasta descubrir al jaguar.
    /// Fase 2 — Rompecabezas de sílabas: armar el nombre «JA - GUAR» ordenando fichas de sílabas.
    /// </summary>
    public sealed class MecanicaLupaExplorador : MecanicaRetoBase
    {
        private struct ArbustoEscondite
        {
            public int indiceOpcion;
            public string animal;
            public bool esJaguar;
            public Vector2 anchorMin;
            public Vector2 anchorMax;
            public RectTransform rect;
            public bool apartado;
        }

        private static readonly string[] FICHAS_SILABAS = { "GUAR", "MO", "JA", "LO" };
        private static readonly string[] PALABRA_OBJETIVO = { "JA", "GUAR" };

        private RectTransform _tablero;
        private ArbustoEscondite[] _arbustos;
        private TMP_Text _bannerTexto;
        private GameObject _panelSilabas;
        private TMP_Text[] _textosCasillas;
        private Image[] _fondosCasillas;
        private Button[] _botonesFichas;
        private int _pasoSilaba;
        private bool _jaguarEncontrado;
        private bool _resueltoLocal;

        protected override void ConstruirMecanica()
        {
            // Expandir el marco de la selva para protagonizar el juego de escondite
            RedimensionarMarcoYEscena(new Vector2(855f, -165f), new Vector2(968f, 515f), marcoBloqueaRaycast: false);

            _tablero = Vista.ObtenerMarcoEscena();
            if (_tablero == null) _tablero = Vista.ObtenerMarcoContenedor();
            if (_tablero == null) return;

            Sprite spriteArbusto = CargarProp("prop_brote_semilla");
            Sprite spriteArbol = Resources.Load<Sprite>("Mecanicas/prop_anillo");

            _arbustos = new[]
            {
                new ArbustoEscondite
                {
                    indiceOpcion = 0,
                    animal = "Mono",
                    esJaguar = false,
                    anchorMin = new Vector2(0.03f, 0.36f),
                    anchorMax = new Vector2(0.35f, 0.92f)
                },
                new ArbustoEscondite
                {
                    indiceOpcion = 1,
                    animal = "Jaguar",
                    esJaguar = true,
                    anchorMin = new Vector2(0.35f, 0.12f),
                    anchorMax = new Vector2(0.68f, 0.72f)
                },
                new ArbustoEscondite
                {
                    indiceOpcion = 2,
                    animal = "Guacamayo",
                    esJaguar = false,
                    anchorMin = new Vector2(0.68f, 0.22f),
                    anchorMax = new Vector2(0.97f, 0.90f)
                }
            };

            // Crear 3 arbustos frondosos que ocultan a los animales para el juego de escondite
            for (int i = 0; i < _arbustos.Length; i++)
            {
                int idx = i;
                GameObject go = new GameObject("ArbustoEscondite_" + i, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
                go.transform.SetParent(_tablero, false);
                RectTransform rt = go.transform as RectTransform;
                rt.anchorMin = _arbustos[i].anchorMin;
                rt.anchorMax = _arbustos[i].anchorMax;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                Image bg = go.GetComponent<Image>();
                bg.sprite = Resources.Load<Sprite>("UI/Sprites/PlacaTituloNivel");
                bg.type = bg.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
                bg.color = i == 1
                    ? new Color(0.14f, 0.56f, 0.22f, 0.96f)
                    : new Color(0.18f, 0.62f, 0.26f, 0.96f);
                bg.raycastTarget = true;

                Outline outl = go.GetComponent<Outline>();
                outl.effectColor = new Color(0.07f, 0.28f, 0.10f, 0.85f);
                outl.effectDistance = new Vector2(4f, -4f);

                // Icono de hojas/brote encima del arbusto
                if (spriteArbusto != null)
                {
                    GameObject hojaGo = new GameObject("HojasArbusto", typeof(RectTransform), typeof(Image));
                    hojaGo.transform.SetParent(rt, false);
                    RectTransform hrt = hojaGo.transform as RectTransform;
                    hrt.anchorMin = new Vector2(0.15f, 0.30f);
                    hrt.anchorMax = new Vector2(0.85f, 0.92f);
                    hrt.offsetMin = Vector2.zero;
                    hrt.offsetMax = Vector2.zero;
                    Image imgH = hojaGo.GetComponent<Image>();
                    imgH.sprite = spriteArbusto;
                    imgH.preserveAspect = true;
                    imgH.raycastTarget = false;
                }

                // Texto «¿Quién está aquí?»
                GameObject txtGo = new GameObject("TextoArbusto", typeof(RectTransform), typeof(TextMeshProUGUI));
                txtGo.transform.SetParent(rt, false);
                RectTransform trt = txtGo.transform as RectTransform;
                trt.anchorMin = new Vector2(0.06f, 0.06f);
                trt.anchorMax = new Vector2(0.94f, 0.30f);
                trt.offsetMin = Vector2.zero;
                trt.offsetMax = Vector2.zero;
                TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
                tmp.font = Fuente;
                tmp.text = "¡Toca las hojas!";
                tmp.fontSize = 23f;
                tmp.fontSizeMin = 15f;
                tmp.fontSizeMax = 23f;
                tmp.enableAutoSizing = true;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = new Color(1f, 0.97f, 0.82f, 1f);
                tmp.raycastTarget = false;

                Button btn = go.GetComponent<Button>();
                btn.onClick.AddListener(() => AlApartarArbusto(idx));

                _arbustos[i].rect = rt;
            }

            // Banner superior de instrucciones de fase
            _bannerTexto = CrearBannerInstruccion(
                ContenedorMecanica,
                new Vector2(855f, -694f),
                new Vector2(968f, 64f),
                "Paso 1: Aparta las hojas de la selva para encontrar al JAGUAR escondido");

            // Construir el panel de Rompecabezas de Sílabas (se revela en la Fase 2)
            ConstruirPanelSilabas();
            _panelSilabas.SetActive(false);
        }

        private void Update()
        {
            if (_arbustos == null || PanelConfiguracionAccesibilidad.MovimientoReducidoActivo) return;
            float t = Time.unscaledTime;
            for (int i = 0; i < _arbustos.Length; i++)
            {
                if (_arbustos[i].apartado || _arbustos[i].rect == null) continue;
                float balanceo = Mathf.Sin(t * 2.4f + i * 1.3f) * 2.5f;
                _arbustos[i].rect.localEulerAngles = new Vector3(0f, 0f, balanceo);
            }
        }

        private void AlApartarArbusto(int indice)
        {
            if (_resueltoLocal || _arbustos == null || indice < 0 || indice >= _arbustos.Length) return;
            if (_arbustos[indice].apartado) return;

            _arbustos[indice].apartado = true;
            StartCoroutine(AnimarApartarHojas(_arbustos[indice]));

            if (_arbustos[indice].esJaguar)
            {
                _jaguarEncontrado = true;
                if (Efectos != null && _tablero != null)
                {
                    Efectos.LanzarDestellos(_tablero, Vector2.zero, new Color(1f, 0.90f, 0.25f, 1f), 16);
                }
                if (_bannerTexto != null)
                {
                    _bannerTexto.text = "¡Lo encontraste! Paso 2: Toca las sílabas en orden para formar JA - GUAR";
                }
                if (_panelSilabas != null) _panelSilabas.SetActive(true);
                return;
            }

            // Descubrió otro animal: mensaje cariñoso sin castigo y sigue buscando
            Presenter.ReproducirPronunciacionOpcion(_arbustos[indice].indiceOpcion);
            if (_bannerTexto != null)
            {
                _bannerTexto.text = "¡Hola, " + _arbustos[indice].animal + "! Ese no es el jaguar. Aparta otras hojas para encontrarlo.";
            }
        }

        private IEnumerator AnimarApartarHojas(ArbustoEscondite arbusto)
        {
            RectTransform rt = arbusto.rect;
            if (rt == null) yield break;

            Button btn = rt.GetComponent<Button>();
            if (btn != null) btn.interactable = false;

            CanvasGroup cg = rt.GetComponent<CanvasGroup>();
            if (cg == null) cg = rt.gameObject.AddComponent<CanvasGroup>();

            Vector2 inicio = rt.anchoredPosition;
            Vector2 desplazamiento = arbusto.indiceOpcion == 0
                ? new Vector2(-130f, 40f)
                : (arbusto.indiceOpcion == 2 ? new Vector2(130f, 40f) : new Vector2(0f, 120f));
            float dur = PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.14f : 0.42f;
            float t = 0f;

            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                rt.anchoredPosition = inicio + desplazamiento * u;
                rt.localScale = Vector3.one * Mathf.Lerp(1f, 0.4f, u);
                cg.alpha = 1f - u;
                yield return null;
            }

            rt.gameObject.SetActive(false);
        }

        private void ConstruirPanelSilabas()
        {
            _panelSilabas = new GameObject("PanelRompecabezasSilabas", typeof(RectTransform));
            _panelSilabas.transform.SetParent(ContenedorMecanica, false);
            RectTransform prt = ConfigurarTopLeft(_panelSilabas.transform as RectTransform, new Vector2(855f, -772f), new Vector2(968f, 224f));

            // 2 casillas de palabra arriba: [ ___ ]  +  [ ___ ]
            _textosCasillas = new TMP_Text[2];
            _fondosCasillas = new Image[2];
            for (int i = 0; i < 2; i++)
            {
                GameObject slotGo = new GameObject("CasillaSilaba_" + i, typeof(RectTransform), typeof(Image), typeof(Outline));
                slotGo.transform.SetParent(prt, false);
                ConfigurarTopLeft(slotGo.transform as RectTransform, new Vector2(215f + i * 285f, -4f), new Vector2(252f, 88f));

                Image bg = slotGo.GetComponent<Image>();
                bg.sprite = Resources.Load<Sprite>("UI/Sprites/PlacaTituloNivel");
                bg.type = bg.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
                bg.color = new Color(1f, 0.98f, 0.90f, 0.98f);
                _fondosCasillas[i] = bg;

                Outline o = slotGo.GetComponent<Outline>();
                o.effectColor = BordeDorado;
                o.effectDistance = new Vector2(3f, -3f);

                GameObject tGo = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
                tGo.transform.SetParent(slotGo.transform, false);
                RectTransform trt = tGo.transform as RectTransform;
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = Vector2.zero;
                trt.offsetMax = Vector2.zero;
                TextMeshProUGUI tmp = tGo.GetComponent<TextMeshProUGUI>();
                tmp.font = Fuente;
                tmp.text = "___";
                tmp.fontSize = 42f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = new Color(0.55f, 0.45f, 0.25f, 0.85f);
                _textosCasillas[i] = tmp;
            }

            // 4 fichas de sílabas grandes y coloridas abajo
            _botonesFichas = new Button[FICHAS_SILABAS.Length];
            for (int i = 0; i < FICHAS_SILABAS.Length; i++)
            {
                int idx = i;
                string silaba = FICHAS_SILABAS[i];
                Button btn = EstiloInterfazJuego.CrearBotonPildora(
                    prt,
                    "FichaSilaba_" + silaba,
                    silaba,
                    new Vector2(44f + i * 226f, -112f),
                    new Vector2(204f, 86f),
                    EstiloInterfazJuego.VarianteBoton.Dorado,
                    Fuente,
                    36f);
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
                _fondosCasillas[_pasoSilaba].color = new Color(0.78f, 0.98f, 0.74f, 1f);
                _botonesFichas[indiceFicha].interactable = false;

                if (Efectos != null)
                {
                    Efectos.LanzarDestellos(_fondosCasillas[_pasoSilaba].rectTransform, Vector2.zero, VerdeBrillo, 10);
                }

                _pasoSilaba++;
                if (_pasoSilaba >= PALABRA_OBJETIVO.Length)
                {
                    _resueltoLocal = true;
                    if (_bannerTexto != null) _bannerTexto.text = "¡JA - GUAR! ¡Formaste su nombre y lo encontraste!";
                    StartCoroutine(CelebrarFinal());
                }
                else
                {
                    if (_bannerTexto != null) _bannerTexto.text = "¡Muy bien! Ahora toca la segunda sílaba para completar JA - GUAR";
                }
                return;
            }

            // Sílaba equivocada: pista amable instantánea sin perder lo avanzado
            if (_bannerTexto != null)
            {
                _bannerTexto.text = _pasoSilaba == 0
                    ? "¡Casi! El nombre del jaguar empieza con la sílaba JA"
                    : "¡Casi! Después de JA sigue la sílaba GUAR para formar JA-GUAR";
            }
            StartCoroutine(SacudirBoton(_botonesFichas[indiceFicha].transform as RectTransform));
        }

        private IEnumerator SacudirBoton(RectTransform rt)
        {
            if (rt == null || PanelConfiguracionAccesibilidad.MovimientoReducidoActivo) yield break;
            Vector2 origen = rt.anchoredPosition;
            float t = 0f;
            while (t < 0.28f)
            {
                t += Time.unscaledDeltaTime;
                rt.anchoredPosition = origen + new Vector2(Mathf.Sin(t * 45f) * 11f * (1f - t / 0.28f), 0f);
                yield return null;
            }
            rt.anchoredPosition = origen;
        }

        private IEnumerator CelebrarFinal()
        {
            yield return new WaitForSecondsRealtime(PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.2f : 0.65f);
            CompletarReto(Configuracion.IndiceCorrecto);
        }
    }
}
