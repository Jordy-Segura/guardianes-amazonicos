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
        private RecuadroSenasFlotante _recuadroSenas;
        private GameObject _panelConfiguracion;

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
            OcultarRecuadroSenas();
            _controladorVideo.Detener(_reproductorSenas, _pantallaVideo);
        }

        private void Start()
        {
            PanelConfiguracionAccesibilidad.AplicarPreferencias(_fuenteAudio);
            if (_animacionPersonaje != null) _animacionPersonaje.ReproducirContinuo();
            ControladorAudioReto.AplicarEstiloBotonLectura(_botonAudio, RetoSeleccionView.ModoLecturaActivo);

            if (RetoSeleccionView.ModoLecturaActivo && _fuenteAudio != null && _fuenteAudio.clip != null)
            {
                ControladorAudioReto.Reproducir(_fuenteAudio, _fuenteAudio.clip);
            }

            ControladorAudioReto.EnfocarControl(_botonComenzar);
            CrearBotonSalirEnInicio();
        }

        private void CrearBotonSalirEnInicio()
        {
            if (SceneManager.GetActiveScene().buildIndex != 0) return;
            RectTransform padre = _capaBase != null ? _capaBase.transform as RectTransform : transform as RectTransform;
            if (padre == null || padre.Find("BotonSalirJuego") != null) return;

            TMP_FontAsset fuente = _textoProgreso != null ? _textoProgreso.font : TMP_Settings.defaultFontAsset;
            GameObject go = new GameObject("BotonSalirJuego", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(padre, false);
            RectTransform rect = go.transform as RectTransform;
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = new Vector2(-36f, 28f);
            rect.sizeDelta = new Vector2(190f, 64f);

            Image img = go.GetComponent<Image>();
            img.color = new Color32(0xC2, 0x3B, 0x2E, 0xFF);

            Outline borde = go.AddComponent<Outline>();
            borde.effectColor = new Color32(0xF4, 0xC6, 0x3E, 0xFF);
            borde.effectDistance = new Vector2(3f, -3f);

            Button boton = go.GetComponent<Button>();
            boton.targetGraphic = img;
            boton.onClick.AddListener(MostrarConfiguracion);

            GameObject goTxt = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
            goTxt.transform.SetParent(rect, false);
            RectTransform rt = goTxt.transform as RectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            TMP_Text tmp = goTxt.GetComponent<TextMeshProUGUI>();
            if (fuente != null) tmp.font = fuente;
            tmp.text = "Salir";
            tmp.fontSize = 28f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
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
            OcultarRecuadroSenas();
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
            if (_recuadroSenas != null && _recuadroSenas.Visible)
            {
                CerrarPanelSenas();
                return;
            }

            TMP_FontAsset fuente = _textoProgreso != null ? _textoProgreso.font : null;
            _recuadroSenas = RecuadroSenasFlotante.ObtenerOCrear(transform, fuente, AlCerrarRecuadroSenas);
            if (_recuadroSenas != null)
            {
                ControladorAudioReto.Activar(_panelSenas, false);
                _recuadroSenas.Mostrar(ResolverArchivoVideoSenas(), true);
                ControladorAudioReto.AplicarEstiloBotonLectura(_botonSenas, true);
                return;
            }

            DetenerAudio();
            ControladorAudioReto.Activar(_panelSenas, true);
            BloquearCapaBase(true);

            bool disponible = _controladorVideo.PrepararYReproducir(
                _reproductorSenas, _pantallaVideo, _textoEstadoSenas, _botonReproducirSenas,
                ResolverArchivoVideoSenas(), MENSAJE_VIDEO_PENDIENTE);

            ControladorAudioReto.EnfocarControl(disponible ? _botonReproducirSenas : _botonCerrarSenas);
        }

        public void CerrarPanelSenas()
        {
            OcultarRecuadroSenas();
            _controladorVideo.Detener(_reproductorSenas, _pantallaVideo);
            if (_panelSenas != null && _panelSenas.activeSelf)
            {
                ControladorAudioReto.Activar(_panelSenas, false);
                BloquearCapaBase(false);
            }
            ControladorAudioReto.EnfocarControl(_botonComenzar);
        }

        private void OcultarRecuadroSenas()
        {
            if (_recuadroSenas != null) _recuadroSenas.Ocultar();
            ControladorAudioReto.AplicarEstiloBotonLectura(_botonSenas, false);
        }

        private void AlCerrarRecuadroSenas()
        {
            ControladorAudioReto.AplicarEstiloBotonLectura(_botonSenas, false);
        }

        public void ReproducirVideoSenas()
        {
            if (_recuadroSenas != null && _recuadroSenas.Visible)
            {
                _recuadroSenas.AlternarPausa();
                return;
            }

            _controladorVideo.AlternarReproduccion(_reproductorSenas, _pantallaVideo, _textoEstadoSenas);
        }

        private string ResolverArchivoVideoSenas()
        {
            if (!string.IsNullOrWhiteSpace(_archivoVideoSenas)) return _archivoVideoSenas;
            bool esRecompensa = SceneManager.GetActiveScene().name.IndexOf("Recompensa", StringComparison.OrdinalIgnoreCase) >= 0;
            return esRecompensa ? VIDEO_RECOMPENSA_DEFECTO : VIDEO_BIENVENIDA_DEFECTO;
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
