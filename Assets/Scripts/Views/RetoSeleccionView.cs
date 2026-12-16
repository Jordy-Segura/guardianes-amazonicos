using System;
using System.Collections;
using GuardianesAmazonicos.Models;
using GuardianesAmazonicos.Presenters;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.Video;

namespace GuardianesAmazonicos.Views
{
    /// <summary>
    /// Vista pasiva de la plantilla de actividad (MVP). Gestiona los estados visuales y
    /// delega la construcción dinámica a <see cref="ConstructorInterfazReto"/>, el video LSEC a
    /// <see cref="ControladorVideoSenas"/> y el audio a <see cref="ControladorAudioReto"/>.
    /// </summary>
    public sealed class RetoSeleccionView : MonoBehaviour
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
        private RecuadroSenasFlotante _recuadroSenas;
        private UnityAction[] _accionesTarjetas;
        private Coroutine _celebracion;
        private Coroutine _reaccionIncorrecta;
        private bool _enEstadoIncorrecto;
        private bool _construidaDinamica;
        private GameObject _panelConfiguracion;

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

        public bool BienvenidaVisible => _ref.estadoBienvenida != null && _ref.estadoBienvenida.activeSelf;
        public bool PistaVisible => _ref.panelPista != null && _ref.panelPista.activeSelf;
        public bool SenasVisibles =>
            (_recuadroSenas != null && _recuadroSenas.Visible) ||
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
            OcultarRecuadroSenas();
            _controladorVideo.Detener(_ref.reproductorSenas, _ref.pantallaVideo);
        }

        private void Start()
        {
            PresenterRetoBase presenter = GetComponent<PresenterRetoBase>();
            RetoSeleccionConfiguracion cfg = presenter != null ? presenter.Configuracion : null;
            ConstructorInterfazReto.AjustarTarjetasSinTexto(_ref.tarjetas, cfg);
            ConstructorInterfazReto.UnificarTipografiaYEstilo(this, _ref, cfg != null ? cfg.Fuente : null);
            PanelConfiguracionAccesibilidad.AplicarPreferencias(_ref.fuenteAudio);
        }

        // ----- Estados visuales de la actividad -----

        public void MostrarBienvenida(bool visible)
        {
            OcultarRecuadroSenas();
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
            ControladorAudioReto.Activar(_ref.globoPregunta, true);
            ControladorAudioReto.Activar(_ref.globoCorreccion, false);
            ControladorAudioReto.Activar(_ref.botonAceptar, false);
            ControladorAudioReto.Activar(_ref.botonIntentarloDeNuevo, false);
            ControladorAudioReto.Activar(_ref.estadoCorrecto, false);
            ControladorAudioReto.Activar(_ref.personajeGuia, true);
            MostrarPersonajeGuiaNormal();
            BloquearCapaBase(false);
        }

        public void MostrarSeleccion(int indice)
        {
            PermitirBotonesDeApoyoSobreModal(false);
            PrepararTarjetas(indice, INDICE_SIN_SELECCION, INDICE_SIN_SELECCION, true);
            ControladorAudioReto.Activar(_ref.globoPregunta, true);
            ControladorAudioReto.Activar(_ref.globoCorreccion, false);
            ControladorAudioReto.Activar(_ref.botonIntentarloDeNuevo, false);
            ControladorAudioReto.Activar(_ref.botonAceptar, true);
            MostrarPersonajeGuiaNormal();
        }

        public void MostrarIncorrecta(int indice, string explicacion)
        {
            PermitirBotonesDeApoyoSobreModal(true);
            PrepararTarjetas(INDICE_SIN_SELECCION, indice, INDICE_SIN_SELECCION, true);
            ControladorAudioReto.Activar(_ref.globoPregunta, false);
            ControladorAudioReto.Activar(_ref.globoCorreccion, true);
            if (_ref.textoCorreccion != null) _ref.textoCorreccion.text = explicacion;
            ControladorAudioReto.Activar(_ref.botonAceptar, false);
            ControladorAudioReto.Activar(_ref.botonIntentarloDeNuevo, true);
            MostrarPersonajeGuiaIncorrecto();
            ControladorAudioReto.EnfocarControl(_ref.botonIntentarloDeNuevo);
        }

        public void MostrarCorrecta(int indice, string felicitacion)
        {
            OcultarRecuadroSenas();
            PermitirBotonesDeApoyoSobreModal(true);
            DesactivarRaycastFondo(_ref.estadoCorrecto, "ResplandorVerde", "FondoResplandor");
            PrepararTarjetas(INDICE_SIN_SELECCION, INDICE_SIN_SELECCION, indice, false);
            ControladorAudioReto.Activar(_ref.globoPregunta, true);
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

            if (_ref.tarjetas != null)
            {
                for (int i = 0; i < _ref.tarjetas.Length; i++)
                {
                    if (_ref.tarjetas[i] == null) continue;
                    if (imagenesTarjetas != null && i < imagenesTarjetas.Length &&
                        _ref.tarjetas[i].ilustracion != null && imagenesTarjetas[i] != null)
                    {
                        _ref.tarjetas[i].ilustracion.sprite = imagenesTarjetas[i];
                    }
                    if (etiquetasTarjetas != null && i < etiquetasTarjetas.Length &&
                        _ref.tarjetas[i].nombre != null && !string.IsNullOrWhiteSpace(etiquetasTarjetas[i]))
                    {
                        _ref.tarjetas[i].nombre.text = etiquetasTarjetas[i];
                        _ref.tarjetas[i].nombre.gameObject.SetActive(true);
                    }
                }
            }

            if (_ref.botonSiguiente != null && !string.IsNullOrEmpty(textoBotonSiguiente))
            {
                TMP_Text txtBtn = _ref.botonSiguiente.GetComponentInChildren<TMP_Text>(true);
                if (txtBtn != null) txtBtn.text = textoBotonSiguiente;
            }
        }

        /// <summary>Devuelve el RectTransform del marco de escena principal para animaciones contextuales.</summary>
        public RectTransform ObtenerMarcoEscena()
        {
            Image img = BuscarImagenEscena();
            return img != null ? img.rectTransform : null;
        }

        private Image BuscarImagenEscena()
        {
            Transform raiz = _ref.capaActividad != null ? _ref.capaActividad.transform : transform;
            foreach (Image img in raiz.GetComponentsInChildren<Image>(true))
            {
                if (img == null) continue;
                string nombre = img.gameObject.name;
                if (nombre == "ImagenEscena" || nombre == "IlustracionEscena" || nombre == "FotoEscena")
                {
                    return img;
                }
            }

            Transform marco = raiz.Find("MarcoImagen");
            if (marco != null)
            {
                Image[] hijos = marco.GetComponentsInChildren<Image>(true);
                if (hijos.Length > 1) return hijos[1];
            }

            return null;
        }

        public void MostrarPista(bool visible)
        {
            PermitirBotonesDeApoyoSobreModal(visible);
            if (visible)
            {
                DesactivarRaycastFondo(_ref.panelPista, "FondoLuz");
                MostrarSenas(false, null);
            }

            ControladorAudioReto.Activar(_ref.panelPista, visible);
            if (_ref.estadoCorrecto == null || !_ref.estadoCorrecto.activeSelf)
            {
                ControladorAudioReto.Activar(_ref.personajeGuia, !visible);
                if (!visible)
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

        public void MostrarSenas(bool visible, string archivoVideo)
        {
            if (!visible)
            {
                OcultarRecuadroSenas();
                _controladorVideo.Detener(_ref.reproductorSenas, _ref.pantallaVideo);
                if (_ref.panelSenas != null && _ref.panelSenas.activeSelf)
                {
                    BloquearCapaBase(false);
                    ControladorAudioReto.Activar(_ref.panelSenas, false);
                }
                return;
            }

            if (PistaVisible) MostrarPista(false);

            TMP_FontAsset fuente = _ref.textoProgreso != null ? _ref.textoProgreso.font : null;
            _recuadroSenas = RecuadroSenasFlotante.ObtenerOCrear(transform, fuente, AlCerrarRecuadroSenas);
            if (_recuadroSenas != null)
            {
                ControladorAudioReto.Activar(_ref.panelSenas, false);
                _recuadroSenas.Mostrar(archivoVideo, BienvenidaVisible);
                ControladorAudioReto.AplicarEstiloBotonLectura(_ref.botonSenas, true);
                return;
            }

            PermitirBotonesDeApoyoSobreModal(false);
            ControladorAudioReto.Activar(_ref.panelPista, false);
            ControladorAudioReto.Activar(_ref.panelSenas, true);
            BloquearCapaBase(true);

            bool disponible = _controladorVideo.PrepararYReproducir(
                _ref.reproductorSenas, _ref.pantallaVideo, _ref.textoEstadoSenas, _ref.botonReproducirSenas,
                archivoVideo, MENSAJE_VIDEO_PENDIENTE);

            ControladorAudioReto.EnfocarControl(disponible ? _ref.botonReproducirSenas : _ref.botonCerrarSenas);
        }

        private void OcultarRecuadroSenas()
        {
            if (_recuadroSenas != null) _recuadroSenas.Ocultar();
            ControladorAudioReto.AplicarEstiloBotonLectura(_ref.botonSenas, false);
        }

        private void AlCerrarRecuadroSenas()
        {
            ControladorAudioReto.AplicarEstiloBotonLectura(_ref.botonSenas, false);
        }

        public void AlternarVideo()
        {
            if (_recuadroSenas != null && _recuadroSenas.Visible)
            {
                _recuadroSenas.AlternarPausa();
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
            grupo.alpha = permitido ? 1f : 0.45f;
        }

        public void PermitirRegresar(bool permitido)
        {
            if (_ref.botonRegresar != null) _ref.botonRegresar.interactable = permitido;
        }

        public void MostrarConfiguracion(bool visible)
        {
            if (!visible)
            {
                CerrarConfiguracion();
                return;
            }

            OcultarRecuadroSenas();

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
            int cantidad = _ref.tarjetas != null ? _ref.tarjetas.Length : 0;
            if (cantidad > 0)
            {
                _accionesTarjetas = new UnityAction[cantidad];
                for (int i = 0; i < cantidad; i++)
                {
                    int indice = i;
                    _accionesTarjetas[i] = () => OnTarjetaSeleccionada?.Invoke(indice);
                    ControladorAudioReto.Escuchar(_ref.tarjetas[i]?.boton, _accionesTarjetas[i]);
                }
            }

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
            if (_ref.tarjetas != null && _accionesTarjetas != null)
            {
                for (int i = 0; i < _ref.tarjetas.Length && i < _accionesTarjetas.Length; i++)
                {
                    ControladorAudioReto.Olvidar(_ref.tarjetas[i]?.boton, _accionesTarjetas[i]);
                }
            }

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
                RectTransform rect = _ref.imagenPersonajeGuia.rectTransform;
                rect.localEulerAngles = Vector3.zero;
                rect.localScale = Vector3.one;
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
            const float DURACION = 0.36f;
            float tiempo = 0f;
            while (tiempo < DURACION && rect != null)
            {
                tiempo += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(tiempo / DURACION);
                float angulo = Mathf.Sin(t * Mathf.PI * 3f) * 4.5f * (1f - t);
                float escala = 1f + Mathf.Sin(t * Mathf.PI) * 0.035f;
                rect.localEulerAngles = new Vector3(0f, 0f, angulo);
                rect.localScale = new Vector3(escala, escala, 1f);
                yield return null;
            }

            if (rect != null)
            {
                rect.localEulerAngles = Vector3.zero;
                rect.localScale = Vector3.one;
            }
            _reaccionIncorrecta = null;
        }

        private void PrepararTarjetas(int brillo, int incorrecta, int correcta, bool interactuables)
        {
            if (_ref.tarjetas == null) return;
            for (int i = 0; i < _ref.tarjetas.Length; i++)
            {
                TarjetaRespuestaVista tarjeta = _ref.tarjetas[i];
                if (tarjeta == null) continue;
                ControladorAudioReto.Activar(tarjeta.brilloSeleccion, i == brillo);
                ControladorAudioReto.Activar(tarjeta.bordeIncorrecto, i == incorrecta);
                ControladorAudioReto.Activar(tarjeta.bordeCorrecto, i == correcta);
                if (tarjeta.boton != null) tarjeta.boton.interactable = interactuables;
            }
        }

        private IEnumerator MostrarCelebracion()
        {
            BloquearCapaBase(true);
            yield return new WaitForSecondsRealtime(ESPERA_CELEBRACION);
            ControladorAudioReto.Activar(_ref.personajeGuia, false);
            ControladorAudioReto.Activar(_ref.estadoCorrecto, true);
            if (_ref.animacionCelebracion != null) _ref.animacionCelebracion.ReproducirContinuo();
            ControladorAudioReto.EnfocarControl(_ref.botonSiguiente);

            RectTransform contenido = _ref.contenidoCelebracion;
            if (contenido != null && !PanelConfiguracionAccesibilidad.MovimientoReducidoActivo)
            {
                float tiempo = 0f;
                while (tiempo < DURACION_ENTRADA)
                {
                    tiempo += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(tiempo / DURACION_ENTRADA);
                    contenido.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, 1f - (1f - t) * (1f - t));
                    yield return null;
                }
            }

            if (contenido != null) contenido.localScale = Vector3.one;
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

        private Button BotonTarjeta(int indice)
        {
            if (_ref.tarjetas == null || indice < 0 || indice >= _ref.tarjetas.Length || _ref.tarjetas[indice] == null)
                return null;
            return _ref.tarjetas[indice].boton;
        }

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
