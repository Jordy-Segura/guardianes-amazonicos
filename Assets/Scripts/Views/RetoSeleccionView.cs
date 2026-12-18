using System;
using System.Collections;
using GuardianesAmazonicos.Models;
using GuardianesAmazonicos.Presenters;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace GuardianesAmazonicos.Views
{
    /// <summary>
    /// Vista pasiva de la plantilla de actividad (MVP). Gestiona los estados visuales y
    /// delega la construcción dinámica a <see cref="ConstructorInterfazReto"/>, el video LSEC a
    /// <see cref="ControladorVideoSenas"/> y el audio a <see cref="ControladorAudioReto"/>.
    /// </summary>
    public sealed class RetoSeleccionView : MonoBehaviour, IActividadRetoView
    {
        private const int INDICE_SIN_SELECCION = -1;
        private const float ESPERA_CELEBRACION = 0.45f;
        private const float DURACION_ENTRADA = 0.25f;
        private const string MENSAJE_VIDEO_PENDIENTE =
            "El video en lengua de señas de esta actividad está pendiente de grabación con la intérprete aprobada.";

        [Serializable]
        public sealed class TarjetaRespuestaVista
        {
            public Button boton;
            public Image ilustracion;
            public TMP_Text nombre;
            public GameObject brilloSeleccion;
            public GameObject bordeIncorrecto;
            public GameObject bordeCorrecto;
        }

        [Serializable]
        public sealed class ReferenciasActividad
        {
            [Header("Cabecera")]
            public Button botonLectura;
            public Button botonSenas;
            public Button botonAyuda;
            public Button botonRegresar;
            public Button botonAvanzar;
            public Button botonInicio;
            public Button botonConfiguracion;
            public TMP_Text textoProgreso;

            [Header("Actividad")]
            public CanvasGroup capaBase;
            public CanvasGroup capaActividad;
            public GameObject personajeGuia;
            public Image imagenPersonajeGuia;
            public AnimacionPersonajePNG animacionPersonajeGuia;
            public Sprite spritePersonajeNormal;
            public Sprite spritePersonajeIncorrecto;
            public GameObject globoPregunta;
            public GameObject globoCorreccion;
            public TMP_Text textoCorreccion;
            public TarjetaRespuestaVista[] tarjetas;
            public Button botonAceptar;
            public Button botonIntentarloDeNuevo;

            [Header("Respuesta correcta")]
            public GameObject estadoCorrecto;
            public RectTransform contenidoCelebracion;
            public TMP_Text textoFelicitacion;
            public Button botonSiguiente;
            public AnimacionPersonajePNG animacionCelebracion;

            [Header("Ventana de pista")]
            public GameObject panelPista;
            public Button botonVoyIntentarlo;
            public AnimacionPersonajePNG animacionPista;

            [Header("Ventana de señas")]
            public GameObject panelSenas;
            public Button botonReproducirSenas;
            public Button botonCerrarSenas;
            public TMP_Text textoEstadoSenas;
            public RawImage pantallaVideo;
            public VideoPlayer reproductorSenas;

            [Header("Bienvenida del nivel")]
            public GameObject estadoBienvenida;
            public Button botonComenzar;
            public AnimacionPersonajePNG animacionBienvenida;

            [Header("Audio")]
            public AudioSource fuenteAudio;
        }

        [SerializeField] private ReferenciasActividad _ref = new ReferenciasActividad();

        private readonly ControladorVideoSenas _controladorVideo = new ControladorVideoSenas();
        private UnityAction[] _accionesTarjetas;
        private Coroutine _celebracion;
        private Coroutine _reaccionIncorrecta;
        private bool _enEstadoIncorrecto;
        private bool _construidaDinamica;
        private GameObject _panelConfiguracion;
        private PanelSenasLateral _panelSenasLateral;
        private BarraProgresoCabecera _barraProgreso;
        private Coroutine _reaccionBreveMecanica;
        private bool _modalesDesplazadosPorSenas;
        private readonly System.Collections.Generic.Dictionary<RectTransform, Vector2> _posicionesOriginalesModales =
            new System.Collections.Generic.Dictionary<RectTransform, Vector2>();

        public event Action OnComenzarSolicitado;
        public event Action<int> OnTarjetaSeleccionada;
        public event Action OnAceptarSolicitado;
        public event Action OnIntentarloDeNuevoSolicitado;
        public event Action OnSiguienteSolicitado;
        public event Action OnLecturaSolicitada;
        public event Action OnAyudaSolicitada;
        public event Action OnCerrarPistaSolicitado;
        public event Action OnSenasSolicitadas;
        public event Action OnCerrarSenasSolicitado;
        public event Action OnReproducirSenasSolicitado;
        public event Action OnRegresarSolicitado;
        public event Action OnAvanzarSolicitado;
        public event Action OnInicioSolicitado;
        public event Action OnConfiguracionSolicitada;

        public static bool ModoLecturaActivo { get; set; }
        public static bool ModoSenasActivo { get; set; }

        public bool BienvenidaVisible => _ref.estadoBienvenida != null && _ref.estadoBienvenida.activeSelf;
        public bool PistaVisible => _ref.panelPista != null && _ref.panelPista.activeSelf;
        public bool SenasVisibles =>
            (_panelSenasLateral != null && _panelSenasLateral.EstaVisible) ||
            (_ref.panelSenas != null && _ref.panelSenas.activeSelf);
        public bool RespuestaIncorrectaVisible => _enEstadoIncorrecto;
        public bool EstadoCorrectoVisible => _ref.estadoCorrecto != null && _ref.estadoCorrecto.activeSelf;
        public bool AudioReproduciendose => _ref.fuenteAudio != null && _ref.fuenteAudio.isPlaying;
        public bool ConfiguracionVisible => _panelConfiguracion != null && _panelConfiguracion.activeSelf;

        public void Enlazar(ReferenciasActividad referencias) => _ref = referencias;

        private void Awake()
        {
            if (_ref.tarjetas != null && _ref.tarjetas.Length > 0) return;
            PresenterRetoBase presenter = GetComponent<PresenterRetoBase>();
            if (presenter != null && presenter.Configuracion != null)
            {
                Construir(presenter.Configuracion);
            }
        }

        public void Construir(RetoSeleccionConfiguracion configuracion)
        {
            bool yaTieneTarjetas = _construidaDinamica ||
                (_ref.tarjetas != null && _ref.tarjetas.Length > 0 && _ref.tarjetas[0] != null && _ref.tarjetas[0].boton != null);

            if (!yaTieneTarjetas && configuracion != null)
            {
                ConstructorInterfazReto.ConstruirInterfazDinamica(transform, gameObject, configuracion, _ref);
                _construidaDinamica = true;
                if (isActiveAndEnabled) RegistrarEventos();
            }

            ConstructorInterfazReto.AjustarTarjetasSinTexto(_ref.tarjetas, configuracion);
            ConstructorInterfazReto.UnificarTipografiaYEstilo(this, _ref, configuracion != null ? configuracion.Fuente : null);
        }

        private void OnEnable() => RegistrarEventos();

        private void OnDisable()
        {
            DesregistrarEventos();
            DetenerAudio();
            _controladorVideo.Detener(_ref.reproductorSenas, _ref.pantallaVideo);
        }

        private void Start()
        {
            PresenterRetoBase presenter = GetComponent<PresenterRetoBase>();
            RetoSeleccionConfiguracion cfg = presenter != null ? presenter.Configuracion : null;
            ConstructorInterfazReto.AjustarTarjetasSinTexto(_ref.tarjetas, cfg);
            ConstructorInterfazReto.UnificarTipografiaYEstilo(this, _ref, cfg != null ? cfg.Fuente : null);
            PanelConfiguracionAccesibilidad.AplicarPreferencias(_ref.fuenteAudio);
            RectTransform raiz = _ref.capaBase != null ? _ref.capaBase.transform.parent as RectTransform : transform as RectTransform;
            PanelConfiguracionAccesibilidad.AgregarBotonSalirEnCabecera(
                raiz, _ref.botonRegresar, _ref.botonAvanzar, _ref.botonInicio, _ref.botonConfiguracion,
                _ref.textoProgreso != null ? _ref.textoProgreso.font : null);
            AsegurarMecanicaPorEscena();
        }

        private void AsegurarMecanicaPorEscena()
        {
            if (GetComponent<Mecanicas.MecanicaRetoBase>() != null ||
                FindAnyObjectByType<Mecanicas.MecanicaRetoBase>() != null)
            {
                return;
            }

            string escena = SceneManager.GetActiveScene().name;
            switch (escena)
            {
                case "Escena05_IdentificarJaguar":
                    gameObject.AddComponent<Mecanicas.MecanicaLupaExplorador>();
                    break;
                case "Escena09_IdentificarPlatano":
                    gameObject.AddComponent<Mecanicas.MecanicaCosechaCanasta>();
                    break;
                case "Escena01_ProtegerHabitatMono":
                    gameObject.AddComponent<Mecanicas.MecanicaLimpiarHabitat>();
                    break;
                case "Escena05_HU17_NecesidadesVitales":
                case "Escena07_HU17_NecesidadesVitales":
                    gameObject.AddComponent<Mecanicas.MecanicaEntregarNecesidad>();
                    break;
                case "Escena09_HU21_ProtegerHabitatArboles":
                case "Escena10_HU21_ProtegerHabitatArboles":
                    gameObject.AddComponent<Mecanicas.MecanicaReforestacionInteractiva>();
                    break;
                case "Escena04_CuidarRioTortugaSabia":
                case "Escena05_CuidarRioTortugaSabia":
                    gameObject.AddComponent<Mecanicas.MecanicaLimpiezaRio>();
                    break;
                case "Escena08_RespetarAnimalesSilvestres":
                case "Escena09_RespetarAnimalesSilvestres":
                    gameObject.AddComponent<Mecanicas.MecanicaSenderoRespeto>();
                    break;
            }
        }

        // ----- Estados visuales de la actividad -----

        public void MostrarBienvenida(bool visible)
        {
            ControladorAudioReto.Activar(_ref.estadoBienvenida, visible);
            if (_ref.animacionBienvenida != null)
            {
                if (visible) _ref.animacionBienvenida.ReproducirContinuo();
                else _ref.animacionBienvenida.Pausar();
            }

            if (_ref.botonAyuda != null) _ref.botonAyuda.gameObject.SetActive(!visible);
            if (_ref.capaActividad != null)
            {
                _ref.capaActividad.interactable = !visible;
                _ref.capaActividad.blocksRaycasts = !visible;
            }

            ControladorAudioReto.EnfocarControl(visible ? _ref.botonComenzar : BotonTarjeta(0));
        }

        public void MostrarSinSeleccion()
        {
            PermitirBotonesDeApoyoSobreModal(false);
            PrepararTarjetas(INDICE_SIN_SELECCION, INDICE_SIN_SELECCION, INDICE_SIN_SELECCION, true);
            bool ocultarIzquierda = _panelSenasLateral != null && _panelSenasLateral.EstaVisible;
            ControladorAudioReto.Activar(_ref.globoPregunta, !ocultarIzquierda);
            ControladorAudioReto.Activar(_ref.globoCorreccion, false);
            ControladorAudioReto.Activar(_ref.botonAceptar, false);
            ControladorAudioReto.Activar(_ref.botonIntentarloDeNuevo, false);
            ControladorAudioReto.Activar(_ref.estadoCorrecto, false);
            ControladorAudioReto.Activar(_ref.personajeGuia, !ocultarIzquierda);
            if (!ocultarIzquierda) MostrarPersonajeGuiaNormal();
            else _enEstadoIncorrecto = false;
            BloquearCapaBase(false);
        }

        public void MostrarSeleccion(int indice)
        {
            PermitirBotonesDeApoyoSobreModal(false);
            PrepararTarjetas(indice, INDICE_SIN_SELECCION, INDICE_SIN_SELECCION, true);
            bool ocultarIzquierda = _panelSenasLateral != null && _panelSenasLateral.EstaVisible;
            ControladorAudioReto.Activar(_ref.globoPregunta, !ocultarIzquierda);
            ControladorAudioReto.Activar(_ref.globoCorreccion, false);
            ControladorAudioReto.Activar(_ref.botonIntentarloDeNuevo, false);
            ControladorAudioReto.Activar(_ref.botonAceptar, true);
            if (!ocultarIzquierda) MostrarPersonajeGuiaNormal();
        }

        public void MostrarIncorrecta(int indice, string explicacion)
        {
            PermitirBotonesDeApoyoSobreModal(true);
            PrepararTarjetas(INDICE_SIN_SELECCION, indice, INDICE_SIN_SELECCION, true);
            bool ocultarIzquierda = _panelSenasLateral != null && _panelSenasLateral.EstaVisible;
            ControladorAudioReto.Activar(_ref.globoPregunta, false);
            ControladorAudioReto.Activar(_ref.globoCorreccion, !ocultarIzquierda);
            if (_ref.textoCorreccion != null) _ref.textoCorreccion.text = explicacion;
            ControladorAudioReto.Activar(_ref.botonAceptar, false);
            ControladorAudioReto.Activar(_ref.botonIntentarloDeNuevo, true);
            if (!ocultarIzquierda) MostrarPersonajeGuiaIncorrecto();
            else _enEstadoIncorrecto = true;
            ControladorAudioReto.EnfocarControl(_ref.botonIntentarloDeNuevo);
        }

        public void MostrarCorrecta(int indice, string felicitacion)
        {
            PermitirBotonesDeApoyoSobreModal(true);
            DesactivarRaycastFondo(_ref.estadoCorrecto, "ResplandorVerde", "FondoResplandor");
            PrepararTarjetas(INDICE_SIN_SELECCION, INDICE_SIN_SELECCION, indice, false);
            bool ocultarIzquierda = _panelSenasLateral != null && _panelSenasLateral.EstaVisible;
            ControladorAudioReto.Activar(_ref.globoPregunta, !ocultarIzquierda);
            ControladorAudioReto.Activar(_ref.globoCorreccion, false);
            ControladorAudioReto.Activar(_ref.botonAceptar, false);
            ControladorAudioReto.Activar(_ref.botonIntentarloDeNuevo, false);
            if (_ref.textoFelicitacion != null) _ref.textoFelicitacion.text = felicitacion;

            if (!Application.isPlaying)
            {
                ControladorAudioReto.Activar(_ref.personajeGuia, false);
                ControladorAudioReto.Activar(_ref.estadoCorrecto, true);
                BloquearCapaBase(true);
                return;
            }

            if (_celebracion != null) StopCoroutine(_celebracion);
            _celebracion = StartCoroutine(MostrarCelebracion());
        }

        public void MostrarAvisoSinSiguiente(string mensaje)
        {
            if (_ref.textoFelicitacion != null) _ref.textoFelicitacion.text = mensaje;
        }

        /// <summary>
        /// Actualiza dinámicamente enunciado, pista, imagen principal, tarjetas y texto del
        /// botón continuar para retos con múltiples rondas (por ejemplo HU-17).
        /// </summary>
        public void ActualizarContenidoRonda(
            string pregunta,
            string textoPista,
            Sprite imagenEscena,
            Sprite[] imagenesTarjetas,
            string textoBotonSiguiente,
            string[] etiquetasTarjetas = null)
        {
            if (_ref.globoPregunta != null)
            {
                TMP_Text textoPregunta = _ref.globoPregunta.GetComponentInChildren<TMP_Text>(true);
                if (textoPregunta != null && !string.IsNullOrEmpty(pregunta)) textoPregunta.text = pregunta;
            }

            if (_ref.panelPista != null && !string.IsNullOrEmpty(textoPista))
            {
                foreach (TMP_Text tmp in _ref.panelPista.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (tmp != null && tmp.gameObject.name.IndexOf("Pista", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        tmp.text = textoPista;
                        break;
                    }
                }
            }

            if (imagenEscena != null)
            {
                Image imgMarco = BuscarImagenEscena();
                if (imgMarco != null) imgMarco.sprite = imagenEscena;
            }

            GestorTarjetasReto.ActualizarContenido(_ref.tarjetas, imagenesTarjetas, etiquetasTarjetas);

            if (_ref.botonSiguiente != null && !string.IsNullOrEmpty(textoBotonSiguiente))
            {
                TMP_Text txtBtn = _ref.botonSiguiente.GetComponentInChildren<TMP_Text>(true);
                if (txtBtn != null) txtBtn.text = textoBotonSiguiente;
            }
        }

        /// <summary>Devuelve el RectTransform del marco de escena principal (EscenaPregunta).</summary>
        public RectTransform ObtenerMarcoEscena()
        {
            Image img = BuscarImagenEscena();
            return img != null ? img.rectTransform : null;
        }

        /// <summary>Devuelve el contenedor con Mask y esquinas redondeadas (ImagenPrincipal) que envuelve la fotografía.</summary>
        public RectTransform ObtenerMascaraEscena()
        {
            Transform raiz = _ref.capaActividad != null ? _ref.capaActividad.transform : transform;
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
            {
                if (t != null && t.name == "ImagenPrincipal") return t as RectTransform;
            }
            return ObtenerMarcoEscena();
        }

        /// <summary>
        /// Muestra la reacción visual del personaje guía (cara preocupada, animación amable y globo
        /// de corrección) ante un error dentro de una mecánica interactiva sin bloquear el juego.
        /// </summary>
        public void MostrarReaccionErrorMecanica(string explicacion, float duracion = 3.0f)
        {
            if (_reaccionBreveMecanica != null) StopCoroutine(_reaccionBreveMecanica);
            if (!Application.isPlaying) return;
            _reaccionBreveMecanica = StartCoroutine(RutinaReaccionErrorBreve(explicacion, duracion));
        }

        /// <summary>Deja visible una indicación de la mecánica hasta que otra acción la sustituya.</summary>
        public void MostrarMensajeMecanicaPersistente(string mensaje, bool personajePreocupado)
        {
            if (_reaccionBreveMecanica != null)
            {
                StopCoroutine(_reaccionBreveMecanica);
                _reaccionBreveMecanica = null;
            }
            if (!Application.isPlaying) return;
            if (ModoSenasActivo && !string.IsNullOrWhiteSpace(mensaje))
            {
                PresenterRetoBase presenter = GetComponent<PresenterRetoBase>();
                if (presenter != null)
                {
                    presenter.NotificarSeccionSenas(
                        personajePreocupado ? "error" : null,
                        personajePreocupado ? "Corrección" : "Guía",
                        mensaje);
                }
            }
            bool senasTapandoIzq = _panelSenasLateral != null && _panelSenasLateral.EstaVisible;
            if (senasTapandoIzq) return;
            ControladorAudioReto.Activar(_ref.globoPregunta, !personajePreocupado);
            ControladorAudioReto.Activar(_ref.globoCorreccion, personajePreocupado);
            if (personajePreocupado)
            {
                if (_ref.textoCorreccion != null) _ref.textoCorreccion.text = mensaje;
                MostrarPersonajeGuiaIncorrecto();
            }
            else
            {
                TMP_Text textoPregunta = ObtenerTextoPregunta();
                if (textoPregunta != null) textoPregunta.text = mensaje;
                MostrarPersonajeGuiaNormal();
            }
        }

        private IEnumerator RutinaReaccionErrorBreve(string explicacion, float duracion)
        {
            bool senasTapandoIzq = _panelSenasLateral != null && _panelSenasLateral.EstaVisible;
            if (!senasTapandoIzq)
            {
                ControladorAudioReto.Activar(_ref.globoPregunta, false);
                ControladorAudioReto.Activar(_ref.globoCorreccion, true);
                if (_ref.textoCorreccion != null && !string.IsNullOrWhiteSpace(explicacion))
                {
                    _ref.textoCorreccion.text = explicacion;
                }
                MostrarPersonajeGuiaIncorrecto();
            }

            yield return new WaitForSecondsRealtime(duracion);

            if (!EstadoCorrectoVisible && !PistaVisible)
            {
                bool sigueSenas = _panelSenasLateral != null && _panelSenasLateral.EstaVisible;
                ControladorAudioReto.Activar(_ref.globoCorreccion, false);
                ControladorAudioReto.Activar(_ref.globoPregunta, !sigueSenas);
                if (!sigueSenas) MostrarPersonajeGuiaNormal();
                else _enEstadoIncorrecto = false;
            }

            _reaccionBreveMecanica = null;
        }

        /// <summary>Devuelve el RectTransform del marco exterior (MarcoImagen) que envuelve la escena.</summary>
        public RectTransform ObtenerMarcoContenedor()
        {
            Transform raiz = _ref.capaActividad != null ? _ref.capaActividad.transform : transform;
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
            {
                if (t != null && t.name == "MarcoImagen") return t as RectTransform;
            }

            Image img = BuscarImagenEscena();
            if (img != null && img.transform.parent is RectTransform padre) return padre;
            return img != null ? img.rectTransform : null;
        }

        /// <summary>Devuelve la capa de actividad donde las mecánicas creativas pueden construir sus controles.</summary>
        public RectTransform ObtenerCapaActividad()
        {
            if (_ref.capaActividad != null) return _ref.capaActividad.transform as RectTransform;
            if (_ref.capaBase != null) return _ref.capaBase.transform as RectTransform;
            return transform as RectTransform;
        }

        /// <summary>Devuelve la capa base completa (1920x1080) para efectos ambientales de fondo.</summary>
        public RectTransform ObtenerCapaBase()
        {
            return _ref.capaBase != null ? _ref.capaBase.transform as RectTransform : ObtenerCapaActividad();
        }

        /// <summary>Devuelve las tarjetas de respuesta actuales para consultar sus sprites o reposicionarlas.</summary>
        public TarjetaRespuestaVista[] ObtenerTarjetas() => _ref.tarjetas;

        /// <summary>Devuelve el texto del globo de pregunta para adaptarlo a instrucciones dinámicas.</summary>
        public TMP_Text ObtenerTextoPregunta()
        {
            return _ref.globoPregunta != null ? _ref.globoPregunta.GetComponentInChildren<TMP_Text>(true) : null;
        }

        /// <summary>Oculta o muestra las tarjetas tradicionales y el botón Aceptar cuando una mecánica interactiva toma el control.</summary>
        public void OcultarTarjetasTradicionales(bool ocultar)
        {
            if (_ref.tarjetas != null)
            {
                for (int i = 0; i < _ref.tarjetas.Length; i++)
                {
                    if (_ref.tarjetas[i] != null && _ref.tarjetas[i].boton != null)
                    {
                        _ref.tarjetas[i].boton.gameObject.SetActive(!ocultar);
                    }
                }
            }

            if (ocultar && _ref.botonAceptar != null)
            {
                _ref.botonAceptar.gameObject.SetActive(false);
            }
        }

        private Image BuscarImagenEscena()
        {
            Transform raiz = _ref.capaActividad != null ? _ref.capaActividad.transform : transform;
            // En las escenas del proyecto, la foto real se llama EscenaPregunta (hija de ImagenPrincipal)
            foreach (Image img in raiz.GetComponentsInChildren<Image>(true))
            {
                if (img == null) continue;
                string nombre = img.gameObject.name;
                if (nombre == "EscenaPregunta" || nombre == "ImagenEscena" || nombre == "IlustracionEscena" || nombre == "FotoEscena")
                {
                    return img;
                }
            }

            foreach (Image img in raiz.GetComponentsInChildren<Image>(true))
            {
                if (img != null && img.gameObject.name == "ImagenPrincipal") return img;
            }

            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
            {
                if (t != null && t.name == "MarcoImagen")
                {
                    Image[] hijos = t.GetComponentsInChildren<Image>(true);
                    if (hijos.Length > 1) return hijos[1];
                }
            }

            return null;
        }

        public void MostrarPista(bool visible)
        {
            PermitirBotonesDeApoyoSobreModal(visible);
            if (visible)
            {
                DesactivarRaycastFondo(_ref.panelPista, "FondoLuz");
                // Apagar únicamente el modal oscuro antiguo; mantener el panel lateral LSEC sin parpadeo
                ControladorAudioReto.Activar(_ref.panelSenas, false);
                _controladorVideo.Detener(_ref.reproductorSenas, _ref.pantallaVideo);
            }

            ControladorAudioReto.Activar(_ref.panelPista, visible);
            bool senasLateralesVisibles = _panelSenasLateral != null && _panelSenasLateral.EstaVisible;
            if (_ref.estadoCorrecto == null || !_ref.estadoCorrecto.activeSelf)
            {
                ControladorAudioReto.Activar(_ref.personajeGuia, !visible && !senasLateralesVisibles);
                if (!visible && !senasLateralesVisibles)
                {
                    if (_enEstadoIncorrecto) MostrarPersonajeGuiaIncorrecto();
                    else MostrarPersonajeGuiaNormal();
                }
            }

            if (_ref.animacionPista != null)
            {
                if (visible) _ref.animacionPista.ReproducirContinuo();
                else _ref.animacionPista.Pausar();
            }

            BloquearCapaBase(visible);
            if (visible) ControladorAudioReto.EnfocarControl(_ref.botonVoyIntentarlo);
        }

        public void MostrarSenas(bool visible, string archivoVideo, string nombreSeccion = "Instrucción", string textoSeccion = null)
        {
            // Mantener apagado el modal central oscuro antiguo; ahora LSEC vive acoplado a la izquierda
            ControladorAudioReto.Activar(_ref.panelSenas, false);
            _controladorVideo.Detener(_ref.reproductorSenas, _ref.pantallaVideo);

            if (!visible)
            {
                if (_panelSenasLateral != null) _panelSenasLateral.Ocultar();
                DesplazarModalesParaSenas(false);
                ActualizarEstadoVisualSenas(false);
                RestaurarPanelIzquierdoTrasSenas();
                return;
            }

            AsegurarPanelSenasLateral();
            if (_panelSenasLateral == null) return;

            // Ocultar temporalmente lo que hay en el lado izquierdo sin bloquear el juego a la derecha
            ControladorAudioReto.Activar(_ref.personajeGuia, false);
            ControladorAudioReto.Activar(_ref.globoPregunta, false);
            ControladorAudioReto.Activar(_ref.globoCorreccion, false);
            DesplazarModalesParaSenas(true);
            if (!EstadoCorrectoVisible && !PistaVisible && !ConfiguracionVisible)
            {
                BloquearCapaBase(false);
            }

            string textoMostrar = !string.IsNullOrWhiteSpace(textoSeccion)
                ? textoSeccion
                : (ObtenerTextoPregunta() != null ? ObtenerTextoPregunta().text : string.Empty);

            _panelSenasLateral.Mostrar(archivoVideo, nombreSeccion, textoMostrar);
            ActualizarEstadoVisualSenas(true);
        }

        /// <summary>
        /// Centra en la mitad derecha libre [758..1898] los paneles (Pista, Bienvenida, Celebración)
        /// cuando el recuadro lateral LSEC está activo para que jamás se superpongan ni se corten.
        /// </summary>
        private void DesplazarModalesParaSenas(bool desplazar)
        {
            if (_modalesDesplazadosPorSenas == desplazar) return;
            _modalesDesplazadosPorSenas = desplazar;

            PanelSenasLateral.AjustarContenedorEnZonaDerecha(_ref.panelPista, desplazar, _posicionesOriginalesModales);
            PanelSenasLateral.AjustarContenedorEnZonaDerecha(_ref.estadoBienvenida, desplazar, _posicionesOriginalesModales);
            PanelSenasLateral.AjustarContenedorEnZonaDerecha(_ref.estadoCorrecto, desplazar, _posicionesOriginalesModales);
        }

        /// <summary>
        /// Actualiza el video y el subtítulo del panel izquierdo de señas si está activo,
        /// para ir traduciendo en vivo cada sección que aparece en pantalla.
        /// </summary>
        public void ActualizarSenasSeccion(string archivoVideo, string nombreSeccion, string textoSeccion)
        {
            if (!ModoSenasActivo || _panelSenasLateral == null || !_panelSenasLateral.EstaVisible) return;
            _panelSenasLateral.ActualizarSeccion(archivoVideo, nombreSeccion, textoSeccion);
        }

        public void ActualizarEstadoVisualSenas(bool activo)
        {
            if (_ref.botonSenas == null) return;
            Outline contorno = _ref.botonSenas.GetComponent<Outline>();
            if (activo && contorno == null) contorno = _ref.botonSenas.gameObject.AddComponent<Outline>();
            if (contorno != null)
            {
                contorno.enabled = activo;
                contorno.effectColor = new Color(1f, 0.90f, 0.22f, 1f);
                contorno.effectDistance = new Vector2(4f, -4f);
            }
            _ref.botonSenas.transform.localScale = activo ? Vector3.one * 1.07f : Vector3.one;
        }

        private void AsegurarPanelSenasLateral()
        {
            if (_panelSenasLateral != null) return;
            RectTransform raiz = _ref.capaBase != null
                ? _ref.capaBase.transform.parent as RectTransform
                : transform as RectTransform;
            TMP_FontAsset fuente = _ref.textoProgreso != null ? _ref.textoProgreso.font : null;
            _panelSenasLateral = PanelSenasLateral.Crear(raiz, fuente, EmitirCerrarSenas);
        }

        private void RestaurarPanelIzquierdoTrasSenas()
        {
            if (EstadoCorrectoVisible || PistaVisible) return;
            ControladorAudioReto.Activar(_ref.personajeGuia, true);
            ControladorAudioReto.Activar(_ref.globoPregunta, !_enEstadoIncorrecto);
            ControladorAudioReto.Activar(_ref.globoCorreccion, _enEstadoIncorrecto);
            if (_enEstadoIncorrecto) MostrarPersonajeGuiaIncorrecto();
            else MostrarPersonajeGuiaNormal();
        }

        public void AlternarVideo()
        {
            if (_panelSenasLateral != null && _panelSenasLateral.EstaVisible)
            {
                _panelSenasLateral.Repetir();
                return;
            }
            _controladorVideo.AlternarReproduccion(_ref.reproductorSenas, _ref.pantallaVideo, _ref.textoEstadoSenas);
        }

        public void PermitirAvanzar(bool permitido)
        {
            if (_ref.botonAvanzar == null) return;
            _ref.botonAvanzar.interactable = permitido;
            CanvasGroup grupo = _ref.botonAvanzar.GetComponent<CanvasGroup>();
            if (grupo == null) grupo = _ref.botonAvanzar.gameObject.AddComponent<CanvasGroup>();
            grupo.alpha = permitido ? 1f : 0.35f;
        }

        public void PermitirRegresar(bool permitido)
        {
            if (_ref.botonRegresar == null) return;
            _ref.botonRegresar.interactable = permitido;
            CanvasGroup grupo = _ref.botonRegresar.GetComponent<CanvasGroup>();
            if (grupo == null) grupo = _ref.botonRegresar.gameObject.AddComponent<CanvasGroup>();
            grupo.alpha = permitido ? 1f : 0.35f;
        }

        public void MostrarConfiguracion(bool visible)
        {
            if (!visible)
            {
                CerrarConfiguracion();
                return;
            }

            if (_panelConfiguracion == null)
            {
                RectTransform raiz = _ref.capaBase != null
                    ? _ref.capaBase.transform.parent as RectTransform
                    : transform as RectTransform;
                _panelConfiguracion = PanelConfiguracionAccesibilidad.Construir(
                    raiz, _ref.fuenteAudio, CerrarConfiguracion, _ref.textoProgreso != null ? _ref.textoProgreso.font : null);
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
            ControladorAudioReto.EnfocarControl(_ref.botonConfiguracion);
        }

        public void MostrarProgreso(int escenaActual, int totalEscenas)
        {
            if (_ref.textoProgreso != null)
            {
                _ref.textoProgreso.text = FormatearProgreso(escenaActual, totalEscenas);
            }

            if (_barraProgreso == null)
            {
                RectTransform cabecera = _ref.capaBase != null
                    ? _ref.capaBase.transform.Find("Cabecera") as RectTransform
                    : null;
                if (cabecera == null && _ref.botonConfiguracion != null)
                {
                    cabecera = _ref.botonConfiguracion.transform.parent as RectTransform;
                }
                TMP_FontAsset fuente = _ref.textoProgreso != null ? _ref.textoProgreso.font : null;
                _barraProgreso = BarraProgresoCabecera.Adjuntar(cabecera, fuente);
            }

            if (_barraProgreso != null)
            {
                _barraProgreso.Actualizar(escenaActual, totalEscenas);
            }
        }

        public static string FormatearProgreso(int escenaActual, int totalEscenas) =>
            ControladorAudioReto.FormatearProgreso(escenaActual, totalEscenas);

        public void ReproducirAudio(AudioClip clip) => ControladorAudioReto.Reproducir(_ref.fuenteAudio, clip);
        public void AlternarAudio(AudioClip clip) => ControladorAudioReto.Alternar(_ref.fuenteAudio, clip);
        public void DetenerAudio() => ControladorAudioReto.Detener(_ref.fuenteAudio);

        public void ActualizarEstadoVisualLectura(bool activo) =>
            ControladorAudioReto.AplicarEstiloBotonLectura(_ref.botonLectura, activo);

        public static void AplicarEstiloBotonLectura(Button boton, bool activo) =>
            ControladorAudioReto.AplicarEstiloBotonLectura(boton, activo);

        public void EnfocarTarjeta(int indice) =>
            ControladorAudioReto.EnfocarControl(BotonTarjeta(indice < 0 ? 0 : indice));

        // ----- Apoyo interno -----

        private void RegistrarEventos()
        {
            _accionesTarjetas = GestorTarjetasReto.RegistrarSeleccion(_ref.tarjetas, indice => OnTarjetaSeleccionada?.Invoke(indice));

            ControladorAudioReto.Escuchar(_ref.botonComenzar, EmitirComenzar);
            ControladorAudioReto.Escuchar(_ref.botonAceptar, EmitirAceptar);
            ControladorAudioReto.Escuchar(_ref.botonIntentarloDeNuevo, EmitirIntentarloDeNuevo);
            ControladorAudioReto.Escuchar(_ref.botonSiguiente, EmitirSiguiente);
            ControladorAudioReto.Escuchar(_ref.botonLectura, EmitirLectura);
            ControladorAudioReto.Escuchar(_ref.botonAyuda, EmitirAyuda);
            ControladorAudioReto.Escuchar(_ref.botonVoyIntentarlo, EmitirCerrarPista);
            ControladorAudioReto.Escuchar(_ref.botonSenas, EmitirSenas);
            ControladorAudioReto.Escuchar(_ref.botonCerrarSenas, EmitirCerrarSenas);
            ControladorAudioReto.Escuchar(_ref.botonReproducirSenas, EmitirReproducirSenas);
            ControladorAudioReto.Escuchar(_ref.botonRegresar, EmitirRegresar);
            ControladorAudioReto.Escuchar(_ref.botonAvanzar, EmitirAvanzar);
            ControladorAudioReto.Escuchar(_ref.botonInicio, EmitirInicio);
            ControladorAudioReto.Escuchar(_ref.botonConfiguracion, EmitirConfiguracion);
        }

        private void DesregistrarEventos()
        {
            GestorTarjetasReto.DesregistrarSeleccion(_ref.tarjetas, _accionesTarjetas);

            ControladorAudioReto.Olvidar(_ref.botonComenzar, EmitirComenzar);
            ControladorAudioReto.Olvidar(_ref.botonAceptar, EmitirAceptar);
            ControladorAudioReto.Olvidar(_ref.botonIntentarloDeNuevo, EmitirIntentarloDeNuevo);
            ControladorAudioReto.Olvidar(_ref.botonSiguiente, EmitirSiguiente);
            ControladorAudioReto.Olvidar(_ref.botonLectura, EmitirLectura);
            ControladorAudioReto.Olvidar(_ref.botonAyuda, EmitirAyuda);
            ControladorAudioReto.Olvidar(_ref.botonVoyIntentarlo, EmitirCerrarPista);
            ControladorAudioReto.Olvidar(_ref.botonSenas, EmitirSenas);
            ControladorAudioReto.Olvidar(_ref.botonCerrarSenas, EmitirCerrarSenas);
            ControladorAudioReto.Olvidar(_ref.botonReproducirSenas, EmitirReproducirSenas);
            ControladorAudioReto.Olvidar(_ref.botonRegresar, EmitirRegresar);
            ControladorAudioReto.Olvidar(_ref.botonAvanzar, EmitirAvanzar);
            ControladorAudioReto.Olvidar(_ref.botonInicio, EmitirInicio);
            ControladorAudioReto.Olvidar(_ref.botonConfiguracion, EmitirConfiguracion);
        }

        private void MostrarPersonajeGuiaNormal()
        {
            _enEstadoIncorrecto = false;
            if (_reaccionIncorrecta != null)
            {
                StopCoroutine(_reaccionIncorrecta);
                _reaccionIncorrecta = null;
            }

            if (_ref.imagenPersonajeGuia != null)
            {
                GestorRetroalimentacionReto.RestaurarTransform(_ref.imagenPersonajeGuia.rectTransform);
                if (_ref.spritePersonajeNormal != null) _ref.imagenPersonajeGuia.sprite = _ref.spritePersonajeNormal;
            }

            if (_ref.animacionPersonajeGuia != null && Application.isPlaying)
            {
                _ref.animacionPersonajeGuia.ReproducirContinuo();
            }
        }

        private void MostrarPersonajeGuiaIncorrecto()
        {
            _enEstadoIncorrecto = true;
            if (_ref.animacionPersonajeGuia != null) _ref.animacionPersonajeGuia.Pausar();
            if (_ref.imagenPersonajeGuia != null && _ref.spritePersonajeIncorrecto != null)
            {
                _ref.imagenPersonajeGuia.sprite = _ref.spritePersonajeIncorrecto;
            }

            if (!Application.isPlaying || _ref.imagenPersonajeGuia == null || PanelConfiguracionAccesibilidad.MovimientoReducidoActivo) return;
            if (_reaccionIncorrecta != null) StopCoroutine(_reaccionIncorrecta);
            _reaccionIncorrecta = StartCoroutine(AnimarReaccionIncorrecta(_ref.imagenPersonajeGuia.rectTransform));
        }

        private IEnumerator AnimarReaccionIncorrecta(RectTransform rect)
        {
            yield return GestorRetroalimentacionReto.AnimarReaccionIncorrecta(rect);
            _reaccionIncorrecta = null;
        }

        private void PrepararTarjetas(int brillo, int incorrecta, int correcta, bool interactuables)
        {
            GestorTarjetasReto.PrepararEstados(_ref.tarjetas, brillo, incorrecta, correcta, interactuables);
        }

        private IEnumerator MostrarCelebracion()
        {
            BloquearCapaBase(true);
            yield return new WaitForSecondsRealtime(ESPERA_CELEBRACION);
            ControladorAudioReto.Activar(_ref.personajeGuia, false);
            ControladorAudioReto.Activar(_ref.estadoCorrecto, true);
            if (_ref.animacionCelebracion != null) _ref.animacionCelebracion.ReproducirContinuo();
            ControladorAudioReto.EnfocarControl(_ref.botonSiguiente);

            yield return GestorRetroalimentacionReto.AnimarEntradaCelebracion(_ref.contenidoCelebracion, DURACION_ENTRADA);
            _celebracion = null;
        }

        private void BloquearCapaBase(bool bloquear)
        {
            if (_ref.capaBase == null) return;
            _ref.capaBase.interactable = !bloquear;
            _ref.capaBase.blocksRaycasts = !bloquear;
        }

        private void PermitirBotonesDeApoyoSobreModal(bool permitir)
        {
            PermitirBotonSobreModal(_ref.botonLectura, permitir);
            PermitirBotonSobreModal(_ref.botonSenas, permitir);
        }

        private static void DesactivarRaycastFondo(GameObject contenedor, params string[] nombres)
        {
            if (contenedor == null) return;
            foreach (Image imagen in contenedor.GetComponentsInChildren<Image>(true))
            {
                if (imagen == null) continue;
                foreach (string nombre in nombres)
                {
                    if (imagen.gameObject.name == nombre)
                    {
                        imagen.raycastTarget = false;
                        break;
                    }
                }
            }
        }

        private static void PermitirBotonSobreModal(Button boton, bool permitir)
        {
            if (boton == null) return;
            CanvasGroup grupo = boton.GetComponent<CanvasGroup>();
            if (permitir && grupo == null) grupo = boton.gameObject.AddComponent<CanvasGroup>();
            if (grupo != null)
            {
                grupo.ignoreParentGroups = permitir;
                grupo.interactable = true;
                grupo.blocksRaycasts = true;
            }

            Canvas canvasBoton = boton.GetComponent<Canvas>();
            if (permitir)
            {
                if (canvasBoton == null) canvasBoton = boton.gameObject.AddComponent<Canvas>();
                canvasBoton.overrideSorting = true;
                canvasBoton.sortingOrder = 30;
                if (boton.GetComponent<GraphicRaycaster>() == null) boton.gameObject.AddComponent<GraphicRaycaster>();
            }
            else if (canvasBoton != null)
            {
                canvasBoton.overrideSorting = false;
            }

            boton.interactable = true;
        }

        private Button BotonTarjeta(int indice) => GestorTarjetasReto.ObtenerBoton(_ref.tarjetas, indice);

        private void EmitirComenzar() => OnComenzarSolicitado?.Invoke();
        private void EmitirAceptar() => OnAceptarSolicitado?.Invoke();
        private void EmitirIntentarloDeNuevo() => OnIntentarloDeNuevoSolicitado?.Invoke();
        private void EmitirSiguiente() => OnSiguienteSolicitado?.Invoke();
        private void EmitirLectura() => OnLecturaSolicitada?.Invoke();
        private void EmitirAyuda() => OnAyudaSolicitada?.Invoke();
        private void EmitirCerrarPista() => OnCerrarPistaSolicitado?.Invoke();
        private void EmitirSenas() => OnSenasSolicitadas?.Invoke();
        private void EmitirCerrarSenas() => OnCerrarSenasSolicitado?.Invoke();
        private void EmitirReproducirSenas() => OnReproducirSenasSolicitado?.Invoke();
        private void EmitirRegresar() => OnRegresarSolicitado?.Invoke();
        private void EmitirAvanzar() => OnAvanzarSolicitado?.Invoke();
        private void EmitirInicio() => OnInicioSolicitado?.Invoke();
        private void EmitirConfiguracion() => OnConfiguracionSolicitada?.Invoke();
    }
}
