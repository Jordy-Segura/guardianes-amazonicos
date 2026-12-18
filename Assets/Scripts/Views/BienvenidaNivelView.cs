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
        private PanelSenasLateral _panelSenasLateral;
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
                Mecanicas.EfectosAmbienteSelva.Adjuntar(_capaBase.transform as RectTransform, 14);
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
        }

        public void PermitirNavegacion(bool regresar, bool avanzar)
        {
            if (_botonRegresar != null) _botonRegresar.interactable = regresar;
            if (_botonAvanzar != null) _botonAvanzar.interactable = avanzar;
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

        public void MostrarPanelSenas()
        {
            if (_panelSenasLateral != null && _panelSenasLateral.EstaVisible)
            {
                CerrarPanelSenas();
                return;
            }

            RetoSeleccionView.ModoSenasActivo = true;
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
            string seccion = esRecompensa ? "Recompensa" : "Bienvenida";
            string subtitulo = esRecompensaNivel2
                ? "¡Felicidades, Guardián de los Animales! Completaste el Nivel 2 y ganaste tu insignia."
                : (esRecompensa
                    ? "¡Felicidades, guardián! Completaste todas las actividades del Nivel 1."
                    : "¡Hola, guardián! Bienvenido a la selva amazónica. Presiona Comenzar para iniciar la aventura.");

            _panelSenasLateral?.Mostrar(ResolverArchivoVideoSenas(), seccion, subtitulo);
        }

        public void CerrarPanelSenas()
        {
            RetoSeleccionView.ModoSenasActivo = false;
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
