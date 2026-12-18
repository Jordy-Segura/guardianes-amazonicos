using System.Collections;
using System.Collections.Generic;
using GuardianesAmazonicos.Models;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views.Mecanicas
{
    /// <summary>
    /// Sendero interactivo «Explorador Respetuoso» para Nivel 2 · Escena 09 (HU-20:
    /// reconocer la conducta respetuosa hacia los animales silvestres).
    /// El estudiante recorre tres rondas (venado, mono y guacamayo). En cada una ve el
    /// marco grande de la selva con los animales y elige entre dos tarjetas ilustradas
    /// colocadas en una fila debajo del marco: la conducta respetuosa «Observar desde lejos»
    /// (correcta) y una conducta incorrecta (comida humana o perseguir). Al acertar
    /// avanza de ronda, se desbloquea el tramo del sendero y se ilumina el foco del
    /// animal correspondiente; si falla recibe una explicación formativa sin
    /// penalización y puede reintentar. Al finalizar las tres rondas se muestra la
    /// insignia «Explorador Respetuoso».
    /// </summary>
    public sealed class MecanicaSenderoRespeto : MecanicaRetoBase
    {
        private const int TOTAL_ENCUENTROS = 3;
        private const int LADOS_POR_RONDA = 2;

        /// <summary>Nombre de la vista previa estática que el generador guarda en la escena para el modo edición.</summary>
        public const string NombreVistaPrevia = "VistaPreviaSenderoEdicion";

        private const string NombreProgreso = "SenderoProgreso";
        private const string NombreBanner = "BannerInstruccion";
        private const string NombrePanelFinal = "PanelExploradorRespetuoso";
        private const string NombreHalo = "HaloSeleccion";
        private const string NombreIlustracion = "Ilustracion";
        private const string NombreEtiqueta = "Etiqueta";
        private const string NombreFondoError = "SenderoFondoError";

        private const string TextoBannerInicial =
            "Toca la tarjeta respetuosa con cada animal: observarlo desde lejos, sin molestarlo.";
        private const string TextoErrorComida =
            "La comida humana puede enfermar a los animales silvestres. Ellos encuentran su propio alimento en la selva.";
        private const string TextoErrorPerseguir =
            "Perseguir a los animales los asusta y puede ponerlos en peligro. Es mejor observarlos de lejos, sin molestarlos.";
        private const string TextoFinalTitulo = "¡Explorador Respetuoso!";
        private const string TextoFinalMensaje =
            "Recorriste el sendero y cuidaste a los animales silvestres. ¡Observar sin molestar es respetar la vida!";

        private const string ClaveAudioInstruccion = "s209_instruccion";
        private const string ClaveAudioAcierto = "s209_acierto";
        private const string ClaveAudioErrorComida = "s209_error_comida";
        private const string ClaveAudioErrorPerseguir = "s209_error_perseguir";
        private const string ClaveEfectoAciertoPorDefecto = "s205_chime";
        private const string ClaveEfectoFinalPorDefecto = "s205_fanfarria";

        private static readonly string[] NombresAnimales = { "Venado", "Mono", "Guacamayo" };
        private static readonly string[] NombresFocos =
        {
            "SenderoFoco_0_Venado",
            "SenderoFoco_1_Mono",
            "SenderoFoco_2_Guacamayo"
        };
        private static readonly string[] TextosExito =
        {
            "¡Muy bien! Observas al venado desde lejos, sin molestar. Él descansa tranquilo en su hogar.",
            "¡Excelente! Miras al mono desde lejos y respetas su espacio en los árboles.",
            "¡Genial! Observas al guacamayo sin molestarlo y él vuela libre por la selva."
        };
        private static readonly string[] NombresRondas =
        {
            "SenderoRonda_Venado",
            "SenderoRonda_Mono",
            "SenderoRonda_Guacamayo"
        };
        private static readonly string[] NombresLados = { "Izquierda", "Derecha" };
        private static readonly string[,] NombresTarjetas =
        {
            { "SenderoTarjeta_Venado_Izquierda", "SenderoTarjeta_Venado_Derecha" },
            { "SenderoTarjeta_Mono_Izquierda", "SenderoTarjeta_Mono_Derecha" },
            { "SenderoTarjeta_Guacamayo_Izquierda", "SenderoTarjeta_Guacamayo_Derecha" }
        };
        // Conducta de cada tarjeta por ronda y lado: 0 = comida humana, 1 = observar (correcta), 2 = perseguir.
        // La tarjeta correcta alterna de lado (derecha, izquierda, derecha) para evitar responder por posición.
        private static readonly int[,] ConductasRonda =
        {
            { 0, 1 },
            { 1, 2 },
            { 0, 1 }
        };
        private static readonly Vector2[] CentrosTarjetaPorLado =
        {
            new Vector2(1010f, -912f),
            new Vector2(1415f, -912f)
        };
        private static readonly Vector2 TamanoTarjetaSendero = new Vector2(320f, 210f);
        // Marco grande; progreso, instrucción y respuestas forman una columna centrada debajo.
        private static readonly Vector2 PosicionMarcoSendero = new Vector2(829f, -180f);
        private static readonly Vector2 TamanoMarcoSendero = new Vector2(766f, 443f);
        private static readonly string[] EtiquetasTarjetaPorDefecto =
        {
            "Darles comida humana",
            "Observarlos sin molestarlos",
            "Perseguirlos"
        };
        // Posición normalizada de cada animal dentro de la imagen de la selva (0..1 desde arriba-izquierda).
        private static readonly Vector2[] FocosNormalizados =
        {
            new Vector2(0.8889f, 0.4941f),
            new Vector2(0.1856f, 0.1798f),
            new Vector2(0.9044f, 0.2016f)
        };
        private static readonly Vector2[] TamanosFocoPorDefecto =
        {
            new Vector2(190f, 200f),
            new Vector2(178f, 184f),
            new Vector2(162f, 190f)
        };
        private static readonly Vector2 TamanoFocoReferencia = new Vector2(900f, 506f);

        [Header("Ilustraciones del sendero (editables)")]
        [SerializeField] private Sprite _spriteAlimentar;
        [SerializeField] private Sprite _spriteObservar;
        [SerializeField] private Sprite _spritePerseguir;
        [SerializeField] private Sprite _spriteInsignia;

        [Header("Locuciones del sendero (editables)")]
        [SerializeField] private AudioClip _audioInstruccion;
        [SerializeField] private AudioClip _audioAcierto;
        [SerializeField] private AudioClip _audioErrorComida;
        [SerializeField] private AudioClip _audioErrorPerseguir;

        [Header("Efectos de sonido (claves en Resources/AudioSecciones)")]
        [SerializeField] private string _claveEfectoAcierto = ClaveEfectoAciertoPorDefecto;
        [SerializeField] private string _claveEfectoFinal = ClaveEfectoFinalPorDefecto;

        private sealed class TarjetaSendero
        {
            public int indiceConducta;
            public int ronda;
            public int lado;
            public RectTransform rect;
            public Image fondo;
            public Image ilustracion;
            public Image halo;
            public TMP_Text etiqueta;
            public Button boton;
            public Vector2 posicionInicial;
            public Vector3 rotacionInicial;
            public Coroutine corrutinaAgite;
            public Coroutine corrutinaHalo;
        }

        private readonly List<TarjetaSendero> _tarjetas = new List<TarjetaSendero>();
        private readonly TarjetaSendero[,] _tarjetasRonda = new TarjetaSendero[TOTAL_ENCUENTROS, LADOS_POR_RONDA];
        private readonly RectTransform[] _contenedoresRonda = new RectTransform[TOTAL_ENCUENTROS];
        private readonly RectTransform[] _focos = new RectTransform[TOTAL_ENCUENTROS];
        private readonly Vector3[] _escalaFoco = { Vector3.one, Vector3.one, Vector3.one };
        private readonly RectTransform[] _paradas = new RectTransform[TOTAL_ENCUENTROS];
        private readonly TMP_Text[] _etiquetasParada = new TMP_Text[TOTAL_ENCUENTROS];
        private readonly RectTransform[] _tramos = new RectTransform[TOTAL_ENCUENTROS - 1];

        private RetoSeleccionConfiguracion _configuracionEdicion;
        private RectTransform _bannerRaiz;
        private TMP_Text _bannerTexto;
        private string _textoBannerBase = TextoBannerInicial;
        private RectTransform _panelFinal;
        private RectTransform _insigniaFinalRt;
        private Image _insigniaFinal;
        private Image _haloInsigniaFinal;
        private Vector3 _escalaInsigniaFinal = Vector3.one;
        private Image _imagenMarco;
        private Image _fondoError;
        private Sprite _spriteFondoSendero;
        private AudioSource _fuenteEfectos;

        private Coroutine _corrutinaNarracion;
        private Coroutine _corrutinaBanner;
        private Coroutine _corrutinaFeedback;
        private Coroutine _corrutinaAcierto;
        private Coroutine _corrutinaFinal;

        private int _encuentro;
        private bool _completado;
        private bool _bloqueado;
        private bool _feedbackActivo;
        private bool _panelFinalVisible;
        private bool _panelFinalAnimado;

        protected override RectTransform ObtenerContenedorMecanicaGuardado()
        {
            if (!Application.isPlaying || CapaActividad == null) return null;
            Transform previa = CapaActividad.Find(NombreVistaPrevia);
            return previa as RectTransform;
        }

        protected override void ConstruirMecanica()
        {
            _tarjetas.Clear();
            for (int r = 0; r < TOTAL_ENCUENTROS; r++)
            {
                _contenedoresRonda[r] = null;
                for (int l = 0; l < LADOS_POR_RONDA; l++) _tarjetasRonda[r, l] = null;
                _focos[r] = null;
                _escalaFoco[r] = Vector3.one;
                _paradas[r] = null;
                _etiquetasParada[r] = null;
            }
            for (int i = 0; i < _tramos.Length; i++) _tramos[i] = null;

            _encuentro = 0;
            _completado = false;
            _bloqueado = false;
            _feedbackActivo = false;
            _panelFinalVisible = false;
            _panelFinalAnimado = false;
            _corrutinaNarracion = null;
            _corrutinaBanner = null;
            _corrutinaFeedback = null;
            _corrutinaAcierto = null;
            _corrutinaFinal = null;

            // La jerarquía guardada en la escena (vista previa de edición) se reutiliza tal cual
            // en Play Mode: así los ajustes hechos en edición (tarjetas, textos, posiciones,
            // imágenes y tamaños) se conservan al ejecutar el sendero.
            if (Application.isPlaying && ContenedorMecanica != null && ContenedorMecanica.name == NombreVistaPrevia)
            {
                VincularVistaGuardada();
                IniciarNarracionInstruccion();
                return;
            }

            ConstruirSenderoPorDefecto();
            ConstruirTarjetasPorDefecto();
            if (Application.isPlaying)
            {
                for (int i = 0; i < _tarjetas.Count; i++) ConfigurarInteraccionTarjeta(_tarjetas[i]);
                ConfigurarInteraccionBanner();
                AsegurarFuenteEfectos();
            }
            ActualizarRondas();
            ActualizarProgreso();
            ActualizarFocos();
            IniciarNarracionInstruccion();
        }

        // ----- Construcción por defecto (vista previa en edición o respaldo en runtime) -----

        private void ConstruirSenderoPorDefecto()
        {
            RedimensionarMarcoYEscena(PosicionMarcoSendero, TamanoMarcoSendero, marcoBloqueaRaycast: false);
            CapturarMarcoYFondo();
            ConstruirProgreso(new Vector2(829f, -643f), new Vector2(766f, 70f));
            ConstruirBanner(new Vector2(812f, -733f), new Vector2(800f, 54f));
            ConstruirPanelFinal(new Vector2(864f, -732f), new Vector2(942f, 282f));
            ConstruirFocos();
        }

        private void CapturarMarcoYFondo()
        {
            RectTransform marcoFoto = Vista != null ? Vista.ObtenerMarcoEscena() : null;
            _imagenMarco = marcoFoto != null ? marcoFoto.GetComponent<Image>() : null;
            if (_imagenMarco != null)
            {
                _spriteFondoSendero = _imagenMarco.sprite;
                _imagenMarco.preserveAspect = false;
            }
        }

        private void ConstruirProgreso(Vector2 posTopLeft, Vector2 tamano)
        {
            RectTransform panel = CrearPanelLimpio(
                ContenedorMecanica,
                NombreProgreso,
                posTopLeft,
                tamano,
                new Color(1f, 0.99f, 0.93f, 0.95f));

            const float anchoParada = 190f;
            const float altoParada = 44f;
            float centroY = tamano.y * 0.5f;
            float[] centrosX = { tamano.x * 0.17f, tamano.x * 0.5f, tamano.x * 0.83f };

            for (int i = 0; i < _tramos.Length; i++)
            {
                float inicio = centrosX[i] + anchoParada * 0.5f + 7f;
                float fin = centrosX[i + 1] - anchoParada * 0.5f - 7f;
                float anchoTramo = Mathf.Max(24f, fin - inicio);
                RectTransform tramo = CrearPanelLimpio(
                    panel,
                    "SenderoTramo_" + i,
                    Vector2.zero,
                    new Vector2(anchoTramo, 14f),
                    new Color(0.82f, 0.84f, 0.80f, 1f));
                ConfigurarCentroTopLeft(tramo, new Vector2((inicio + fin) * 0.5f, -centroY), new Vector2(anchoTramo, 14f));
                _tramos[i] = tramo;
            }

            for (int i = 0; i < TOTAL_ENCUENTROS; i++)
            {
                RectTransform parada = CrearPanelLimpio(
                    panel,
                    "SenderoParada_" + i,
                    Vector2.zero,
                    new Vector2(anchoParada, altoParada));
                ConfigurarCentroTopLeft(parada, new Vector2(centrosX[i], -centroY), new Vector2(anchoParada, altoParada));

                GameObject tGo = new GameObject("TextoParada", typeof(RectTransform), typeof(TextMeshProUGUI));
                tGo.transform.SetParent(parada, false);
                RectTransform trt = tGo.transform as RectTransform;
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = new Vector2(8f, 3f);
                trt.offsetMax = new Vector2(-8f, -3f);

                TextMeshProUGUI tmp = tGo.GetComponent<TextMeshProUGUI>();
                tmp.font = Fuente;
                tmp.text = NombresAnimales[i];
                tmp.fontSize = 21f;
                tmp.fontSizeMin = 14f;
                tmp.fontSizeMax = 21f;
                tmp.enableAutoSizing = true;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = TintaOscura;
                tmp.raycastTarget = false;

                _paradas[i] = parada;
                _etiquetasParada[i] = tmp;
            }
        }

        private void ConstruirBanner(Vector2 posTopLeft, Vector2 tamano)
        {
            _textoBannerBase = TextoBannerInicial;
            _bannerTexto = CrearBannerInstruccion(
                ContenedorMecanica,
                posTopLeft,
                tamano,
                TextoBannerInicial,
                new Color(1f, 0.985f, 0.92f, 0.97f),
                null,
                null);
            _bannerTexto.fontSize = 21f;
            _bannerTexto.fontSizeMax = 21f;
            _bannerTexto.fontSizeMin = 13f;
            _bannerRaiz = _bannerTexto.transform.parent as RectTransform;
            RoundedRectangleGraphic g = _bannerRaiz != null ? _bannerRaiz.GetComponent<RoundedRectangleGraphic>() : null;
            if (g != null) g.raycastTarget = true;
        }

        private void ConstruirPanelFinal(Vector2 posTopLeft, Vector2 tamano)
        {
            _panelFinal = CrearPanelLimpio(
                ContenedorMecanica,
                NombrePanelFinal,
                posTopLeft,
                tamano,
                new Color(0.93f, 1f, 0.94f, 0.98f));
            _panelFinal.gameObject.SetActive(false);
            _panelFinalVisible = false;
            _panelFinalAnimado = false;

            GameObject haloGo = new GameObject("HaloInsigniaExplorador", typeof(RectTransform), typeof(Image));
            haloGo.transform.SetParent(_panelFinal, false);
            ConfigurarCentroTopLeft(haloGo.transform as RectTransform, new Vector2(138f, -141f), new Vector2(196f, 196f));
            _haloInsigniaFinal = haloGo.GetComponent<Image>();
            _haloInsigniaFinal.sprite = CargarProp("prop_anillo");
            _haloInsigniaFinal.color = new Color(1f, 0.86f, 0.25f, 0.42f);
            _haloInsigniaFinal.preserveAspect = true;
            _haloInsigniaFinal.raycastTarget = false;

            GameObject insGo = new GameObject("InsigniaExplorador", typeof(RectTransform), typeof(Image));
            insGo.transform.SetParent(_panelFinal, false);
            _insigniaFinalRt = ConfigurarCentroTopLeft(insGo.transform as RectTransform, new Vector2(138f, -141f), new Vector2(172f, 172f));
            _insigniaFinal = insGo.GetComponent<Image>();
            _insigniaFinal.sprite = _spriteInsignia;
            _insigniaFinal.preserveAspect = true;
            _insigniaFinal.raycastTarget = false;
            _escalaInsigniaFinal = _insigniaFinalRt.localScale;

            GameObject tGo = new GameObject("TituloExplorador", typeof(RectTransform), typeof(TextMeshProUGUI));
            tGo.transform.SetParent(_panelFinal, false);
            ConfigurarTopLeft(tGo.transform as RectTransform, new Vector2(252f, -28f), new Vector2(660f, 52f));
            TextMeshProUGUI titulo = tGo.GetComponent<TextMeshProUGUI>();
            titulo.font = Fuente;
            titulo.text = TextoFinalTitulo;
            titulo.fontSize = 34f;
            titulo.fontSizeMin = 22f;
            titulo.fontSizeMax = 34f;
            titulo.enableAutoSizing = true;
            titulo.fontStyle = FontStyles.Bold;
            titulo.alignment = TextAlignmentOptions.MidlineLeft;
            titulo.color = new Color(0.08f, 0.40f, 0.18f, 1f);
            titulo.raycastTarget = false;

            GameObject mGo = new GameObject("MensajeExplorador", typeof(RectTransform), typeof(TextMeshProUGUI));
            mGo.transform.SetParent(_panelFinal, false);
            ConfigurarTopLeft(mGo.transform as RectTransform, new Vector2(252f, -90f), new Vector2(660f, 150f));
            TextMeshProUGUI mensaje = mGo.GetComponent<TextMeshProUGUI>();
            mensaje.font = Fuente;
            mensaje.text = TextoFinalMensaje;
            mensaje.fontSize = 26f;
            mensaje.fontSizeMin = 18f;
            mensaje.fontSizeMax = 26f;
            mensaje.enableAutoSizing = true;
            mensaje.fontStyle = FontStyles.Bold;
            mensaje.alignment = TextAlignmentOptions.MidlineLeft;
            mensaje.color = new Color(0.12f, 0.38f, 0.22f, 1f);
            mensaje.raycastTarget = false;
        }

        private void ConstruirFocos()
        {
            for (int i = 0; i < TOTAL_ENCUENTROS; i++) CrearFoco(i);
        }

        private void CrearFoco(int i)
        {
            if (_focos[i] != null || ContenedorMecanica == null) return;
            Vector2 tamano;
            Vector2 centro = CalcularCentroFoco(i, out tamano);
            GameObject focoGo = new GameObject(NombresFocos[i], typeof(RectTransform), typeof(Image));
            focoGo.transform.SetParent(ContenedorMecanica, false);
            RectTransform foco = focoGo.transform as RectTransform;
            ConfigurarCentroTopLeft(foco, centro, tamano);
            Image img = focoGo.GetComponent<Image>();
            img.sprite = CargarProp("prop_anillo");
            img.color = new Color(1f, 0.88f, 0.32f, 0.95f);
            img.preserveAspect = true;
            img.raycastTarget = false;
            _focos[i] = foco;
            _escalaFoco[i] = foco.localScale;
        }

        /// <summary>Centro y tamaño del foco según la posición normalizada del animal en el marco.</summary>
        private Vector2 CalcularCentroFoco(int i, out Vector2 tamano)
        {
            RectTransform mascara = Vista != null ? Vista.ObtenerMascaraEscena() : null;
            Vector2 posicion = new Vector2(850f, -198f);
            Vector2 tamanoMarco = new Vector2(724f, 407f);
            if (mascara != null)
            {
                posicion = mascara.anchoredPosition;
                tamanoMarco = mascara.rect.size;
            }
            float x = posicion.x + FocosNormalizados[i].x * tamanoMarco.x;
            float y = posicion.y - FocosNormalizados[i].y * tamanoMarco.y;
            float sx = tamanoMarco.x / TamanoFocoReferencia.x;
            float sy = tamanoMarco.y / TamanoFocoReferencia.y;
            tamano = new Vector2(TamanosFocoPorDefecto[i].x * sx, TamanosFocoPorDefecto[i].y * sy);
            return new Vector2(x, y);
        }

        private void ConstruirTarjetasPorDefecto()
        {
            for (int r = 0; r < TOTAL_ENCUENTROS; r++)
            {
                RectTransform contenedor = ObtenerOCrearContenedorRonda(r);
                for (int lado = 0; lado < LADOS_POR_RONDA; lado++)
                {
                    TarjetaSendero tarjeta = CrearTarjetaPorDefecto(r, lado, contenedor);
                    if (tarjeta != null) RegistrarTarjeta(tarjeta);
                }
            }
        }

        private RectTransform ObtenerOCrearContenedorRonda(int ronda)
        {
            if (_contenedoresRonda[ronda] != null) return _contenedoresRonda[ronda];
            Transform existente = ContenedorMecanica != null ? ContenedorMecanica.Find(NombresRondas[ronda]) : null;
            RectTransform contenedor;
            if (existente is RectTransform rt)
            {
                contenedor = rt;
            }
            else
            {
                GameObject go = new GameObject(NombresRondas[ronda], typeof(RectTransform));
                contenedor = go.transform as RectTransform;
                contenedor.SetParent(ContenedorMecanica, false);
                contenedor.anchorMin = Vector2.zero;
                contenedor.anchorMax = Vector2.one;
                contenedor.offsetMin = Vector2.zero;
                contenedor.offsetMax = Vector2.zero;
            }
            _contenedoresRonda[ronda] = contenedor;
            return contenedor;
        }

        private TarjetaSendero CrearTarjetaPorDefecto(int ronda, int lado, RectTransform padre)
        {
            int conducta = ConductasRonda[ronda, lado];
            string etiqueta = EtiquetaConductaPorDefecto(conducta);
            Sprite sprite = SpriteConductaPorDefecto(conducta, ObtenerConfiguracionEfectiva());
            Image haloIgnorado;
            GameObject go = CrearTarjetaInteractiva(
                padre != null ? padre : ContenedorMecanica,
                NombresTarjetas[ronda, lado],
                CentrosTarjetaPorLado[lado],
                TamanoTarjetaSendero,
                sprite,
                etiqueta,
                out haloIgnorado);
            RectTransform rect = go.transform as RectTransform;
            AjustarLayoutTarjeta(rect);
            return CrearTarjetaDesde(rect, ronda, lado, conducta);
        }

        private string EtiquetaConductaPorDefecto(int conducta)
        {
            RetoSeleccionConfiguracion cfg = ObtenerConfiguracionEfectiva();
            if (cfg != null && cfg.Opciones != null && cfg.Opciones.Length > conducta
                && !string.IsNullOrWhiteSpace(cfg.Opciones[conducta]))
            {
                return cfg.Opciones[conducta];
            }
            if (conducta >= 0 && conducta < EtiquetasTarjetaPorDefecto.Length)
            {
                return EtiquetasTarjetaPorDefecto[conducta];
            }
            return EtiquetasTarjetaPorDefecto[1];
        }

        /// <summary>
        /// Reparte la ilustración y la etiqueta dentro de la tarjeta para que las tres imágenes
        /// se vean amplias y los textos de dos líneas no rocen el borde inferior. Solo se aplica
        /// al construir la vista por defecto: si luego se editan en la escena, Play respeta
        /// esas ediciones.
        /// </summary>
        private static void AjustarLayoutTarjeta(RectTransform rect)
        {
            if (rect == null) return;
            Transform il = rect.Find(NombreIlustracion);
            if (il is RectTransform ilRt)
            {
                ilRt.anchorMin = new Vector2(0.08f, 0.28f);
                ilRt.anchorMax = new Vector2(0.92f, 0.93f);
                ilRt.offsetMin = Vector2.zero;
                ilRt.offsetMax = Vector2.zero;
            }
            Transform et = rect.Find(NombreEtiqueta);
            if (et is RectTransform etRt)
            {
                etRt.anchorMin = new Vector2(0.03f, 0.03f);
                etRt.anchorMax = new Vector2(0.97f, 0.27f);
                etRt.offsetMin = Vector2.zero;
                etRt.offsetMax = Vector2.zero;
                TMP_Text tmp = et.GetComponent<TMP_Text>();
                if (tmp != null)
                {
                    tmp.fontSize = 20f;
                    tmp.fontSizeMax = 20f;
                    tmp.fontSizeMin = 13f;
                }
            }
        }

        private Sprite SpriteConductaPorDefecto(int indice, RetoSeleccionConfiguracion cfg)
        {
            Sprite sprite;
            switch (indice)
            {
                case 0: sprite = _spriteAlimentar; break;
                case 1: sprite = _spriteObservar; break;
                default: sprite = _spritePerseguir; break;
            }
            if (sprite == null && cfg != null && cfg.ImagenesOpciones != null && cfg.ImagenesOpciones.Length > indice)
            {
                sprite = cfg.ImagenesOpciones[indice];
            }
            return sprite;
        }

        private TarjetaSendero CrearTarjetaDesde(RectTransform rect, int ronda, int lado, int conducta)
        {
            if (rect == null) return null;
            TarjetaSendero tarjeta = new TarjetaSendero
            {
                indiceConducta = conducta,
                ronda = ronda,
                lado = lado,
                rect = rect,
                fondo = rect.GetComponent<Image>(),
                posicionInicial = rect.anchoredPosition,
                rotacionInicial = rect.localEulerAngles
            };
            Transform il = rect.Find(NombreIlustracion);
            tarjeta.ilustracion = il != null ? il.GetComponent<Image>() : null;
            Transform et = rect.Find(NombreEtiqueta);
            tarjeta.etiqueta = et != null ? et.GetComponent<TMP_Text>() : null;
            if (tarjeta.ilustracion != null && tarjeta.ilustracion.sprite == null)
            {
                tarjeta.ilustracion.sprite = SpriteConductaPorDefecto(conducta, ObtenerConfiguracionEfectiva());
            }
            if (tarjeta.etiqueta != null && string.IsNullOrWhiteSpace(tarjeta.etiqueta.text))
            {
                tarjeta.etiqueta.text = EtiquetaConductaPorDefecto(conducta);
            }
            Transform halo = rect.Find(NombreHalo);
            tarjeta.halo = halo != null ? halo.GetComponent<Image>() : null;
            if (tarjeta.halo != null) tarjeta.halo.gameObject.SetActive(false);
            tarjeta.boton = rect.GetComponent<Button>();
            return tarjeta;
        }

        private void RegistrarTarjeta(TarjetaSendero tarjeta)
        {
            if (tarjeta == null) return;
            _tarjetasRonda[tarjeta.ronda, tarjeta.lado] = tarjeta;
            if (!_tarjetas.Contains(tarjeta)) _tarjetas.Add(tarjeta);
        }

        /// <summary>Muestra solo la ronda actual (en edición, la primera) y oculta las demás.</summary>
        private void ActualizarRondas()
        {
            for (int r = 0; r < TOTAL_ENCUENTROS; r++)
            {
                RectTransform contenedor = _contenedoresRonda[r];
                if (contenedor == null) continue;
                bool activo = !_completado && r == _encuentro;
                contenedor.gameObject.SetActive(activo);
            }
        }

        // ----- Reutilización de la vista previa guardada (Play Mode) -----

        private void VincularVistaGuardada()
        {
            RedimensionarMarcoYEscena(PosicionMarcoSendero, TamanoMarcoSendero, marcoBloqueaRaycast: false);
            CapturarMarcoYFondo();
            Transform cont = ContenedorMecanica;

            // Barra de progreso del sendero.
            Transform progreso = cont != null ? cont.Find(NombreProgreso) : null;
            bool progresoValido = progreso != null;
            if (progreso != null)
            {
                for (int i = 0; i < TOTAL_ENCUENTROS; i++)
                {
                    Transform p = progreso.Find("SenderoParada_" + i);
                    if (p == null) { progresoValido = false; break; }
                    _paradas[i] = p as RectTransform;
                    _etiquetasParada[i] = p.GetComponentInChildren<TMP_Text>(true);
                }
                for (int i = 0; i < _tramos.Length && progresoValido; i++)
                {
                    Transform t = progreso.Find("SenderoTramo_" + i);
                    if (t == null) { progresoValido = false; break; }
                    _tramos[i] = t as RectTransform;
                }
            }
            if (!progresoValido)
            {
                if (progreso != null)
                {
                    progreso.gameObject.SetActive(false);
                    Destroy(progreso.gameObject);
                }
                for (int i = 0; i < TOTAL_ENCUENTROS; i++)
                {
                    _paradas[i] = null;
                    _etiquetasParada[i] = null;
                }
                for (int i = 0; i < _tramos.Length; i++) _tramos[i] = null;
                ConstruirProgreso(new Vector2(829f, -643f), new Vector2(766f, 70f));
            }

            // Banner de instrucción (respeta el texto editado en la escena).
            Transform banner = cont != null ? cont.Find(NombreBanner) : null;
            if (banner != null)
            {
                _bannerRaiz = banner as RectTransform;
                _bannerTexto = banner.GetComponentInChildren<TMP_Text>(true);
                if (_bannerTexto != null && !string.IsNullOrWhiteSpace(_bannerTexto.text))
                {
                    _textoBannerBase = _bannerTexto.text;
                }
                if (_bannerTexto != null && string.IsNullOrWhiteSpace(_bannerTexto.text))
                {
                    _bannerTexto.text = _textoBannerBase;
                }
                if (_bannerRaiz != null) _bannerRaiz.gameObject.SetActive(true);
                ConfigurarInteraccionBanner();
            }
            else
            {
                ConstruirBanner(new Vector2(812f, -733f), new Vector2(800f, 54f));
                ConfigurarInteraccionBanner();
            }

            // Panel final con la insignia (respeta sprites, textos, tamaños y posiciones editados).
            Transform panel = cont != null ? cont.Find(NombrePanelFinal) : null;
            if (panel is RectTransform panelRt)
            {
                _panelFinal = panelRt;
                Transform ins = panel.Find("InsigniaExplorador");
                _insigniaFinalRt = ins as RectTransform;
                _insigniaFinal = ins != null ? ins.GetComponent<Image>() : null;
                Transform haloIns = panel.Find("HaloInsigniaExplorador");
                _haloInsigniaFinal = haloIns != null ? haloIns.GetComponent<Image>() : null;
                _escalaInsigniaFinal = _insigniaFinalRt != null ? _insigniaFinalRt.localScale : Vector3.one;
                _panelFinal.gameObject.SetActive(false);
            }
            else
            {
                ConstruirPanelFinal(new Vector2(864f, -732f), new Vector2(942f, 282f));
            }

            // Focos sobre los animales del sendero.
            for (int i = 0; i < TOTAL_ENCUENTROS; i++)
            {
                Transform foco = cont != null ? cont.Find(NombresFocos[i]) : null;
                if (foco is RectTransform focoRt)
                {
                    _focos[i] = focoRt;
                    _escalaFoco[i] = focoRt.localScale;
                }
            }
            for (int i = 0; i < TOTAL_ENCUENTROS; i++)
            {
                if (_focos[i] == null) CrearFoco(i);
            }

            // Rondas y tarjetas de conducta: se enlazan las guardadas (edición) y solo se
            // reconstruye lo que falte.
            for (int r = 0; r < TOTAL_ENCUENTROS; r++)
            {
                RectTransform contenedor = ObtenerOCrearContenedorRonda(r);
                for (int lado = 0; lado < LADOS_POR_RONDA; lado++)
                {
                    Transform tr = contenedor != null ? contenedor.Find(NombresTarjetas[r, lado]) : null;
                    TarjetaSendero tarjeta = tr is RectTransform rt
                        ? CrearTarjetaDesde(rt, r, lado, ConductasRonda[r, lado])
                        : null;
                    if (tarjeta == null) tarjeta = CrearTarjetaPorDefecto(r, lado, contenedor);
                    if (tarjeta == null) continue;
                    ConfigurarInteraccionTarjeta(tarjeta);
                    RegistrarTarjeta(tarjeta);
                }
            }

            AsegurarFuenteEfectos();
            ActualizarRondas();
            ActualizarProgreso();
            ActualizarFocos();
        }

        private void ConfigurarInteraccionTarjeta(TarjetaSendero tarjeta)
        {
            if (tarjeta == null || tarjeta.rect == null) return;
            if (tarjeta.fondo != null) tarjeta.fondo.raycastTarget = true;
            if (tarjeta.boton == null)
            {
                tarjeta.boton = tarjeta.rect.GetComponent<Button>();
                if (tarjeta.boton == null)
                {
                    tarjeta.boton = tarjeta.rect.gameObject.AddComponent<Button>();
                    tarjeta.boton.transition = Selectable.Transition.None;
                }
            }
            tarjeta.boton.targetGraphic = tarjeta.fondo;
            tarjeta.boton.interactable = true;
            tarjeta.boton.onClick.RemoveAllListeners();
            TarjetaSendero capturada = tarjeta;
            tarjeta.boton.onClick.AddListener(() => AlTocarTarjeta(capturada));
        }

        private void ConfigurarInteraccionBanner()
        {
            if (_bannerRaiz == null) return;
            RoundedRectangleGraphic g = _bannerRaiz.GetComponent<RoundedRectangleGraphic>();
            if (g != null) g.raycastTarget = true;
            Button btn = _bannerRaiz.GetComponent<Button>();
            if (btn == null)
            {
                btn = _bannerRaiz.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
            }
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(NarrarInstruccionManual);
        }

        // ----- Narración y audio -----

        private void AsegurarFuenteEfectos()
        {
            if (_fuenteEfectos != null) return;
            Transform existente = transform.Find("EfectosSenderoAudio");
            if (existente != null)
            {
                _fuenteEfectos = existente.GetComponent<AudioSource>();
                if (_fuenteEfectos == null) _fuenteEfectos = existente.gameObject.AddComponent<AudioSource>();
            }
            else
            {
                GameObject audioGo = new GameObject("EfectosSenderoAudio");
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
        /// Tras la lectura inicial de la pregunta, narra la instrucción del sendero por el
        /// canal de voz único, solo si el modo Lectura está activo. Espera a que termine la
        /// locución inicial para no cortarla ni superponer voces.
        /// </summary>
        private IEnumerator NarrarInstruccionAlIniciar()
        {
            yield return null;
            yield return null;

            if (Vista == null || !RetoSeleccionView.ModoLecturaActivo)
            {
                _corrutinaNarracion = null;
                yield break;
            }

            float limite = Time.realtimeSinceStartup + 15f;
            while (Vista != null && Vista.AudioReproduciendose && Time.realtimeSinceStartup < limite)
            {
                yield return null;
            }

            yield return new WaitForSecondsRealtime(0.25f);

            if (!_completado && Vista != null && RetoSeleccionView.ModoLecturaActivo && !Vista.AudioReproduciendose)
            {
                LocutorSeccionesJuego.HablarSiempreSiLectura(Vista, ClaveAudioInstruccion, _audioInstruccion);
            }
            _corrutinaNarracion = null;
        }

        private void NarrarInstruccionManual()
        {
            if (_completado || Vista == null) return;
            LocutorSeccionesJuego.HablarSiempreSiLectura(Vista, ClaveAudioInstruccion, _audioInstruccion);
            if (Presenter != null && RetoSeleccionView.ModoSenasActivo)
            {
                Presenter.NotificarSeccionSenas(null, "Instrucción", _bannerTexto != null ? _bannerTexto.text : string.Empty);
            }
        }

        private void ReproducirEfecto(string clave, float volumen)
        {
            if (_fuenteEfectos == null || string.IsNullOrWhiteSpace(clave)) return;
            AudioClip clip = LocutorSeccionesJuego.CargarClip(clave);
            if (clip == null) return;
            float vol = Mathf.Clamp01(volumen * PanelConfiguracionAccesibilidad.VolumenLectura);
            if (vol > 0f) _fuenteEfectos.PlayOneShot(clip, vol);
        }

        private string ClaveEfectoAcierto =>
            string.IsNullOrWhiteSpace(_claveEfectoAcierto) ? ClaveEfectoAciertoPorDefecto : _claveEfectoAcierto;

        private string ClaveEfectoFinal =>
            string.IsNullOrWhiteSpace(_claveEfectoFinal) ? ClaveEfectoFinalPorDefecto : _claveEfectoFinal;

        private static AudioClip ObtenerClipLocucion(string clave, AudioClip respaldo)
        {
            AudioClip clip = LocutorSeccionesJuego.CargarClip(clave);
            return clip != null ? clip : respaldo;
        }

        private float DuracionFeedbackError(string clave, AudioClip respaldo)
        {
            AudioClip clip = ObtenerClipLocucion(clave, respaldo);
            float duracion = clip != null ? clip.length + 0.4f : 4.2f;
            return Mathf.Clamp(duracion, 3.4f, 9f);
        }

        // ----- Interacción del sendero -----

        private void AlTocarTarjeta(TarjetaSendero tarjeta)
        {
            if (tarjeta == null || _completado || _bloqueado) return;
            if (tarjeta.ronda != _encuentro) return;

            if (_corrutinaNarracion != null)
            {
                StopCoroutine(_corrutinaNarracion);
                _corrutinaNarracion = null;
            }
            DetenerCorrutinaBanner();
            CancelarFeedbackError();

            if (tarjeta.indiceConducta == 1)
            {
                EjecutarAcierto(tarjeta);
            }
            else
            {
                EjecutarError(tarjeta);
            }
        }

        private void EjecutarAcierto(TarjetaSendero tarjeta)
        {
            int animal = Mathf.Clamp(_encuentro, 0, TOTAL_ENCUENTROS - 1);
            _bloqueado = true;
            _corrutinaAcierto = StartCoroutine(RutinaAcierto(tarjeta, animal));
        }

        private IEnumerator RutinaAcierto(TarjetaSendero tarjeta, int animal)
        {
            bool reducido = PanelConfiguracionAccesibilidad.MovimientoReducidoActivo;
            string mensaje = TextosExito[Mathf.Clamp(animal, 0, TextosExito.Length - 1)];
            if (_bannerTexto != null) _bannerTexto.text = mensaje;

            ReproducirEfecto(ClaveEfectoAcierto, 0.95f);
            MostrarHalo(tarjeta, new Color(0.35f, 0.85f, 0.40f, 0.95f), reducido ? 0.35f : 0.8f);

            if (Efectos != null && ContenedorMecanica != null)
            {
                if (tarjeta != null)
                {
                    Efectos.LanzarDestellos(
                        ContenedorMecanica,
                        CalcularOrigenDestellos(ContenedorMecanica, tarjeta.rect),
                        new Color(1f, 0.90f, 0.35f, 1f),
                        12);
                }
                if (_focos[animal] != null)
                {
                    Efectos.LanzarDestellos(
                        ContenedorMecanica,
                        CalcularOrigenDestellos(ContenedorMecanica, _focos[animal]),
                        new Color(1f, 0.92f, 0.35f, 1f),
                        10);
                }
            }

            bool ultimo = animal >= TOTAL_ENCUENTROS - 1;
            if (!ultimo)
            {
                if (Vista != null)
                {
                    LocutorSeccionesJuego.HablarSiempreSiLectura(Vista, ClaveAudioAcierto, _audioAcierto);
                }
                if (Vista != null && RetoSeleccionView.ModoSenasActivo && Presenter != null)
                {
                    Presenter.NotificarSeccionSenas("acierto", "¡Muy bien!", mensaje);
                }

                float espera = reducido ? 1.4f : 2.4f;
                if (RetoSeleccionView.ModoLecturaActivo)
                {
                    AudioClip clip = ObtenerClipLocucion(ClaveAudioAcierto, _audioAcierto);
                    if (clip != null) espera = Mathf.Max(espera, Mathf.Min(clip.length + 0.25f, 7.5f));
                }
                IniciarRestauracionBanner(espera);
            }

            yield return new WaitForSecondsRealtime(reducido ? 0.22f : 0.55f);

            if (ultimo)
            {
                _completado = true;
                _encuentro = TOTAL_ENCUENTROS;
                ActualizarRondas();
                ActualizarProgreso();
                ActualizarFocos();
                _corrutinaFinal = StartCoroutine(RutinaPanelFinal());
                _corrutinaAcierto = null;
                yield break;
            }

            _encuentro = animal + 1;
            ActualizarRondas();
            ActualizarProgreso();
            ActualizarFocos();
            _bloqueado = false;
            _corrutinaAcierto = null;
        }

        private void EjecutarError(TarjetaSendero tarjeta)
        {
            int conducta = tarjeta.indiceConducta;
            string explicacion = ObtenerExplicacionError(conducta);
            AudioClip respaldo = conducta == 0 ? _audioErrorComida : _audioErrorPerseguir;
            string clave = conducta == 0 ? ClaveAudioErrorComida : ClaveAudioErrorPerseguir;

            if (_bannerTexto != null) _bannerTexto.text = explicacion;
            MostrarIlustracionError(tarjeta);
            MostrarHalo(tarjeta, new Color(0.95f, 0.35f, 0.28f, 0.95f), 0.85f);
            AgitarTarjeta(tarjeta);

            float duracion = DuracionFeedbackError(clave, respaldo);
            _feedbackActivo = true;

            if (Vista != null)
            {
                Vista.MostrarReaccionErrorMecanica(explicacion, duracion);
                LocutorSeccionesJuego.HablarSiempreSiLectura(Vista, clave, respaldo);
            }
            if (RetoSeleccionView.ModoSenasActivo && Presenter != null)
            {
                Presenter.NotificarSeccionSenas("error", "Corrección", explicacion);
            }

            if (_corrutinaFeedback != null) StopCoroutine(_corrutinaFeedback);
            _corrutinaFeedback = StartCoroutine(RutinaFinFeedbackError(duracion));
        }

        private string ObtenerExplicacionError(int conducta)
        {
            RetoSeleccionConfiguracion cfg = ObtenerConfiguracionEfectiva();
            if (cfg != null)
            {
                string texto = cfg.ObtenerExplicacion(conducta);
                if (!string.IsNullOrWhiteSpace(texto)) return texto;
            }
            return conducta == 0 ? TextoErrorComida : TextoErrorPerseguir;
        }

        private IEnumerator RutinaFinFeedbackError(float duracion)
        {
            yield return new WaitForSecondsRealtime(duracion);
            if (_completado)
            {
                _corrutinaFeedback = null;
                yield break;
            }
            _feedbackActivo = false;
            RestaurarFondoSendero();
            if (_bannerTexto != null) _bannerTexto.text = _textoBannerBase;
            for (int i = 0; i < _tarjetas.Count; i++) DesactivarHalo(_tarjetas[i]);
            _corrutinaFeedback = null;
        }

        private void CancelarFeedbackError()
        {
            if (_corrutinaFeedback != null)
            {
                StopCoroutine(_corrutinaFeedback);
                _corrutinaFeedback = null;
            }
            if (_feedbackActivo)
            {
                _feedbackActivo = false;
                if (Vista != null) Vista.MostrarReaccionErrorMecanica(string.Empty, 0.02f);
            }
            for (int i = 0; i < _tarjetas.Count; i++)
            {
                TarjetaSendero t = _tarjetas[i];
                if (t == null) continue;
                DesactivarHalo(t);
                DetenerAgiteTarjeta(t);
            }
            RestaurarFondoSendero();
            if (_bannerTexto != null) _bannerTexto.text = _textoBannerBase;
        }

        private void IniciarRestauracionBanner(float segundos)
        {
            if (_corrutinaBanner != null) StopCoroutine(_corrutinaBanner);
            _corrutinaBanner = StartCoroutine(RestaurarBannerTrasEspera(segundos));
        }

        private IEnumerator RestaurarBannerTrasEspera(float segundos)
        {
            yield return new WaitForSecondsRealtime(segundos);
            if (!_completado && !_feedbackActivo && _bannerTexto != null)
            {
                _bannerTexto.text = _textoBannerBase;
            }
            _corrutinaBanner = null;
        }

        private void DetenerCorrutinaBanner()
        {
            if (_corrutinaBanner != null)
            {
                StopCoroutine(_corrutinaBanner);
                _corrutinaBanner = null;
            }
        }

        // ----- Fondo de error (ilustración de la conducta elegida) -----

        private void MostrarIlustracionError(TarjetaSendero tarjeta)
        {
            if (_imagenMarco == null) return;
            Sprite sprite = tarjeta != null && tarjeta.ilustracion != null ? tarjeta.ilustracion.sprite : null;
            if (sprite == null && tarjeta != null)
            {
                sprite = SpriteConductaPorDefecto(tarjeta.indiceConducta, ObtenerConfiguracionEfectiva());
            }
            if (sprite == null) return;

            if (_spriteFondoSendero == null) _spriteFondoSendero = _imagenMarco.sprite;
            AsegurarFondoError();
            if (_fondoError != null) _fondoError.gameObject.SetActive(true);
            _imagenMarco.sprite = sprite;
            _imagenMarco.preserveAspect = true;
            for (int i = 0; i < TOTAL_ENCUENTROS; i++)
            {
                if (_focos[i] != null) _focos[i].gameObject.SetActive(false);
            }
        }

        private void AsegurarFondoError()
        {
            if (_fondoError != null) return;
            RectTransform mascara = Vista != null ? Vista.ObtenerMascaraEscena() : null;
            if (mascara == null) return;
            GameObject go = new GameObject(NombreFondoError, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(mascara, false);
            RectTransform rt = go.transform as RectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.SetAsFirstSibling();
            Image img = go.GetComponent<Image>();
            img.sprite = null;
            img.color = new Color(0.09f, 0.32f, 0.20f, 1f);
            img.raycastTarget = false;
            go.SetActive(false);
            _fondoError = img;
        }

        private void RestaurarFondoSendero()
        {
            if (_imagenMarco != null && _spriteFondoSendero != null)
            {
                _imagenMarco.sprite = _spriteFondoSendero;
                _imagenMarco.preserveAspect = false;
            }
            if (_fondoError != null) _fondoError.gameObject.SetActive(false);
            if (Application.isPlaying) ActualizarFocos();
        }

        // ----- Animaciones -----

        private void MostrarHalo(TarjetaSendero tarjeta, Color color, float duracion)
        {
            if (tarjeta == null || tarjeta.halo == null) return;
            if (tarjeta.corrutinaHalo != null) StopCoroutine(tarjeta.corrutinaHalo);
            tarjeta.halo.gameObject.SetActive(true);
            Color inicial = color;
            inicial.a = 1f;
            tarjeta.halo.color = inicial;
            tarjeta.corrutinaHalo = StartCoroutine(RutinaHalo(tarjeta, color, duracion));
        }

        private IEnumerator RutinaHalo(TarjetaSendero tarjeta, Color color, float duracion)
        {
            float t = 0f;
            while (t < duracion && tarjeta != null && tarjeta.halo != null)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / duracion);
                Color c = color;
                c.a = Mathf.Lerp(1f, 0f, u * u);
                tarjeta.halo.color = c;
                yield return null;
            }
            if (tarjeta != null)
            {
                if (tarjeta.halo != null) tarjeta.halo.gameObject.SetActive(false);
                tarjeta.corrutinaHalo = null;
            }
        }

        private void DesactivarHalo(TarjetaSendero tarjeta)
        {
            if (tarjeta == null) return;
            if (tarjeta.corrutinaHalo != null)
            {
                StopCoroutine(tarjeta.corrutinaHalo);
                tarjeta.corrutinaHalo = null;
            }
            if (tarjeta.halo != null) tarjeta.halo.gameObject.SetActive(false);
        }

        private void AgitarTarjeta(TarjetaSendero tarjeta)
        {
            if (tarjeta == null || tarjeta.rect == null) return;
            if (tarjeta.corrutinaAgite != null) StopCoroutine(tarjeta.corrutinaAgite);
            tarjeta.rect.anchoredPosition = tarjeta.posicionInicial;
            tarjeta.rect.localEulerAngles = tarjeta.rotacionInicial;
            tarjeta.corrutinaAgite = StartCoroutine(AgitarTarjetaRutina(tarjeta));
        }

        private IEnumerator AgitarTarjetaRutina(TarjetaSendero tarjeta)
        {
            bool reducido = PanelConfiguracionAccesibilidad.MovimientoReducidoActivo;
            float duracion = reducido ? 0.16f : 0.46f;
            float amplitud = reducido ? 2.5f : 7f;
            float t = 0f;
            while (t < duracion && tarjeta != null && tarjeta.rect != null)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / duracion);
                float decaimiento = 1f - u;
                float onda = Mathf.Sin(u * Mathf.PI * 6f) * decaimiento;
                tarjeta.rect.anchoredPosition = tarjeta.posicionInicial + new Vector2(onda * amplitud, 0f);
                Vector3 rotacion = tarjeta.rotacionInicial;
                rotacion.z += onda * 1.6f;
                tarjeta.rect.localEulerAngles = rotacion;
                yield return null;
            }
            if (tarjeta != null)
            {
                if (tarjeta.rect != null)
                {
                    tarjeta.rect.anchoredPosition = tarjeta.posicionInicial;
                    tarjeta.rect.localEulerAngles = tarjeta.rotacionInicial;
                }
                tarjeta.corrutinaAgite = null;
            }
        }

        private void DetenerAgiteTarjeta(TarjetaSendero tarjeta)
        {
            if (tarjeta == null) return;
            if (tarjeta.corrutinaAgite != null)
            {
                StopCoroutine(tarjeta.corrutinaAgite);
                tarjeta.corrutinaAgite = null;
            }
            if (tarjeta.rect != null)
            {
                tarjeta.rect.anchoredPosition = tarjeta.posicionInicial;
                tarjeta.rect.localEulerAngles = tarjeta.rotacionInicial;
            }
        }

        private static Vector2 CalcularOrigenDestellos(RectTransform contenedor, RectTransform elemento)
        {
            if (contenedor == null || elemento == null) return Vector2.zero;
            Vector3 local = contenedor.InverseTransformPoint(elemento.position);
            Vector2 centro = contenedor.rect.center;
            return new Vector2(local.x - centro.x, local.y - centro.y);
        }

        // ----- Progreso visual -----

        private void ActualizarProgreso()
        {
            Color bordePendiente = new Color(0.62f, 0.66f, 0.61f, 0.90f);
            Color rellenoPendiente = new Color(0.90f, 0.91f, 0.87f, 0.96f);
            Color textoPendiente = new Color(0.38f, 0.42f, 0.36f, 1f);
            Color bordeActual = new Color(0.95f, 0.72f, 0.14f, 1f);
            Color rellenoActual = new Color(1f, 0.96f, 0.78f, 1f);
            Color textoActual = new Color(0.10f, 0.42f, 0.20f, 1f);
            Color bordeCompleto = new Color(0.15f, 0.56f, 0.24f, 1f);
            Color rellenoCompleto = new Color(0.84f, 0.96f, 0.86f, 1f);
            Color textoCompleto = new Color(0.08f, 0.38f, 0.16f, 1f);

            for (int i = 0; i < TOTAL_ENCUENTROS; i++)
            {
                RectTransform parada = _paradas[i];
                if (parada == null) continue;
                if (i < _encuentro)
                {
                    PintarPanel(parada, bordeCompleto, rellenoCompleto, _etiquetasParada[i], textoCompleto);
                }
                else if (i == _encuentro)
                {
                    PintarPanel(parada, bordeActual, rellenoActual, _etiquetasParada[i], textoActual);
                }
                else
                {
                    PintarPanel(parada, bordePendiente, rellenoPendiente, _etiquetasParada[i], textoPendiente);
                }
            }

            for (int i = 0; i < _tramos.Length; i++)
            {
                RectTransform tramo = _tramos[i];
                if (tramo == null) continue;
                bool desbloqueado = i < _encuentro;
                if (desbloqueado)
                {
                    PintarPanel(tramo, new Color(0.15f, 0.56f, 0.24f, 1f), new Color(0.36f, 0.78f, 0.42f, 1f), null, null);
                }
                else
                {
                    PintarPanel(tramo, new Color(0.72f, 0.74f, 0.71f, 1f), new Color(0.82f, 0.84f, 0.80f, 1f), null, null);
                }
            }
        }

        private static void PintarPanel(RectTransform panel, Color colorBorde, Color colorRelleno, TMP_Text texto, Color? colorTexto)
        {
            if (panel == null) return;
            RoundedRectangleGraphic borde = panel.GetComponent<RoundedRectangleGraphic>();
            if (borde != null) borde.color = colorBorde;
            Transform rellenoTr = panel.Find("Relleno");
            RoundedRectangleGraphic relleno = rellenoTr != null ? rellenoTr.GetComponent<RoundedRectangleGraphic>() : null;
            if (relleno != null) relleno.color = colorRelleno;
            if (texto != null && colorTexto.HasValue) texto.color = colorTexto.Value;
        }

        private void ActualizarFocos()
        {
            bool edicion = !Application.isPlaying;
            for (int i = 0; i < TOTAL_ENCUENTROS; i++)
            {
                RectTransform foco = _focos[i];
                if (foco == null) continue;
                if (edicion)
                {
                    foco.gameObject.SetActive(true);
                    foco.localScale = _escalaFoco[i];
                    continue;
                }
                bool activo = !_completado && i == _encuentro;
                foco.gameObject.SetActive(activo);
                if (!activo) foco.localScale = _escalaFoco[i];
            }
        }

        #region Panel final

        private IEnumerator RutinaPanelFinal()
        {
            bool reducido = PanelConfiguracionAccesibilidad.MovimientoReducidoActivo;
            DetenerCorrutinaBanner();
            ActualizarRondas();

            for (int i = 0; i < _tarjetas.Count; i++)
            {
                TarjetaSendero t = _tarjetas[i];
                if (t == null) continue;
                DesactivarHalo(t);
                DetenerAgiteTarjeta(t);
                if (t.boton != null) t.boton.interactable = false;
            }
            if (_bannerRaiz != null) _bannerRaiz.gameObject.SetActive(false);
            if (_panelFinal != null)
            {
                _panelFinal.SetAsLastSibling();
                _panelFinal.gameObject.SetActive(true);
                _panelFinalVisible = true;
                _panelFinalAnimado = false;
            }

            ReproducirEfecto(ClaveEfectoFinal, 1f);
            if (Efectos != null && _panelFinal != null && _insigniaFinalRt != null)
            {
                Efectos.LanzarDestellos(
                    _panelFinal,
                    CalcularOrigenDestellos(_panelFinal, _insigniaFinalRt),
                    new Color(1f, 0.92f, 0.35f, 1f),
                    18);
            }
            if (_panelFinal != null) StartCoroutine(AnimarEntradaPanelFinal());

            yield return new WaitForSecondsRealtime(reducido ? 1.5f : 2.8f);

            _corrutinaFinal = null;
            CompletarReto(Configuracion != null ? Configuracion.IndiceCorrecto : 1);
        }

        private IEnumerator AnimarEntradaPanelFinal()
        {
            _panelFinalAnimado = false;
            if (_insigniaFinalRt == null)
            {
                _panelFinalAnimado = true;
                yield break;
            }
            if (PanelConfiguracionAccesibilidad.MovimientoReducidoActivo)
            {
                _insigniaFinalRt.localScale = _escalaInsigniaFinal;
                _panelFinalAnimado = true;
                yield break;
            }

            float duracion = 0.55f;
            float t = 0f;
            while (t < duracion && _insigniaFinalRt != null)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / duracion);
                float inv = u - 1f;
                float easeBack = 1f + 2.70158f * inv * inv * inv + 1.70158f * inv * inv;
                _insigniaFinalRt.localScale = _escalaInsigniaFinal * Mathf.Lerp(0.55f, 1f, easeBack);
                yield return null;
            }
            if (_insigniaFinalRt != null) _insigniaFinalRt.localScale = _escalaInsigniaFinal;
            _panelFinalAnimado = true;
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            bool reducido = PanelConfiguracionAccesibilidad.MovimientoReducidoActivo;
            if (reducido) return;

            float t = Time.unscaledTime;
            if (!_completado && _encuentro >= 0 && _encuentro < TOTAL_ENCUENTROS)
            {
                RectTransform foco = _focos[_encuentro];
                if (foco != null && foco.gameObject.activeSelf)
                {
                    float s = 1f + 0.035f * Mathf.Sin(t * 2.6f);
                    foco.localScale = _escalaFoco[_encuentro] * s;
                }
            }

            if (_panelFinalVisible && _panelFinalAnimado && _panelFinal != null)
            {
                float s = 1f + 0.06f * Mathf.Sin(t * 4f);
                if (_insigniaFinalRt != null) _insigniaFinalRt.localScale = _escalaInsigniaFinal * s;
                if (_haloInsigniaFinal != null)
                {
                    Color c = _haloInsigniaFinal.color;
                    c.a = 0.34f + 0.16f * (0.5f + 0.5f * Mathf.Sin(t * 3.2f));
                    _haloInsigniaFinal.color = c;
                }
            }
        }

        #endregion

        protected override void AlReintentar()
        {
            StopAllCoroutines();
            _corrutinaNarracion = null;
            _corrutinaBanner = null;
            _corrutinaFeedback = null;
            _corrutinaAcierto = null;
            _corrutinaFinal = null;
            _bloqueado = false;
            _feedbackActivo = false;
            _completado = false;
            _panelFinalVisible = false;
            _panelFinalAnimado = false;
            _encuentro = 0;

            RestaurarFondoSendero();
            if (_bannerRaiz != null) _bannerRaiz.gameObject.SetActive(true);
            if (_bannerTexto != null) _bannerTexto.text = _textoBannerBase;
            if (_panelFinal != null) _panelFinal.gameObject.SetActive(false);
            if (_insigniaFinalRt != null) _insigniaFinalRt.localScale = _escalaInsigniaFinal;
            if (_haloInsigniaFinal != null) _haloInsigniaFinal.color = new Color(1f, 0.86f, 0.25f, 0.42f);

            for (int i = 0; i < _tarjetas.Count; i++)
            {
                TarjetaSendero t = _tarjetas[i];
                if (t == null) continue;
                DesactivarHalo(t);
                t.corrutinaAgite = null;
                if (t.rect != null)
                {
                    t.rect.anchoredPosition = t.posicionInicial;
                    t.rect.localEulerAngles = t.rotacionInicial;
                }
                if (t.boton != null) t.boton.interactable = true;
            }

            ActualizarRondas();
            ActualizarProgreso();
            ActualizarFocos();
        }

        private RetoSeleccionConfiguracion ObtenerConfiguracionEfectiva()
        {
            return Configuracion != null ? Configuracion : _configuracionEdicion;
        }

        /// <summary>
        /// Asigna las ilustraciones y locuciones editables del sendero desde el generador
        /// de la escena. Después pueden ajustarse en el Inspector del componente.
        /// </summary>
        public void AsignarRecursosSendero(
            Sprite alimentar,
            Sprite observar,
            Sprite perseguir,
            Sprite insignia,
            AudioClip instruccion,
            AudioClip acierto,
            AudioClip errorComida,
            AudioClip errorPerseguir)
        {
            _spriteAlimentar = alimentar;
            _spriteObservar = observar;
            _spritePerseguir = perseguir;
            _spriteInsignia = insignia;
            _audioInstruccion = instruccion;
            _audioAcierto = acierto;
            _audioErrorComida = errorComida;
            _audioErrorPerseguir = errorPerseguir;
        }

#if UNITY_EDITOR
        /// <summary>
        /// Construye una vista previa estática del sendero dentro de la escena (solo editor)
        /// para poder revisar y editar tarjetas, textos, imágenes y distribución sin entrar
        /// en Play Mode. En Play se reutiliza esta misma jerarquía y se respetan los ajustes.
        /// </summary>
        public void GenerarVistaPreviaEdicion(
            RectTransform contenedor,
            RetoSeleccionView vista,
            TMP_FontAsset fuente,
            RetoSeleccionConfiguracion configuracion)
        {
            ContenedorMecanica = contenedor;
            Vista = vista;
            Fuente = fuente;
            _configuracionEdicion = configuracion;
            ConstruirMecanica();
            _configuracionEdicion = null;
        }
#endif
    }
}
