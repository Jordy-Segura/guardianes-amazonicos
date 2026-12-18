using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views.Mecanicas
{
    /// <summary>
    /// Minijuego «Río limpio para la Tortuga Sabia» para Nivel 2 · Escena 05
    /// (HU-16: reconocer cómo mantener limpio el río).
    /// El Mono pide ayuda porque el río está lleno de basura: se tocan las botellas,
    /// fundas y latas que flotan para retirarlas (con sonido de acierto y contador),
    /// los peces muestran un aviso amable si se intentan tocar, y al retirar toda la
    /// basura el agua se aclara, los peces nadan felices y la Tortuga Sabia sonríe
    /// junto a la estrella de recompensa y el mensaje final.
    /// </summary>
    public sealed class MecanicaLimpiezaRio : MecanicaRetoBase
    {
        private enum TipoRio
        {
            Botella,
            Funda,
            Lata,
            Pez,
            Hoja,
            Flor
        }

        private sealed class ObjetoRio
        {
            public TipoRio tipo;
            public RectTransform rect;
            public Image imagen;
            public CanvasGroup grupo;
            public Image halo;
            public Vector2 ancla;
            public float fase;
            public float amplitudX;
            public float amplitudY;
            public float velocidad;
            public float rotacion;
            public float escalaBase = 1f;
            public Vector3 escalaInicial = Vector3.one;
            public Vector2 posicionBase;
            public Vector2 empuje;
            public float agitacion;
            public bool esBasura;
            public bool retirado;
            public bool extraFinal;
        }

        private const int TOTAL_BASURA = 9;

        /// <summary>Nombre de la vista previa estática que el generador guarda en la escena para el modo edición.</summary>
        public const string NombreVistaPrevia = "VistaPreviaRioEdicion";

        private const string MensajePez = "¡Cuidado! ¡Los peces son nuestros amigos, debemos protegerlos!";
        private const string MensajeFinal = "¡Excelente trabajo, guardián! ¡Ahora mi hogar está limpio y puedo vivir feliz!";
        private const string TextoInstruccion = "Toca las botellas, las fundas y las latas que flotan en el río. ¡No toques a los peces!";
        private const string TextoBannerInicial = "Toca las botellas, las fundas, las latas que flotan en el río para limpiarlo. ¡No toques a los peces!";

        private const string ClaveChime = "s205_chime";
        private const string ClaveFanfarria = "s205_fanfarria";
        private const string ClaveErrorPez = "s205_err_pez";
        private const string ClaveErrorSuave = "s205_err_soft";
        private const string ClaveAcierto = "s205_acierto";

        // Distribución dentro de la zona de agua de la ilustración (anclas normalizadas del tablero).
        private static readonly Vector2[] ANCLAS_BOTELLAS =
        {
            new Vector2(0.155f, 0.350f),
            new Vector2(0.270f, 0.352f),
            new Vector2(0.360f, 0.342f)
        };

        private static readonly Vector2[] ANCLAS_FUNDAS =
        {
            new Vector2(0.198f, 0.180f),
            new Vector2(0.046f, 0.190f),
            new Vector2(0.228f, 0.322f)
        };

        private static readonly Vector2[] ANCLAS_LATAS =
        {
            new Vector2(0.170f, 0.085f),
            new Vector2(0.268f, 0.108f),
            new Vector2(0.300f, 0.222f)
        };

        private static readonly Vector2[] ANCLAS_PECES =
        {
            new Vector2(0.093f, 0.082f),
            new Vector2(0.114f, 0.227f)
        };

        private static readonly Vector2[] ANCLAS_HOJAS =
        {
            new Vector2(0.132f, 0.150f),
            new Vector2(0.039f, 0.092f)
        };

        private static readonly Vector2[] ANCLAS_FLORES =
        {
            new Vector2(0.150f, 0.260f),
            new Vector2(0.215f, 0.080f)
        };

        private readonly List<ObjetoRio> _objetos = new List<ObjetoRio>();
        private readonly List<Image> _tinteAgua = new List<Image>();
        private readonly List<float> _alphasTinte = new List<float>();
        private readonly List<Coroutine> _corrutinasObjetos = new List<Coroutine>();

        private RectTransform _tablero;
        private RectTransform _capaRio;
        private TMP_Text _textoContador;
        private Image[] _estrellas;
        private TMP_Text _bannerTexto;
        private RectTransform _leyenda;
        private RectTransform _panelFinal;
        private RectTransform _tortugaFinal;
        private RectTransform _estrellaFinal;
        private AudioSource _fuenteEfectos;
        private Coroutine _corrutinaBanner;
        private Coroutine _corrutinaNarracion;
        private string _textoBannerBase = TextoBannerInicial;

        private int _basuraRetirada;
        private bool _completado;
        private bool _panelFinalAnimado;
        private bool _jerarquiaGuardada;

        protected override RectTransform ObtenerContenedorMecanicaGuardado()
        {
            if (!Application.isPlaying || CapaActividad == null) return null;
            Transform previa = CapaActividad.Find(NombreVistaPrevia);
            return previa as RectTransform;
        }

        protected override void ConstruirMecanica()
        {
            // La jerarquía guardada en la escena (vista previa de edición) se reutiliza tal cual
            // en Play Mode: así los ajustes hechos en edición (tamaños, posiciones, textos)
            // se conservan al ejecutar el minijuego. Si la escena no la incluye, se construye.
            if (Application.isPlaying && ContenedorMecanica != null && ContenedorMecanica.name == NombreVistaPrevia)
            {
                VincularVistaGuardada();
                IniciarNarracionInstruccion();
                return;
            }

            // 1. Marcador superior limpio con las 9 estrellas de basura retirada.
            ConstruirContador(new Vector2(858f, -124f), new Vector2(944f, 52f));

            // 2. Marco, máscara redondeada (ImagenPrincipal) y fotografía (EscenaPregunta) en 16:9 exacto.
            RedimensionarMarcoYEscena(new Vector2(864f, -180f), new Vector2(942f, 542f), marcoBloqueaRaycast: false);
            _tablero = ObtenerTableroEscena();

            // 3. Banner de instrucciones (tocarlo vuelve a narrar la instrucción si Lectura está activa).
            _bannerTexto = CrearBannerInstruccion(
                ContenedorMecanica,
                new Vector2(858f, -716f),
                new Vector2(944f, 46f),
                TextoBannerInicial,
                claveAudioAlTocar: "s205_instruccion");
            _bannerTexto.fontSize = 21f;
            _bannerTexto.fontSizeMax = 21f;
            _bannerTexto.fontSizeMin = 14f;

            // 4. Leyenda breve de apoyo (se oculta al final para dejar espacio al panel de la Tortuga).
            ConstruirLeyenda(new Vector2(858f, -772f), new Vector2(944f, 54f));

            // 5. Panel final con la Tortuga Sabia sonriente, la estrella de recompensa y el mensaje.
            ConstruirPanelFinal(new Vector2(858f, -770f), new Vector2(944f, 208f));

            // 6. Fuente de audio propia para los efectos de sonido del minijuego.
            AsegurarFuenteEfectos();

            // 7. Río interactivo: tinte de agua turbia, objetos flotantes y basura.
            ConstruirRioInteractivo();
            ActualizarContador();
            ActualizarTinteAgua();
            IniciarNarracionInstruccion();
        }

        private void AsegurarFuenteEfectos()
        {
            if (_fuenteEfectos != null) return;
            Transform existente = transform.Find("EfectosRioAudio");
            if (existente != null)
            {
                _fuenteEfectos = existente.GetComponent<AudioSource>();
                if (_fuenteEfectos == null) _fuenteEfectos = existente.gameObject.AddComponent<AudioSource>();
            }
            else
            {
                GameObject audioGo = new GameObject("EfectosRioAudio");
                audioGo.transform.SetParent(transform, false);
                _fuenteEfectos = audioGo.AddComponent<AudioSource>();
            }
            _fuenteEfectos.playOnAwake = false;
            _fuenteEfectos.loop = false;
            _fuenteEfectos.spatialBlend = 0f;
        }

        private void IniciarNarracionInstruccion()
        {
            if (!Application.isPlaying) return;
            if (_corrutinaNarracion != null) StopCoroutine(_corrutinaNarracion);
            _corrutinaNarracion = StartCoroutine(NarrarInstruccionAlIniciar());
        }

        /// <summary>
        /// Tras la lectura inicial de la pregunta, narra la instrucción del minijuego
        /// ("Toca las botellas, las fundas, las latas que flotan en el río para limpiarlo. ¡No toques a los peces!")
        /// por el canal de voz único, solo si el modo Lectura está activo.
        /// Espera a que termine la locución inicial para no cortarla ni superponer voces.
        /// </summary>
        private IEnumerator NarrarInstruccionAlIniciar()
        {
            // Deja que el presentador arranque el estado inicial y la lectura de la pregunta.
            yield return null;
            yield return null;

            if (Vista == null || !RetoSeleccionView.ModoLecturaActivo) { _corrutinaNarracion = null; yield break; }

            float limite = Time.realtimeSinceStartup + 15f;
            while (Vista != null && Vista.AudioReproduciendose && Time.realtimeSinceStartup < limite)
            {
                yield return null;
            }

            yield return new WaitForSecondsRealtime(0.25f);

            if (!_completado && Vista != null && RetoSeleccionView.ModoLecturaActivo && !Vista.AudioReproduciendose)
            {
                HablarYTraducirSeccion("s205_instruccion", null, "Instrucción", _textoBannerBase);
            }
            _corrutinaNarracion = null;
        }

        /// <summary>
        /// Enlaza los campos de la mecánica con la jerarquía estática guardada en la escena.
        /// Respeta el tamaño, posición y escala que tengan los objetos en edición y vuelve a
        /// registrar los botones y el estado inicial del minijuego.
        /// </summary>
        private void VincularVistaGuardada()
        {
            _jerarquiaGuardada = true;
            _objetos.Clear();
            _tinteAgua.Clear();
            _alphasTinte.Clear();
            _corrutinasObjetos.Clear();
            _basuraRetirada = 0;
            _completado = false;
            _panelFinalAnimado = false;
            _corrutinaBanner = null;

            RedimensionarMarcoYEscena(new Vector2(864f, -180f), new Vector2(942f, 542f), marcoBloqueaRaycast: false);
            _tablero = ObtenerTableroEscena();

            Transform cont = ContenedorMecanica;

            Transform contador = cont != null ? cont.Find("ContadorRioLimpio") : null;
            if (contador != null)
            {
                _textoContador = contador.GetComponentInChildren<TextMeshProUGUI>(true);
                Image[] estrellas = new Image[TOTAL_BASURA];
                for (int i = 0; i < TOTAL_BASURA; i++)
                {
                    Transform e = contador.Find("EstrellaRio_" + i);
                    estrellas[i] = e != null ? e.GetComponent<Image>() : null;
                }
                _estrellas = estrellas;
            }

            Transform banner = cont != null ? cont.Find("BannerInstruccion") : null;
            if (banner != null)
            {
                _bannerTexto = banner.GetComponentInChildren<TextMeshProUGUI>(true);
                // Conserva el texto que se haya editado en la escena para usarlo en Play Mode.
                if (_bannerTexto != null && !string.IsNullOrWhiteSpace(_bannerTexto.text))
                {
                    _textoBannerBase = _bannerTexto.text;
                }
                Button btn = banner.GetComponent<Button>();
                if (btn == null)
                {
                    RoundedRectangleGraphic g = banner.GetComponent<RoundedRectangleGraphic>();
                    if (g != null) g.raycastTarget = true;
                    btn = banner.gameObject.AddComponent<Button>();
                    btn.transition = Selectable.Transition.None;
                }
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => HablarYTraducirSeccion("s205_instruccion", null, "Instrucción", _textoBannerBase));
            }

            Transform leyenda = cont != null ? cont.Find("LeyendaRio") : null;
            if (leyenda != null)
            {
                _leyenda = leyenda as RectTransform;
                Button btn = leyenda.GetComponent<Button>();
                if (btn == null)
                {
                    RoundedRectangleGraphic g = leyenda.GetComponent<RoundedRectangleGraphic>();
                    if (g != null) g.raycastTarget = true;
                    btn = leyenda.gameObject.AddComponent<Button>();
                    btn.transition = Selectable.Transition.None;
                }
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => HablarYTraducirSeccion("s205_instruccion", null, "Instrucción", _textoBannerBase));
            }

            Transform panel = cont != null ? cont.Find("PanelTortugaFinal") : null;
            if (panel != null)
            {
                _panelFinal = panel as RectTransform;
                Transform tortuga = panel.Find("TortugaSabiaSonriente");
                _tortugaFinal = tortuga as RectTransform;
                Transform estrella = panel.Find("EstrellaRecompensa");
                _estrellaFinal = estrella as RectTransform;
                if (_tortugaFinal != null) _tortugaFinal.localScale = Vector3.one;
                if (_estrellaFinal != null) _estrellaFinal.localScale = Vector3.one;
                _panelFinal.gameObject.SetActive(false);
            }

            AsegurarFuenteEfectos();

            Transform capa = _tablero != null ? _tablero.Find("CapaRioInteractivo") : null;
            _capaRio = capa as RectTransform;
            if (_capaRio != null)
            {
                for (int i = 0; ; i++)
                {
                    Transform mancha = _capaRio.Find("ManchaAguaTurbia_" + i);
                    if (mancha == null) break;
                    Image img = mancha.GetComponent<Image>();
                    if (img == null) continue;
                    _tinteAgua.Add(img);
                    _alphasTinte.Add(img.color.a);
                    img.gameObject.SetActive(true);
                }

                for (int i = 0; i < _capaRio.childCount; i++)
                {
                    Transform hijo = _capaRio.GetChild(i);
                    if (hijo == null || !hijo.name.StartsWith("Rio_")) continue;
                    ObjetoRio obj = VincularObjetoRio(hijo);
                    if (obj != null) _objetos.Add(obj);
                }
            }

            if (_bannerTexto != null && string.IsNullOrWhiteSpace(_bannerTexto.text)) _bannerTexto.text = _textoBannerBase;
            if (_leyenda != null) _leyenda.gameObject.SetActive(true);
            ActualizarContador();
            ActualizarTinteAgua();
        }

        private ObjetoRio VincularObjetoRio(Transform rt)
        {
            RectTransform rect = rt as RectTransform;
            Image img = rt.GetComponent<Image>();
            if (rect == null || img == null) return null;

            string[] partes = rt.name.Split('_');
            if (partes.Length < 3) return null;

            TipoRio tipo;
            switch (partes[1])
            {
                case "Botella": tipo = TipoRio.Botella; break;
                case "Funda": tipo = TipoRio.Funda; break;
                case "Lata": tipo = TipoRio.Lata; break;
                case "Pez": tipo = TipoRio.Pez; break;
                case "Hoja": tipo = TipoRio.Hoja; break;
                case "Flor": tipo = TipoRio.Flor; break;
                default: return null;
            }

            int indice;
            if (!int.TryParse(partes[2], out indice)) indice = 0;

            float ampX, ampY, vel, rot;
            bool esBasura = false;
            bool interactivo = true;
            switch (tipo)
            {
                case TipoRio.Botella: ampX = 8f; ampY = 4f; vel = 0.46f; rot = 9f; esBasura = true; break;
                case TipoRio.Funda: ampX = 9f; ampY = 4f; vel = 0.50f; rot = 10f; esBasura = true; break;
                case TipoRio.Lata: ampX = 9f; ampY = 4f; vel = 0.54f; rot = 10f; esBasura = true; break;
                case TipoRio.Pez: ampX = 24f; ampY = 5f; vel = 0.56f; rot = 0f; break;
                case TipoRio.Hoja: ampX = 10f; ampY = 4f; vel = 0.38f; rot = 14f; interactivo = false; break;
                default: ampX = 9f; ampY = 4f; vel = 0.36f; rot = 12f; interactivo = false; break;
            }

            CanvasGroup grupo = rt.GetComponent<CanvasGroup>();
            if (grupo == null) grupo = rt.gameObject.AddComponent<CanvasGroup>();
            grupo.alpha = 1f;
            grupo.blocksRaycasts = true;

            Transform haloTr = rt.Find("HaloBasura");
            Image halo = haloTr != null ? haloTr.GetComponent<Image>() : null;
            if (halo != null) haloTr.gameObject.SetActive(true);

            ObjetoRio obj = new ObjetoRio
            {
                tipo = tipo,
                rect = rect,
                imagen = img,
                grupo = grupo,
                halo = halo,
                ancla = rect.anchorMin,
                fase = indice * 1.37f + 0.4f,
                amplitudX = ampX * (indice % 3 == 0 ? 0.9f : 1f),
                amplitudY = ampY,
                velocidad = vel,
                rotacion = rot,
                esBasura = esBasura,
                posicionBase = rect.anchoredPosition,
                escalaInicial = rect.localScale
            };
            obj.escalaBase = Mathf.Max(0.01f, Mathf.Abs(obj.escalaInicial.y));

            img.raycastTarget = interactivo;
            Button btn = rt.GetComponent<Button>();
            if (interactivo)
            {
                if (btn == null)
                {
                    btn = rt.gameObject.AddComponent<Button>();
                    btn.transition = Selectable.Transition.None;
                }
                btn.targetGraphic = img;
                btn.interactable = true;
                btn.onClick.RemoveAllListeners();
                ObjetoRio capturado = obj;
                btn.onClick.AddListener(() => AlTocarObjeto(capturado));
            }
            else if (btn != null)
            {
                btn.interactable = false;
            }

            return obj;
        }

        private void ConstruirContador(Vector2 posTopLeft, Vector2 tamano)
        {
            RectTransform rt = CrearPanelLimpio(ContenedorMecanica, "ContadorRioLimpio", posTopLeft, tamano);

            GameObject tGo = new GameObject("TextoContador", typeof(RectTransform), typeof(TextMeshProUGUI));
            tGo.transform.SetParent(rt, false);
            ConfigurarTopLeft(tGo.transform as RectTransform, new Vector2(26f, -6f), new Vector2(548f, tamano.y - 12f));
            _textoContador = tGo.GetComponent<TextMeshProUGUI>();
            _textoContador.font = Fuente;
            _textoContador.fontSize = 24f;
            _textoContador.fontSizeMin = 16f;
            _textoContador.fontSizeMax = 24f;
            _textoContador.enableAutoSizing = true;
            _textoContador.fontStyle = FontStyles.Bold;
            _textoContador.alignment = TextAlignmentOptions.MidlineLeft;
            _textoContador.color = VerdeSelva;
            _textoContador.raycastTarget = false;

            Sprite estrella = EfectosAmbienteSelva.ObtenerSpriteEstrella();
            _estrellas = new Image[TOTAL_BASURA];
            for (int i = 0; i < TOTAL_BASURA; i++)
            {
                GameObject eGo = new GameObject("EstrellaRio_" + i, typeof(RectTransform), typeof(Image));
                eGo.transform.SetParent(rt, false);
                ConfigurarCentroTopLeft(eGo.transform as RectTransform, new Vector2(596f + i * 40f, -tamano.y * 0.5f), new Vector2(32f, 32f));
                Image img = eGo.GetComponent<Image>();
                img.sprite = estrella;
                img.preserveAspect = true;
                img.raycastTarget = false;
                img.color = new Color(0.75f, 0.75f, 0.72f, 0.42f);
                _estrellas[i] = img;
            }
        }

        private void ConstruirLeyenda(Vector2 posTopLeft, Vector2 tamano)
        {
            _leyenda = CrearPanelLimpio(ContenedorMecanica, "LeyendaRio", posTopLeft, tamano, new Color(0.92f, 0.98f, 1f, 0.96f));

            RoundedRectangleGraphic g = _leyenda.GetComponent<RoundedRectangleGraphic>();
            if (g != null) g.raycastTarget = true;
            Button btn = _leyenda.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => HablarYTraducirSeccion("s205_instruccion", null, "Instrucción", _textoBannerBase));

            GameObject txtGo = new GameObject("TextoLeyenda", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(_leyenda, false);
            RectTransform trt = txtGo.transform as RectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(18f, 4f);
            trt.offsetMax = new Vector2(-18f, -4f);

            TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
            tmp.font = Fuente;
            tmp.text = "Basura: botellas, fundas y latas. Amigos del río: peces, hojas y flores.";
            tmp.fontSize = 20f;
            tmp.fontSizeMin = 14f;
            tmp.fontSizeMax = 20f;
            tmp.enableAutoSizing = true;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.12f, 0.40f, 0.58f, 1f);
            tmp.raycastTarget = false;
        }

        private void ConstruirPanelFinal(Vector2 posTopLeft, Vector2 tamano)
        {
            _panelFinal = CrearPanelLimpio(
                ContenedorMecanica,
                "PanelTortugaFinal",
                posTopLeft,
                tamano,
                new Color(0.93f, 1f, 0.94f, 0.98f));
            _panelFinal.gameObject.SetActive(false);

            // Tortuga Sabia sonriente (personaje de la casa reutilizado como recurso de la mecánica).
            GameObject tGo = new GameObject("TortugaSabiaSonriente", typeof(RectTransform), typeof(Image));
            tGo.transform.SetParent(_panelFinal, false);
            _tortugaFinal = ConfigurarCentroTopLeft(tGo.transform as RectTransform, new Vector2(94f, -104f), new Vector2(148f, 192f));
            Image imgTortuga = tGo.GetComponent<Image>();
            imgTortuga.sprite = CargarProp("prop_rio_tortuga");
            imgTortuga.preserveAspect = true;
            imgTortuga.raycastTarget = false;

            // Estrella de recompensa con su halo dorado.
            GameObject haloGo = new GameObject("HaloEstrellaFinal", typeof(RectTransform), typeof(Image));
            haloGo.transform.SetParent(_panelFinal, false);
            ConfigurarTopLeft(haloGo.transform as RectTransform, new Vector2(174f, -36f), new Vector2(128f, 128f));
            Image halo = haloGo.GetComponent<Image>();
            halo.sprite = CargarProp("prop_anillo");
            halo.color = new Color(1f, 0.86f, 0.25f, 0.55f);
            halo.preserveAspect = true;
            halo.raycastTarget = false;

            GameObject eGo = new GameObject("EstrellaRecompensa", typeof(RectTransform), typeof(Image));
            eGo.transform.SetParent(_panelFinal, false);
            _estrellaFinal = ConfigurarCentroTopLeft(eGo.transform as RectTransform, new Vector2(238f, -100f), new Vector2(92f, 92f));
            Image imgEstrella = eGo.GetComponent<Image>();
            imgEstrella.sprite = EfectosAmbienteSelva.ObtenerSpriteEstrella();
            imgEstrella.preserveAspect = true;
            imgEstrella.raycastTarget = false;

            // Mensaje final.
            GameObject txtGo = new GameObject("MensajeFinalTortuga", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(_panelFinal, false);
            ConfigurarTopLeft(txtGo.transform as RectTransform, new Vector2(300f, -22f), new Vector2(620f, 164f));
            TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
            tmp.font = Fuente;
            tmp.text = MensajeFinal;
            tmp.fontSize = 28f;
            tmp.fontSizeMin = 19f;
            tmp.fontSizeMax = 28f;
            tmp.enableAutoSizing = true;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.10f, 0.42f, 0.20f, 1f);
            tmp.raycastTarget = false;
        }

        private void ConstruirRioInteractivo()
        {
            _objetos.Clear();
            _tinteAgua.Clear();
            _alphasTinte.Clear();
            _corrutinasObjetos.Clear();

            if (_tablero == null) return;

            // Retirar la capa de río de la vista previa guardada en la escena (o de un intento anterior).
            for (int i = _tablero.childCount - 1; i >= 0; i--)
            {
                Transform hijo = _tablero.GetChild(i);
                if (hijo == null || hijo.name != "CapaRioInteractivo") continue;
                hijo.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(hijo.gameObject);
                else DestroyImmediate(hijo.gameObject);
            }

            GameObject capaGo = new GameObject("CapaRioInteractivo", typeof(RectTransform));
            capaGo.transform.SetParent(_tablero, false);
            _capaRio = capaGo.transform as RectTransform;
            _capaRio.anchorMin = Vector2.zero;
            _capaRio.anchorMax = Vector2.one;
            _capaRio.offsetMin = Vector2.zero;
            _capaRio.offsetMax = Vector2.zero;

            // Tinte de agua turbia (se aclara a medida que se retira la basura).
            CrearManchaAgua(new Vector2(0.160f, 0.240f), new Vector2(300f, 180f), new Color(0.36f, 0.34f, 0.14f, 0.46f));
            CrearManchaAgua(new Vector2(0.300f, 0.280f), new Vector2(180f, 140f), new Color(0.34f, 0.32f, 0.12f, 0.42f));
            CrearManchaAgua(new Vector2(0.090f, 0.080f), new Vector2(170f, 100f), new Color(0.38f, 0.36f, 0.16f, 0.40f));

            int indice = 0;

            // Decoración flotante no interactiva (hojas y flores).
            for (int i = 0; i < ANCLAS_HOJAS.Length; i++)
            {
                CrearObjetoRio(TipoRio.Hoja, ANCLAS_HOJAS[i], indice++);
            }
            for (int i = 0; i < ANCLAS_FLORES.Length; i++)
            {
                CrearObjetoRio(TipoRio.Flor, ANCLAS_FLORES[i], indice++);
            }

            // Peces amigos (se pueden tocar para recibir el aviso amable).
            for (int i = 0; i < ANCLAS_PECES.Length; i++)
            {
                CrearObjetoRio(TipoRio.Pez, ANCLAS_PECES[i], indice++);
            }

            // Basura que se debe retirar tocándola.
            for (int i = 0; i < ANCLAS_BOTELLAS.Length; i++)
            {
                CrearObjetoRio(TipoRio.Botella, ANCLAS_BOTELLAS[i], indice++);
            }
            for (int i = 0; i < ANCLAS_FUNDAS.Length; i++)
            {
                CrearObjetoRio(TipoRio.Funda, ANCLAS_FUNDAS[i], indice++);
            }
            for (int i = 0; i < ANCLAS_LATAS.Length; i++)
            {
                CrearObjetoRio(TipoRio.Lata, ANCLAS_LATAS[i], indice++);
            }
        }

        private void CrearManchaAgua(Vector2 ancla, Vector2 tamano, Color color)
        {
            GameObject go = new GameObject("ManchaAguaTurbia_" + _tinteAgua.Count, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_capaRio, false);
            RectTransform rt = go.transform as RectTransform;
            rt.anchorMin = ancla;
            rt.anchorMax = ancla;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = tamano;

            Image img = go.GetComponent<Image>();
            img.sprite = CargarProp("prop_rio_mancha");
            img.color = color;
            img.raycastTarget = false;

            _tinteAgua.Add(img);
            _alphasTinte.Add(color.a);
        }

        private ObjetoRio CrearObjetoRio(TipoRio tipo, Vector2 ancla, int indice)
        {
            Sprite sprite;
            Vector2 tamano;
            float ampX, ampY, vel, rot;
            bool esBasura = false;
            bool interactivo = true;

            switch (tipo)
            {
                case TipoRio.Botella:
                    sprite = CargarProp("prop_rio_botella");
                    tamano = new Vector2(84f, 84f);
                    ampX = 8f; ampY = 4f; vel = 0.46f; rot = 9f;
                    esBasura = true;
                    break;
                case TipoRio.Funda:
                    sprite = CargarProp("prop_rio_funda");
                    tamano = new Vector2(82f, 82f);
                    ampX = 9f; ampY = 4f; vel = 0.50f; rot = 10f;
                    esBasura = true;
                    break;
                case TipoRio.Lata:
                    sprite = CargarProp("prop_rio_lata");
                    tamano = new Vector2(82f, 82f);
                    ampX = 9f; ampY = 4f; vel = 0.54f; rot = 10f;
                    esBasura = true;
                    break;
                case TipoRio.Pez:
                    sprite = CargarProp("prop_rio_pez");
                    tamano = new Vector2(82f, 82f);
                    ampX = 24f; ampY = 5f; vel = 0.56f; rot = 0f;
                    break;
                case TipoRio.Hoja:
                    sprite = CargarProp("prop_rio_hoja");
                    tamano = new Vector2(60f, 60f);
                    ampX = 10f; ampY = 4f; vel = 0.38f; rot = 14f;
                    interactivo = false;
                    break;
                default:
                    sprite = CargarProp("prop_rio_flor");
                    tamano = new Vector2(58f, 58f);
                    ampX = 9f; ampY = 4f; vel = 0.36f; rot = 12f;
                    interactivo = false;
                    break;
            }

            GameObject go = new GameObject("Rio_" + tipo + "_" + indice, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_capaRio, false);
            RectTransform rt = go.transform as RectTransform;
            rt.anchorMin = ancla;
            rt.anchorMax = ancla;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = tamano;

            Image img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = interactivo;

            CanvasGroup grupo = go.AddComponent<CanvasGroup>();
            grupo.alpha = 1f;

            ObjetoRio obj = new ObjetoRio
            {
                tipo = tipo,
                rect = rt,
                imagen = img,
                grupo = grupo,
                ancla = ancla,
                fase = indice * 1.37f + 0.4f,
                amplitudX = ampX * (indice % 3 == 0 ? 0.9f : 1f),
                amplitudY = ampY,
                velocidad = vel,
                rotacion = rot,
                esBasura = esBasura
            };

            if (esBasura)
            {
                // Aro dorado suave que señala la basura que se puede tocar.
                GameObject haloGo = new GameObject("HaloBasura", typeof(RectTransform), typeof(Image));
                haloGo.transform.SetParent(rt, false);
                RectTransform hrt = haloGo.transform as RectTransform;
                hrt.anchorMin = new Vector2(-0.12f, -0.12f);
                hrt.anchorMax = new Vector2(1.12f, 1.12f);
                hrt.offsetMin = Vector2.zero;
                hrt.offsetMax = Vector2.zero;
                Image halo = haloGo.GetComponent<Image>();
                halo.sprite = CargarProp("prop_anillo");
                halo.color = new Color(1f, 0.90f, 0.35f, 0.42f);
                halo.preserveAspect = true;
                halo.raycastTarget = false;
                obj.halo = halo;
            }

            if (interactivo)
            {
                Button btn = go.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.targetGraphic = img;
                ObjetoRio capturado = obj;
                btn.onClick.AddListener(() => AlTocarObjeto(capturado));
            }

            _objetos.Add(obj);
            return obj;
        }

        private void Update()
        {
            bool reducido = PanelConfiguracionAccesibilidad.MovimientoReducidoActivo;
            float t = Time.unscaledTime;

            for (int i = 0; i < _objetos.Count; i++)
            {
                ObjetoRio o = _objetos[i];
                if (o == null || o.rect == null || o.retirado || !o.rect.gameObject.activeSelf) continue;

                if (o.tipo == TipoRio.Pez)
                {
                    if (reducido)
                    {
                        o.rect.anchoredPosition = o.posicionBase + o.empuje;
                        float agR = 1f + o.agitacion;
                        o.rect.localScale = new Vector3(o.escalaBase * agR, o.escalaBase * agR, 1f);
                        continue;
                    }

                    float p = t * o.velocidad + o.fase;
                    Vector2 pos = new Vector2(Mathf.Sin(p) * o.amplitudX, Mathf.Sin(p * 1.6f + o.fase) * o.amplitudY);
                    o.rect.anchoredPosition = o.posicionBase + pos + o.empuje;
                    float signo = Mathf.Cos(p) >= 0f ? 1f : -1f;
                    float ag = 1f + o.agitacion;
                    o.rect.localScale = new Vector3(signo * o.escalaBase * ag, o.escalaBase * ag, 1f);
                    continue;
                }

                if (reducido)
                {
                    o.rect.anchoredPosition = o.posicionBase + o.empuje;
                }
                else
                {
                    float p = t * o.velocidad + o.fase;
                    o.rect.anchoredPosition = o.posicionBase + new Vector2(
                        Mathf.Sin(p) * o.amplitudX,
                        Mathf.Cos(p * 0.8f + o.fase) * o.amplitudY) + o.empuje;
                    o.rect.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(p * 0.9f) * o.rotacion);
                }

                if (o.halo != null && !reducido)
                {
                    Color c = o.halo.color;
                    c.a = 0.30f + 0.24f * (0.5f + 0.5f * Mathf.Sin(t * 3.1f + o.fase));
                    o.halo.color = c;
                }
            }

            if (_panelFinal != null && _panelFinal.gameObject.activeSelf && _panelFinalAnimado && !reducido)
            {
                float s = 1f + 0.08f * Mathf.Sin(t * 4f);
                if (_estrellaFinal != null) _estrellaFinal.localScale = new Vector3(s, s, 1f);
                if (_tortugaFinal != null)
                {
                    _tortugaFinal.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 2.2f) * 2.2f);
                }
            }
        }

        private void AlTocarObjeto(ObjetoRio obj)
        {
            if (_completado || obj == null || obj.retirado) return;

            if (obj.esBasura)
            {
                _corrutinasObjetos.Add(StartCoroutine(RetirarBasura(obj)));
                return;
            }

            if (obj.tipo == TipoRio.Pez)
            {
                ReaccionarPez(obj);
            }
        }

        private void ReaccionarPez(ObjetoRio pez)
        {
            if (_bannerTexto != null) _bannerTexto.text = MensajePez;
            ReaccionarErrorSuave(MensajePez, ClaveErrorPez, "error", "Cuidado con los peces");
            ReproducirEfecto(ClaveErrorSuave, 0.85f);

            if (_corrutinaBanner != null) StopCoroutine(_corrutinaBanner);
            _corrutinaBanner = StartCoroutine(RestaurarBannerTrasAviso());
            StartCoroutine(AgitarPez(pez));
        }

        private IEnumerator RestaurarBannerTrasAviso()
        {
            yield return new WaitForSecondsRealtime(3.4f);
            if (!_completado && _bannerTexto != null)
            {
                _bannerTexto.text = _textoBannerBase;
            }
            _corrutinaBanner = null;
        }

        private IEnumerator AgitarPez(ObjetoRio pez)
        {
            if (pez == null || pez.retirado || pez.rect == null) yield break;
            float dur = PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.18f : 0.50f;
            float t = 0f;
            while (t < dur && pez != null && pez.rect != null)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                pez.agitacion = Mathf.Sin(u * Mathf.PI * 5f) * 0.12f * (1f - u);
                pez.empuje = new Vector2(Mathf.Sin(u * Mathf.PI * 3f) * 7f * (1f - u), Mathf.Sin(u * Mathf.PI) * 6f);
                yield return null;
            }
            if (pez != null)
            {
                pez.agitacion = 0f;
                pez.empuje = Vector2.zero;
            }
        }

        private IEnumerator RetirarBasura(ObjetoRio obj)
        {
            if (obj == null || obj.retirado) yield break;
            obj.retirado = true;

            Button btn = obj.rect.GetComponent<Button>();
            if (btn != null) btn.interactable = false;
            obj.imagen.raycastTarget = false;
            if (obj.halo != null) obj.halo.gameObject.SetActive(false);
            obj.grupo.blocksRaycasts = false;

            Vector2 local = CalcularPosLocalRio(obj);
            if (Efectos != null && _capaRio != null)
            {
                Efectos.LanzarDestellos(_capaRio, local, new Color(1f, 0.90f, 0.35f, 1f), 10);
            }
            ReproducirEfecto(ClaveChime, 0.95f);

            float dur = PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.10f : 0.30f;
            Vector2 origen = obj.rect.anchoredPosition;
            float rotOrigen = obj.rect.localEulerAngles.z;
            float t = 0f;
            while (t < dur && obj.rect != null)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                float suave = u * u * (3f - 2f * u);
                obj.rect.anchoredPosition = origen + new Vector2(0f, 18f * suave);
                obj.rect.localScale = obj.escalaInicial * Mathf.Lerp(1f, 0.14f, suave);
                obj.rect.localEulerAngles = new Vector3(0f, 0f, rotOrigen + 40f * suave);
                obj.grupo.alpha = 1f - suave;
                yield return null;
            }

            if (obj.rect != null) obj.rect.gameObject.SetActive(false);

            _basuraRetirada++;
            ActualizarContador();
            ActualizarTinteAgua();

            if (_basuraRetirada >= TOTAL_BASURA)
            {
                if (!_completado)
                {
                    _completado = true;
                    StartCoroutine(FinalRioLimpio());
                }
                yield break;
            }

            string mensajeBanner;
            string claveOk;
            int turno = (_basuraRetirada - 1) % 3;
            if (_basuraRetirada == TOTAL_BASURA - 1)
            {
                mensajeBanner = "¡Solo queda una basura! Tócala para terminar de limpiar el río.";
                claveOk = "s205_ok_3";
            }
            else if (turno == 0)
            {
                mensajeBanner = "¡Muy bien, sigue limpiando!";
                claveOk = "s205_ok_1";
            }
            else if (turno == 1)
            {
                mensajeBanner = "¡Genial, el río está más limpio!";
                claveOk = "s205_ok_2";
            }
            else
            {
                mensajeBanner = "¡Excelente, lo estás logrando!";
                claveOk = "s205_ok_3";
            }

            if (_bannerTexto != null) _bannerTexto.text = mensajeBanner;
            if (_corrutinaBanner != null) StopCoroutine(_corrutinaBanner);
            HablarYTraducirSeccion(claveOk, null, "Río limpio (" + _basuraRetirada + "/" + TOTAL_BASURA + ")", mensajeBanner);
        }

        private Vector2 CalcularPosLocalRio(ObjetoRio obj)
        {
            float w = _capaRio != null && _capaRio.rect.width > 1f ? _capaRio.rect.width : 900f;
            float h = _capaRio != null && _capaRio.rect.height > 1f ? _capaRio.rect.height : 506f;
            Vector2 centro = new Vector2((obj.ancla.x - 0.5f) * w, (obj.ancla.y - 0.5f) * h);
            return centro + obj.rect.anchoredPosition;
        }

        private IEnumerator FinalRioLimpio()
        {
            if (_bannerTexto != null) _bannerTexto.text = "¡Río limpio! La Tortuga Sabia está feliz.";
            if (_corrutinaBanner != null)
            {
                StopCoroutine(_corrutinaBanner);
                _corrutinaBanner = null;
            }
            if (_leyenda != null) _leyenda.gameObject.SetActive(false);
            if (_panelFinal != null) _panelFinal.gameObject.SetActive(true);

            ReproducirEfecto(ClaveFanfarria, 1f);
            if (Presenter != null && RetoSeleccionView.ModoSenasActivo)
            {
                Presenter.NotificarSeccionSenas("acierto", "¡Río limpio!", MensajeFinal);
            }
            StartCoroutine(AnimarEntradaPanelFinal());
            StartCoroutine(DesvanecerTinteAgua());
            StartCoroutine(AparecerPecesFinales());
            AcelerarPeces();

            if (Efectos != null && _capaRio != null)
            {
                Efectos.LanzarDestellos(_capaRio, new Vector2(-250f, -110f), new Color(1f, 0.92f, 0.35f, 1f), 18);
            }

            yield return new WaitForSecondsRealtime(PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 1.5f : 2.8f);
            CompletarReto(Configuracion.IndiceCorrecto);
        }

        private IEnumerator AnimarEntradaPanelFinal()
        {
            _panelFinalAnimado = false;
            if (_tortugaFinal == null || _estrellaFinal == null) yield break;

            if (PanelConfiguracionAccesibilidad.MovimientoReducidoActivo)
            {
                _tortugaFinal.localScale = Vector3.one;
                _estrellaFinal.localScale = Vector3.one;
                _panelFinalAnimado = true;
                yield break;
            }

            float dur = 0.55f;
            float t = 0f;
            while (t < dur && _tortugaFinal != null && _estrellaFinal != null)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                float inv = u - 1f;
                float easeBack = 1f + 2.70158f * inv * inv * inv + 1.70158f * inv * inv;
                _tortugaFinal.localScale = Vector3.one * Mathf.Lerp(0.55f, 1f, easeBack);
                float uEstrella = Mathf.Clamp01(u * 1.25f);
                float invE = uEstrella - 1f;
                float easeE = 1f + 2.70158f * invE * invE * invE + 1.70158f * invE * invE;
                _estrellaFinal.localScale = Vector3.one * Mathf.Max(0f, easeE);
                yield return null;
            }

            if (_tortugaFinal != null) _tortugaFinal.localScale = Vector3.one;
            if (_estrellaFinal != null) _estrellaFinal.localScale = Vector3.one;
            _panelFinalAnimado = true;
        }

        private IEnumerator DesvanecerTinteAgua()
        {
            if (_tinteAgua.Count == 0) yield break;
            float dur = PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.12f : 0.9f;
            float[] iniciales = new float[_tinteAgua.Count];
            for (int i = 0; i < _tinteAgua.Count; i++)
            {
                iniciales[i] = _tinteAgua[i] != null ? _tinteAgua[i].color.a : 0f;
            }

            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                for (int i = 0; i < _tinteAgua.Count; i++)
                {
                    Image img = _tinteAgua[i];
                    if (img == null) continue;
                    Color c = img.color;
                    c.a = Mathf.Lerp(iniciales[i], 0f, u);
                    img.color = c;
                }
                yield return null;
            }

            for (int i = 0; i < _tinteAgua.Count; i++)
            {
                if (_tinteAgua[i] != null) _tinteAgua[i].gameObject.SetActive(false);
            }
        }

        private void AcelerarPeces()
        {
            int n = 0;
            for (int i = 0; i < _objetos.Count; i++)
            {
                if (_objetos[i].tipo != TipoRio.Pez) continue;
                _objetos[i].velocidad = 1.15f + n * 0.18f;
                _objetos[i].amplitudX = 46f + n * 6f;
                _objetos[i].amplitudY = 7f;
                _objetos[i].fase += 0.8f;
                n++;
            }
        }

        private IEnumerator AparecerPecesFinales()
        {
            yield return new WaitForSecondsRealtime(PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.05f : 0.20f);
            if (_capaRio == null) yield break;

            Vector2[] anclas = { new Vector2(0.075f, 0.145f), new Vector2(0.245f, 0.165f) };
            for (int i = 0; i < anclas.Length; i++)
            {
                ObjetoRio pez = CrearObjetoRio(TipoRio.Pez, anclas[i], 120 + i);
                pez.velocidad = 1.25f + i * 0.22f;
                pez.amplitudX = 40f + i * 8f;
                pez.amplitudY = 6f;
                pez.escalaBase = 0f;
                pez.extraFinal = true;
                StartCoroutine(AnimarEscalaPez(pez, PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.12f : 0.50f));
            }
        }

        private IEnumerator AnimarEscalaPez(ObjetoRio pez, float dur)
        {
            float t = 0f;
            while (t < dur && pez != null)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                float inv = u - 1f;
                float ease = 1f + 2.70158f * inv * inv * inv + 1.70158f * inv * inv;
                pez.escalaBase = Mathf.Max(0f, ease);
                yield return null;
            }
            if (pez != null) pez.escalaBase = 1f;
        }

        private void ReproducirEfecto(string clave, float volumen)
        {
            if (_fuenteEfectos == null || string.IsNullOrWhiteSpace(clave)) return;
            AudioClip clip = LocutorSeccionesJuego.CargarClip(clave);
            if (clip == null) return;
            float vol = Mathf.Clamp01(volumen * PanelConfiguracionAccesibilidad.VolumenLectura);
            if (vol > 0f) _fuenteEfectos.PlayOneShot(clip, vol);
        }

        private void ActualizarContador()
        {
            if (_textoContador != null)
            {
                _textoContador.text = "Basura retirada: " + _basuraRetirada + " / " + TOTAL_BASURA;
                _textoContador.color = _basuraRetirada >= TOTAL_BASURA ? new Color(0.10f, 0.42f, 0.20f, 1f) : VerdeSelva;
            }

            if (_estrellas == null) return;
            for (int i = 0; i < _estrellas.Length; i++)
            {
                if (_estrellas[i] == null) continue;
                bool ganada = i < _basuraRetirada;
                _estrellas[i].color = ganada ? Color.white : new Color(0.75f, 0.75f, 0.72f, 0.42f);
                float escala = ganada ? (i == _basuraRetirada - 1 ? 1.18f : 1.06f) : 0.88f;
                _estrellas[i].transform.localScale = Vector3.one * escala;
            }
        }

        private void ActualizarTinteAgua()
        {
            float restante = Mathf.Clamp01(1f - (float)_basuraRetirada / TOTAL_BASURA);
            float factor = 0.08f + 0.92f * restante;
            for (int i = 0; i < _tinteAgua.Count; i++)
            {
                if (_tinteAgua[i] == null) continue;
                Color c = _tinteAgua[i].color;
                c.a = _alphasTinte[i] * factor;
                _tinteAgua[i].color = c;
            }
        }

        protected override void AlReintentar()
        {
            StopAllCoroutines();
            _corrutinasObjetos.Clear();
            _corrutinaBanner = null;
            _completado = false;
            _panelFinalAnimado = false;
            _basuraRetirada = 0;

            if (_jerarquiaGuardada && _capaRio != null)
            {
                for (int i = _objetos.Count - 1; i >= 0; i--)
                {
                    ObjetoRio o = _objetos[i];
                    if (o == null || o.rect == null)
                    {
                        _objetos.RemoveAt(i);
                        continue;
                    }
                    if (o.extraFinal)
                    {
                        o.rect.gameObject.SetActive(false);
                        Destroy(o.rect.gameObject);
                        _objetos.RemoveAt(i);
                        continue;
                    }

                    o.retirado = false;
                    o.empuje = Vector2.zero;
                    o.agitacion = 0f;
                    o.rect.gameObject.SetActive(true);
                    o.rect.anchoredPosition = o.posicionBase;
                    o.rect.localScale = o.escalaInicial;
                    o.rect.localEulerAngles = Vector3.zero;
                    o.grupo.alpha = 1f;
                    o.grupo.blocksRaycasts = true;
                    o.imagen.raycastTarget = o.tipo != TipoRio.Hoja && o.tipo != TipoRio.Flor;
                    if (o.halo != null) o.halo.gameObject.SetActive(true);
                    Button b = o.rect.GetComponent<Button>();
                    if (b != null) b.interactable = true;
                }

                for (int i = 0; i < _tinteAgua.Count; i++)
                {
                    if (_tinteAgua[i] != null) _tinteAgua[i].gameObject.SetActive(true);
                }
                if (_panelFinal != null) _panelFinal.gameObject.SetActive(false);
                if (_leyenda != null) _leyenda.gameObject.SetActive(true);
                if (_bannerTexto != null) _bannerTexto.text = _textoBannerBase;
                if (_tortugaFinal != null) _tortugaFinal.localScale = Vector3.one;
                if (_estrellaFinal != null) _estrellaFinal.localScale = Vector3.one;
                ActualizarContador();
                ActualizarTinteAgua();
                return;
            }

            if (_capaRio != null)
            {
                _capaRio.gameObject.SetActive(false);
                Destroy(_capaRio.gameObject);
                _capaRio = null;
            }
            _objetos.Clear();
            _tinteAgua.Clear();
            _alphasTinte.Clear();

            if (_panelFinal != null) _panelFinal.gameObject.SetActive(false);
            if (_leyenda != null) _leyenda.gameObject.SetActive(true);
            if (_bannerTexto != null) _bannerTexto.text = _textoBannerBase;

            ConstruirRioInteractivo();
            ActualizarContador();
            ActualizarTinteAgua();
        }

#if UNITY_EDITOR
        /// <summary>
        /// Construye una vista previa estática de la mecánica dentro de la escena (solo editor)
        /// para que el minijuego se aprecie en la vista de edición sin entrar en Play Mode.
        /// La vista previa se elimina automáticamente al iniciar la reproducción.
        /// </summary>
        public void GenerarVistaPreviaEdicion(RectTransform contenedor, RetoSeleccionView vista, TMP_FontAsset fuente)
        {
            ContenedorMecanica = contenedor;
            Vista = vista;
            Fuente = fuente;
            ConstruirMecanica();

            // El AudioSource de efectos solo se crea en tiempo de ejecución.
            if (_fuenteEfectos != null)
            {
                DestroyImmediate(_fuenteEfectos.gameObject);
                _fuenteEfectos = null;
            }
        }
#endif
    }
}
