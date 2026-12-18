using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace GuardianesAmazonicos.Views
{
    /// <summary>
    /// Vista pasiva de bienvenida y cierre de nivel. Delega la reproducción LSEC a
    /// <see cref="ControladorVideoSenas"/> y el audio/accesibilidad a <see cref="ControladorAudioReto"/>.
    /// </summary>
    public sealed class BienvenidaNivelView : MonoBehaviour, IBienvenidaView
    {
        private const string VIDEO_BIENVENIDA_DEFECTO = "BienvenidaLSEC.mp4";
        private const string VIDEO_RECOMPENSA_DEFECTO = "senas_nivel_01_recompensa.mp4";
        private const string VIDEO_RECOMPENSA_NIVEL2 = "senas_nivel_02_recompensa.mp4";
        private const string MENSAJE_VIDEO_PENDIENTE =
            "El video de bienvenida en lengua de señas está pendiente de grabación con la intérprete aprobada.";

        [Header("Contenido")]
        [SerializeField] private string _archivoVideoSenas;
        [SerializeField] private TMP_Text _textoProgreso;
        [SerializeField] private TMP_Text _textoEstadoSenas;

        [Header("Controles")]
        [SerializeField] private Button _botonComenzar;
        [SerializeField] private Button _botonAudio;
        [SerializeField] private Button _botonSenas;
        [SerializeField] private Button _botonCerrarSenas;
        [SerializeField] private Button _botonReproducirSenas;
        [SerializeField] private Button _botonRegresar;
        [SerializeField] private Button _botonAvanzar;
        [SerializeField] private Button _botonInicio;
        [SerializeField] private Button _botonConfiguracion;

        [Header("Canales multimodales")]
        [SerializeField] private AudioSource _fuenteAudio;
        [SerializeField] private VideoPlayer _reproductorSenas;
        [SerializeField] private RawImage _pantallaVideo;
        [SerializeField] private GameObject _panelSenas;
        [SerializeField] private CanvasGroup _capaBase;
        [SerializeField] private AnimacionPersonajePNG _animacionPersonaje;

        private readonly ControladorVideoSenas _controladorVideo = new ControladorVideoSenas();
        private GameObject _panelConfiguracion;
        private GameObject _panelInsigniaNivel1;
        private PanelSenasLateral _panelSenasLateral;
        private BarraProgresoCabecera _barraProgreso;
        private Mecanicas.EfectosAmbienteSelva _efectos;
        private bool _contenidoDesplazadoPorSenas;
        private readonly System.Collections.Generic.Dictionary<RectTransform, Vector2> _posicionesOriginales =
            new System.Collections.Generic.Dictionary<RectTransform, Vector2>();

        public event Action OnComenzarSolicitado;
        public event Action OnAudioSolicitado;
        public event Action OnSenasSolicitadas;
        public event Action OnCerrarSenasSolicitado;
        public event Action OnReproducirSenasSolicitado;
        public event Action OnRegresarSolicitado;
        public event Action OnAvanzarSolicitado;
        public event Action OnInicioSolicitado;
        public event Action OnConfiguracionSolicitada;

        public bool ConfiguracionVisible => _panelConfiguracion != null && _panelConfiguracion.activeSelf;

        private void OnEnable()
        {
            ControladorAudioReto.Escuchar(_botonComenzar, EmitirComenzar);
            ControladorAudioReto.Escuchar(_botonAudio, EmitirAudio);
            ControladorAudioReto.Escuchar(_botonSenas, EmitirSenas);
            ControladorAudioReto.Escuchar(_botonCerrarSenas, EmitirCerrarSenas);
            ControladorAudioReto.Escuchar(_botonReproducirSenas, EmitirReproducirSenas);
            ControladorAudioReto.Escuchar(_botonRegresar, EmitirRegresar);
            ControladorAudioReto.Escuchar(_botonAvanzar, EmitirAvanzar);
            ControladorAudioReto.Escuchar(_botonInicio, EmitirInicio);
            ControladorAudioReto.Escuchar(_botonConfiguracion, EmitirConfiguracion);
        }

        private void OnDisable()
        {
            ControladorAudioReto.Olvidar(_botonComenzar, EmitirComenzar);
            ControladorAudioReto.Olvidar(_botonAudio, EmitirAudio);
            ControladorAudioReto.Olvidar(_botonSenas, EmitirSenas);
            ControladorAudioReto.Olvidar(_botonCerrarSenas, EmitirCerrarSenas);
            ControladorAudioReto.Olvidar(_botonReproducirSenas, EmitirReproducirSenas);
            ControladorAudioReto.Olvidar(_botonRegresar, EmitirRegresar);
            ControladorAudioReto.Olvidar(_botonAvanzar, EmitirAvanzar);
            ControladorAudioReto.Olvidar(_botonInicio, EmitirInicio);
            ControladorAudioReto.Olvidar(_botonConfiguracion, EmitirConfiguracion);

            ControladorAudioReto.Detener(_fuenteAudio);
            _controladorVideo.Detener(_reproductorSenas, _pantallaVideo);
        }

        private void Start()
        {
            PanelConfiguracionAccesibilidad.AplicarPreferencias(_fuenteAudio);
            UnificarTipografia();
            if (_animacionPersonaje != null) _animacionPersonaje.ReproducirContinuo();
            ControladorAudioReto.AplicarEstiloBotonLectura(_botonAudio, RetoSeleccionView.ModoLecturaActivo);
            ActualizarEstadoVisualSenas(RetoSeleccionView.ModoSenasActivo);

            if (_fuenteAudio != null && _fuenteAudio.clip == null)
            {
                string nombre = SceneManager.GetActiveScene().name;
                if (nombre.IndexOf("HU23", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    nombre.IndexOf("Animales", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    _fuenteAudio.clip = Mecanicas.LocutorSeccionesJuego.CargarClip("n2_recompensa");
                }
            }

            if (RetoSeleccionView.ModoLecturaActivo && _fuenteAudio != null && _fuenteAudio.clip != null)
            {
                ControladorAudioReto.Reproducir(_fuenteAudio, _fuenteAudio.clip);
            }

            RectTransform raiz = _capaBase != null ? _capaBase.transform.parent as RectTransform : transform as RectTransform;
            PanelConfiguracionAccesibilidad.AgregarBotonSalirEnCabecera(
                raiz, _botonRegresar, _botonAvanzar, _botonInicio, _botonConfiguracion,
                _textoProgreso != null ? _textoProgreso.font : null);

            if (_capaBase != null)
            {
                _efectos = Mecanicas.EfectosAmbienteSelva.Adjuntar(_capaBase.transform as RectTransform, 14);
            }

            if (RetoSeleccionView.ModoSenasActivo)
            {
                MostrarPanelSenas();
            }

            ControladorAudioReto.EnfocarControl(_botonComenzar);
        }

        private void UnificarTipografia()
        {
            TMP_FontAsset fuenteOficial = EstiloInterfazJuego.ResolverFuenteOficial(
                _textoProgreso != null ? _textoProgreso.font : null);
            if (fuenteOficial == null) return;

            Canvas canvas = GetComponentInChildren<Canvas>(true);
            if (canvas == null && _capaBase != null) canvas = _capaBase.GetComponentInParent<Canvas>();
            if (canvas == null) return;

            foreach (TMP_Text tmp in canvas.GetComponentsInChildren<TMP_Text>(true))
            {
                if (tmp == null) continue;
                tmp.font = fuenteOficial;
                if (tmp.overflowMode == TextOverflowModes.Ellipsis) tmp.overflowMode = TextOverflowModes.Truncate;
            }
        }

        public void MostrarProgreso(int escenaActual, int totalEscenas)
        {
            if (_textoProgreso != null)
            {
                _textoProgreso.text = ControladorAudioReto.FormatearProgreso(escenaActual, totalEscenas);
            }

            if (_barraProgreso == null)
            {
                RectTransform cabecera = _capaBase != null
                    ? _capaBase.transform.Find("Cabecera") as RectTransform
                    : null;
                if (cabecera == null && _botonConfiguracion != null)
                {
                    cabecera = _botonConfiguracion.transform.parent as RectTransform;
                }
                _barraProgreso = BarraProgresoCabecera.Adjuntar(cabecera, _textoProgreso != null ? _textoProgreso.font : null);
            }

            if (_barraProgreso != null)
            {
                _barraProgreso.Actualizar(escenaActual, totalEscenas);
            }
        }

        public void PermitirNavegacion(bool regresar, bool avanzar)
        {
            AplicarEstadoBotonNav(_botonRegresar, regresar);
            AplicarEstadoBotonNav(_botonAvanzar, avanzar);
        }

        private static void AplicarEstadoBotonNav(Button boton, bool permitido)
        {
            if (boton == null) return;
            boton.interactable = permitido;
            CanvasGroup grupo = boton.GetComponent<CanvasGroup>();
            if (grupo == null) grupo = boton.gameObject.AddComponent<CanvasGroup>();
            grupo.alpha = permitido ? 1f : 0.35f;
        }

        /// <summary>
        /// Muestra la entrega oficial de la Insignia del Nivel 1 (Hoja del Explorador) con
        /// el mismo estilo de celebración que el Nivel 2, sincronizando audio y LSEC.
        /// </summary>
        public void MostrarInsigniaNivel1(Action alContinuar)
        {
            RectTransform raiz = _capaBase != null ? _capaBase.transform.parent as RectTransform : transform as RectTransform;
            if (raiz == null) { alContinuar?.Invoke(); return; }

            if (_panelInsigniaNivel1 == null)
            {
                TMP_FontAsset fuente = EstiloInterfazJuego.ResolverFuenteOficial(_textoProgreso != null ? _textoProgreso.font : null);
                _panelInsigniaNivel1 = EstiloInterfazJuego.CrearContenedorModal(
                    raiz, "PanelInsigniaNivel1", "TarjetaInsigniaNivel1", new Vector2(700f, 620f), 20, out RectTransform tarjeta);

                GameObject imgGo = new GameObject("InsigniaHoja", typeof(RectTransform), typeof(Image));
                imgGo.transform.SetParent(tarjeta, false);
                RectTransform irt = imgGo.transform as RectTransform;
                irt.anchorMin = new Vector2(0.5f, 1f);
                irt.anchorMax = new Vector2(0.5f, 1f);
                irt.pivot = new Vector2(0.5f, 1f);
                irt.anchoredPosition = new Vector2(0f, -46f);
                irt.sizeDelta = new Vector2(310f, 240f);
                Image img = imgGo.GetComponent<Image>();
                img.sprite = Resources.Load<Sprite>("UI/InsigniaNivel1");
                img.preserveAspect = true;
                img.raycastTarget = false;

                TMP_Text tit = EstiloInterfazJuego.CrearTexto(
                    tarjeta, "TituloInsigniaN1", "¡Insignia del Nivel 1 obtenida!",
                    new Vector2(40f, -296f), new Vector2(620f, 56f), 32f,
                    new Color(0.11f, 0.44f, 0.22f, 1f), TextAlignmentOptions.Center, fuente);
                tit.fontStyle = FontStyles.Bold;

                EstiloInterfazJuego.CrearTexto(
                    tarjeta, "DescInsigniaN1",
                    "Ganaste la Hoja del Explorador.\n¡Ya conoces los animales, plantas y ríos de la selva!",
                    new Vector2(54f, -358f), new Vector2(592f, 96f), 23f,
                    EstiloInterfazJuego.TintaOscura, TextAlignmentOptions.Center, fuente);

                Button btnCont = EstiloInterfazJuego.CrearBotonPildora(
                    tarjeta, "BotonContinuarNivel2", "¡CONTINUAR AL NIVEL 2!",
                    new Vector2(120f, -476f), new Vector2(460f, 92f),
                    EstiloInterfazJuego.VarianteBoton.Verde, fuente, 26f);
                btnCont.onClick.AddListener(() =>
                {
                    if (_panelInsigniaNivel1 != null) _panelInsigniaNivel1.SetActive(false);
                    alContinuar?.Invoke();
                });
            }

            _panelInsigniaNivel1.SetActive(true);
            if (_panelSenasLateral != null && _panelSenasLateral.EstaVisible)
            {
                CentrarTarjetaInsigniaNivel1ParaSenas(true);
                _panelSenasLateral.ActualizarSeccion(
                    VIDEO_RECOMPENSA_DEFECTO,
                    "Insignia Nivel 1",
                    "¡Insignia obtenida! Ganaste la Hoja del Explorador. Continúa al Nivel 2.");
            }
            if (RetoSeleccionView.ModoLecturaActivo)
            {
                ReproducirClipOActual("n1_insignia");
            }
            if (_efectos != null && _panelInsigniaNivel1.transform.Find("TarjetaInsigniaNivel1") is RectTransform tRt)
            {
                _efectos.LanzarDestellos(tRt, new Vector2(0f, 80f), new Color(1f, 0.90f, 0.24f, 1f), 18);
            }
            ControladorAudioReto.EnfocarControl(_panelInsigniaNivel1.GetComponentInChildren<Button>());
        }

        private void CentrarTarjetaInsigniaNivel1ParaSenas(bool desplazar)
        {
            if (_panelInsigniaNivel1 == null) return;
            RectTransform tarjeta = _panelInsigniaNivel1.transform.Find("TarjetaInsigniaNivel1") as RectTransform;
            if (tarjeta == null) return;
            // Centrado en la zona derecha libre [758..1898] (offset +368 desde centro 960 -> 1328)
            tarjeta.anchoredPosition = desplazar ? new Vector2(368f, 0f) : Vector2.zero;
        }

        public void ActualizarSenasRecompensa(string seccion, string texto)
        {
            if (_panelSenasLateral != null && _panelSenasLateral.EstaVisible)
            {
                _panelSenasLateral.ActualizarSeccion(ResolverArchivoVideoSenas(), seccion, texto);
            }
        }

        public void MostrarConfiguracion()
        {
            if (_panelConfiguracion == null)
            {
                RectTransform raiz = _capaBase != null ? _capaBase.transform.parent as RectTransform : transform as RectTransform;
                _panelConfiguracion = PanelConfiguracionAccesibilidad.Construir(
                    raiz, _fuenteAudio, CerrarConfiguracion, _textoProgreso != null ? _textoProgreso.font : null);
            }

            if (_panelConfiguracion == null) return;
            _panelConfiguracion.transform.SetAsLastSibling();
            _panelConfiguracion.SetActive(true);
            BloquearCapaBase(true);
            ControladorAudioReto.EnfocarControl(_panelConfiguracion.GetComponentInChildren<Button>());
        }

        public void CerrarConfiguracion()
        {
            if (_panelConfiguracion != null) _panelConfiguracion.SetActive(false);
            BloquearCapaBase(false);
            ControladorAudioReto.EnfocarControl(_botonConfiguracion);
        }

        public void ReproducirBienvenida()
        {
            RetoSeleccionView.ModoLecturaActivo = !RetoSeleccionView.ModoLecturaActivo;
            ControladorAudioReto.AplicarEstiloBotonLectura(_botonAudio, RetoSeleccionView.ModoLecturaActivo);
            ActualizarEstadoVisualSenas(RetoSeleccionView.ModoSenasActivo);

            if (_fuenteAudio == null || _fuenteAudio.clip == null) return;
            if (!RetoSeleccionView.ModoLecturaActivo)
            {
                ControladorAudioReto.Detener(_fuenteAudio);
                return;
            }

            ControladorAudioReto.Reproducir(_fuenteAudio, _fuenteAudio.clip);
        }

        public void DetenerAudio() => ControladorAudioReto.Detener(_fuenteAudio);

        /// <summary>Reproduce la locución configurada sin invertir el estado del botón Lectura.</summary>
        public void ReproducirAudioActualSinAlternar()
        {
            if (_fuenteAudio != null && _fuenteAudio.clip != null)
            {
                ControladorAudioReto.Reproducir(_fuenteAudio, _fuenteAudio.clip);
            }
        }

        /// <summary>Reproduce un clip de AudioSecciones (con respaldo al audio de escena) sin alternar el botón Lectura.</summary>
        public void ReproducirClipOActual(string claveSeccion)
        {
            if (_fuenteAudio == null) return;
            AudioClip clip = !string.IsNullOrWhiteSpace(claveSeccion)
                ? Mecanicas.LocutorSeccionesJuego.CargarClip(claveSeccion)
                : null;
            if (clip == null) clip = _fuenteAudio.clip;
            if (clip != null) ControladorAudioReto.Reproducir(_fuenteAudio, clip);
        }

        private void ActualizarEstadoVisualSenas(bool activo)
        {
            if (_botonSenas == null) return;
            Outline contorno = _botonSenas.GetComponent<Outline>();
            if (activo && contorno == null) contorno = _botonSenas.gameObject.AddComponent<Outline>();
            if (contorno != null)
            {
                contorno.enabled = activo;
                contorno.effectColor = new Color(1f, 0.90f, 0.22f, 1f);
                contorno.effectDistance = new Vector2(4f, -4f);
            }
            _botonSenas.transform.localScale = activo ? Vector3.one * 1.07f : Vector3.one;
        }

        public void MostrarPanelSenas()
        {
            if (_panelSenasLateral != null && _panelSenasLateral.EstaVisible)
            {
                CerrarPanelSenas();
                return;
            }

            RetoSeleccionView.ModoSenasActivo = true;
            ActualizarEstadoVisualSenas(true);
            ControladorAudioReto.Activar(_panelSenas, false);
            _controladorVideo.Detener(_reproductorSenas, _pantallaVideo);

            if (_panelSenasLateral == null)
            {
                RectTransform raiz = _capaBase != null ? _capaBase.transform.parent as RectTransform : transform as RectTransform;
                _panelSenasLateral = PanelSenasLateral.Crear(raiz, _textoProgreso != null ? _textoProgreso.font : null, CerrarPanelSenas);
            }

            if (_animacionPersonaje != null) _animacionPersonaje.gameObject.SetActive(false);
            DesplazarContenidoParaSenas(true);
            BloquearCapaBase(false);

            string nombreEscena = SceneManager.GetActiveScene().name;
            bool esRecompensa = nombreEscena.IndexOf("Recompensa", StringComparison.OrdinalIgnoreCase) >= 0;
            bool esRecompensaNivel2 = esRecompensa &&
                (nombreEscena.IndexOf("HU23", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 nombreEscena.IndexOf("Animales", StringComparison.OrdinalIgnoreCase) >= 0);

            bool insigniaN1Visible = _panelInsigniaNivel1 != null && _panelInsigniaNivel1.activeSelf;
            Transform panelRecN2 = _capaBase != null && _capaBase.transform.parent != null
                ? _capaBase.transform.parent.Find("PanelRecompensa")
                : null;
            bool insigniaN2Visible = panelRecN2 != null && panelRecN2.gameObject.activeSelf;

            string seccion;
            string subtitulo;
            if (insigniaN1Visible)
            {
                seccion = "Insignia Nivel 1";
                subtitulo = "¡Insignia obtenida! Ganaste la Hoja del Explorador. Continúa al Nivel 2.";
            }
            else if (insigniaN2Visible)
            {
                seccion = "Insignia obtenida";
                subtitulo = "¡Insignia obtenida! Eres un verdadero Guardián de los Animales.";
            }
            else if (esRecompensaNivel2)
            {
                seccion = "Recompensa";
                subtitulo = "¡Felicidades, Guardián de los Animales! Completaste el Nivel 2 y ganaste tu insignia.";
            }
            else if (esRecompensa)
            {
                seccion = "Recompensa";
                subtitulo = "¡Felicidades, guardián! Completaste todas las actividades del Nivel 1.";
            }
            else
            {
                seccion = "Bienvenida";
                subtitulo = "¡Hola, guardián! Bienvenido a la selva amazónica. Presiona Comenzar para iniciar la aventura.";
            }

            _panelSenasLateral?.Mostrar(ResolverArchivoVideoSenas(), seccion, subtitulo);
        }

        public void CerrarPanelSenas()
        {
            RetoSeleccionView.ModoSenasActivo = false;
            ActualizarEstadoVisualSenas(false);
            _controladorVideo.Detener(_reproductorSenas, _pantallaVideo);
            ControladorAudioReto.Activar(_panelSenas, false);
            if (_panelSenasLateral != null) _panelSenasLateral.Ocultar();
            DesplazarContenidoParaSenas(false);
            if (_animacionPersonaje != null) _animacionPersonaje.gameObject.SetActive(true);
            BloquearCapaBase(false);
            ControladorAudioReto.EnfocarControl(_botonComenzar);
        }

        private void DesplazarContenidoParaSenas(bool desplazar)
        {
            if (_contenidoDesplazadoPorSenas == desplazar || _capaBase == null) return;
            _contenidoDesplazadoPorSenas = desplazar;

            // 1. Centrar como un solo bloque rígido los hijos de Bienvenida Y los hermanos móviles en CapaBase
            //    (p. ej. ImagenPresentacion / Hoja del Explorador en Escena12_Recompensa_final)
            Transform contenedorBienvenida = _capaBase.transform.Find("Bienvenida");
            if (contenedorBienvenida != null)
            {
                PanelSenasLateral.AjustarBloqueEnZonaDerecha(
                    new[] { contenedorBienvenida.gameObject, _capaBase.gameObject },
                    desplazar,
                    _posicionesOriginales);
            }
            else
            {
                PanelSenasLateral.AjustarContenedorEnZonaDerecha(_capaBase.gameObject, desplazar, _posicionesOriginales);
            }

            // 2. Si existe PanelRecompensa hermano en el Canvas (p. ej. Escena 12 Nivel 2), centrar también la insignia
            Transform raiz = _capaBase.transform.parent;
            if (raiz != null)
            {
                Transform panelRecompensa = raiz.Find("PanelRecompensa");
                if (panelRecompensa != null)
                {
                    PanelSenasLateral.AjustarContenedorEnZonaDerecha(panelRecompensa.gameObject, desplazar, _posicionesOriginales);
                }
            }

            CentrarTarjetaInsigniaNivel1ParaSenas(desplazar);
        }

        public void ReproducirVideoSenas()
        {
            if (_panelSenasLateral != null && _panelSenasLateral.EstaVisible)
            {
                _panelSenasLateral.Repetir();
                return;
            }
            _controladorVideo.AlternarReproduccion(_reproductorSenas, _pantallaVideo, _textoEstadoSenas);
        }

        private string ResolverArchivoVideoSenas()
        {
            if (!string.IsNullOrWhiteSpace(_archivoVideoSenas)) return _archivoVideoSenas;
            string nombre = SceneManager.GetActiveScene().name;
            bool esRecompensa = nombre.IndexOf("Recompensa", StringComparison.OrdinalIgnoreCase) >= 0;
            if (!esRecompensa) return VIDEO_BIENVENIDA_DEFECTO;
            bool esNivel2 = nombre.IndexOf("HU23", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            nombre.IndexOf("Animales", StringComparison.OrdinalIgnoreCase) >= 0;
            return esNivel2 ? VIDEO_RECOMPENSA_NIVEL2 : VIDEO_RECOMPENSA_DEFECTO;
        }

        private void BloquearCapaBase(bool bloquear)
        {
            if (_capaBase == null) return;
            _capaBase.interactable = !bloquear;
            _capaBase.blocksRaycasts = !bloquear;
        }

        private void EmitirComenzar() => OnComenzarSolicitado?.Invoke();
        private void EmitirAudio() => OnAudioSolicitado?.Invoke();
        private void EmitirSenas() => OnSenasSolicitadas?.Invoke();
        private void EmitirCerrarSenas() => OnCerrarSenasSolicitado?.Invoke();
        private void EmitirReproducirSenas() => OnReproducirSenasSolicitado?.Invoke();
        private void EmitirRegresar() => OnRegresarSolicitado?.Invoke();
        private void EmitirAvanzar() => OnAvanzarSolicitado?.Invoke();
        private void EmitirInicio() => OnInicioSolicitado?.Invoke();
        private void EmitirConfiguracion() => OnConfiguracionSolicitada?.Invoke();
    }
}
