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
        private const int ESCENA_RECOMPENSA = 10;
        private const int TOTAL_ESCENAS_NIVEL_2 = 10;

        [SerializeField] private BienvenidaNivelView _vista;
        [SerializeField, Min(1)] private int _numeroEscena = ESCENA_RECOMPENSA;
        [Tooltip("Vacío: se usa la siguiente escena de Build Profiles o el inicio.")]
        [SerializeField] private string _siguienteEscena;

        [Header("Insignia")]
        [SerializeField] private GameObject _panelRecompensa;
        [SerializeField] private Button _botonRecompensa;
        [SerializeField] private Button _botonContinuar;
        [SerializeField] private AnimacionEntradaUI _animacionRecompensa;

        private ServicioProgresoAventura _servicioProgreso;

        private void Awake()
        {
            if (_vista == null)
            {
                Debug.LogError("RecompensaNivelPresenter: falta asignar la vista de la recompensa.", this);
                enabled = false;
                return;
            }

            _servicioProgreso = new ServicioProgresoAventura(null, nameof(RecompensaNivelPresenter));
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

            _vista.MostrarProgreso(ESCENA_RECOMPENSA, TOTAL_ESCENAS_NIVEL_2);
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
                _vista.ReproducirClipOActual("n2_insignia");
            }
            if (RetoSeleccionView.ModoSenasActivo)
            {
                _vista.ActualizarSenasRecompensa(
                    "Insignia obtenida",
                    "¡Insignia obtenida! Eres un verdadero Guardián de los Animales.");
            }
            _vista.MostrarProgreso(ESCENA_RECOMPENSA, TOTAL_ESCENAS_NIVEL_2);

            Enfocar(_botonContinuar);
        }

        private void GuardarNivelCompletado()
        {
            _servicioProgreso.RegistrarRecompensaNivel2(ESCENA_RECOMPENSA, this);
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
