using System;
using System.IO;
using GuardianesAmazonicos.Models;
using GuardianesAmazonicos.Persistence;
using GuardianesAmazonicos.Views;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Presenters
{
    /// <summary>
    /// Cierre del Nivel 2: al pulsar «¡Recompensa!» entrega la Insignia del Guardián
    /// de los Animales, registra el nivel como completado y muestra el mensaje final.
    /// La pantalla reutiliza la plantilla de bienvenida para conservar la cabecera
    /// accesible (Lectura, Señas, Inicio y Configuración).
    /// </summary>
    public sealed class RecompensaNivelPresenter : MonoBehaviour
    {
        private const int ESCENA_RECOMPENSA = 12;

        [SerializeField] private BienvenidaNivelView _vista;
        [SerializeField, Min(1)] private int _numeroEscena = ESCENA_RECOMPENSA;
        [Tooltip("Vacío: se usa la siguiente escena de Build Profiles o el inicio.")]
        [SerializeField] private string _siguienteEscena;

        [Header("Insignia")]
        [SerializeField] private GameObject _panelRecompensa;
        [SerializeField] private Button _botonRecompensa;
        [SerializeField] private Button _botonContinuar;
        [SerializeField] private AnimacionEntradaUI _animacionRecompensa;

        private IProgresoRepository _repositorio;

        private void Awake()
        {
            if (_vista == null)
            {
                Debug.LogError("RecompensaNivelPresenter: falta asignar la vista de la recompensa.", this);
                enabled = false;
                return;
            }

            _repositorio = new JsonProgresoRepository();
        }

        private void OnEnable()
        {
            if (_vista == null) return;

            _vista.OnComenzarSolicitado += EntregarRecompensa;
            _vista.OnAudioSolicitado += _vista.ReproducirBienvenida;
            _vista.OnSenasSolicitadas += _vista.MostrarPanelSenas;
            _vista.OnCerrarSenasSolicitado += _vista.CerrarPanelSenas;
            _vista.OnReproducirSenasSolicitado += _vista.ReproducirVideoSenas;
            _vista.OnRegresarSolicitado += Regresar;
            _vista.OnAvanzarSolicitado += Avanzar;
            _vista.OnInicioSolicitado += NavegacionNiveles.CargarInicio;
            _vista.OnConfiguracionSolicitada += AbrirConfiguracion;
            if (_botonContinuar != null) _botonContinuar.onClick.AddListener(Continuar);
        }

        private void OnDisable()
        {
            if (_vista == null) return;

            _vista.OnComenzarSolicitado -= EntregarRecompensa;
            _vista.OnAudioSolicitado -= _vista.ReproducirBienvenida;
            _vista.OnSenasSolicitadas -= _vista.MostrarPanelSenas;
            _vista.OnCerrarSenasSolicitado -= _vista.CerrarPanelSenas;
            _vista.OnReproducirSenasSolicitado -= _vista.ReproducirVideoSenas;
            _vista.OnRegresarSolicitado -= Regresar;
            _vista.OnAvanzarSolicitado -= Avanzar;
            _vista.OnInicioSolicitado -= NavegacionNiveles.CargarInicio;
            _vista.OnConfiguracionSolicitada -= AbrirConfiguracion;
            if (_botonContinuar != null) _botonContinuar.onClick.RemoveListener(Continuar);
        }

        private void Start()
        {
            if (_vista == null) return;

            _vista.MostrarProgreso(_numeroEscena, AventuraBienvenidaModel.TotalPuntosProgreso);
            _vista.PermitirNavegacion(NavegacionNiveles.HayAnterior(), false);
            if (_panelRecompensa != null) _panelRecompensa.SetActive(false);
        }

        private void EntregarRecompensa()
        {
            _vista.DetenerAudio();
            GuardarNivelCompletado();

            if (_botonRecompensa != null) _botonRecompensa.interactable = false;
            if (_panelRecompensa != null) _panelRecompensa.SetActive(true);
            if (_animacionRecompensa != null) _animacionRecompensa.Reproducir(true);

            if (RetoSeleccionView.ModoLecturaActivo)
            {
                _vista.ReproducirAudioActualSinAlternar();
            }

            Enfocar(_botonContinuar);
        }

        private void GuardarNivelCompletado()
        {
            try
            {
                ProgresoEstudianteData progreso = _repositorio.Cargar();
                progreso.ProgresoNivel2 = Math.Max(progreso.ProgresoNivel2, ESCENA_RECOMPENSA);
                progreso.Nivel2Completado = true;
                _repositorio.Guardar(progreso);
            }
            catch (IOException excepcion)
            {
                Debug.LogError("RecompensaNivelPresenter: no se pudo guardar el nivel completado. " + excepcion.Message, this);
            }
            catch (UnauthorizedAccessException excepcion)
            {
                Debug.LogError("RecompensaNivelPresenter: no hay permisos para guardar el nivel completado. " + excepcion.Message, this);
            }
        }

        private void Continuar()
        {
            _vista.DetenerAudio();
            if (!NavegacionNiveles.CargarSiguiente(_siguienteEscena))
            {
                // El Nivel 3 todavía no está construido: se vuelve al inicio de la aventura.
                NavegacionNiveles.CargarInicio();
            }
        }

        private void Regresar()
        {
            NavegacionNiveles.CargarAnterior();
        }

        private void Avanzar()
        {
            NavegacionNiveles.CargarSiguiente(_siguienteEscena);
        }

        private void AbrirConfiguracion()
        {
            _vista.DetenerAudio();
            _vista.MostrarConfiguracion();
        }

        private static void Enfocar(Selectable control)
        {
            if (!Application.isPlaying || control == null || EventSystem.current == null) return;
            if (!control.gameObject.activeInHierarchy || !control.interactable) return;
            EventSystem.current.SetSelectedGameObject(control.gameObject);
        }
    }
}
