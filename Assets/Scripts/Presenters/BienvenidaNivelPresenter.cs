using System;
using System.IO;
using GuardianesAmazonicos.Models;
using GuardianesAmazonicos.Persistence;
using GuardianesAmazonicos.Views;
using UnityEngine;

namespace GuardianesAmazonicos.Presenters
{
    /// <summary>
    /// Bienvenida del nivel: al pulsar «¡Comenzar!» registra el inicio de la aventura
    /// y abre la primera actividad del nivel.
    /// </summary>
    public sealed class BienvenidaNivelPresenter : MonoBehaviour
    {
        private const int ESCENA_BIENVENIDA = 1;

        [SerializeField] private BienvenidaNivelView _vista;
        [SerializeField, Min(1)] private int _numeroEscena = ESCENA_BIENVENIDA;
        [Tooltip("Vacío: se carga la siguiente escena de Build Profiles.")]
        [SerializeField] private string _siguienteEscena;

        private ServicioProgresoAventura _servicioProgreso;
        private AventuraBienvenidaModel _modelo;
        private bool _insigniaNivel1Entregada;

        private bool EsRecompensaNivel1 =>
            _numeroEscena >= AventuraBienvenidaModel.TotalPuntosProgreso ||
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name
                .IndexOf("Recompensa", StringComparison.OrdinalIgnoreCase) >= 0;

        private void Awake()
        {
            if (_vista == null)
            {
                Debug.LogError("BienvenidaNivelPresenter: falta asignar la vista de bienvenida.", this);
                enabled = false;
                return;
            }

            _servicioProgreso = new ServicioProgresoAventura(null, nameof(BienvenidaNivelPresenter));
            _modelo = new AventuraBienvenidaModel(_servicioProgreso.CargarSeguro());
        }

        private void OnEnable()
        {
            if (_vista == null || _modelo == null) return;

            _vista.OnComenzarSolicitado += IniciarAventura;
            _vista.OnAudioSolicitado += _vista.ReproducirBienvenida;
            _vista.OnSenasSolicitadas += _vista.MostrarPanelSenas;
            _vista.OnCerrarSenasSolicitado += _vista.CerrarPanelSenas;
            _vista.OnReproducirSenasSolicitado += _vista.ReproducirVideoSenas;
            _vista.OnRegresarSolicitado += Regresar;
            _vista.OnAvanzarSolicitado += Avanzar;
            _vista.OnInicioSolicitado += NavegacionNiveles.CargarInicio;
            _vista.OnConfiguracionSolicitada += AbrirConfiguracion;
        }

        private void OnDisable()
        {
            if (_vista == null || _modelo == null) return;

            _vista.OnComenzarSolicitado -= IniciarAventura;
            _vista.OnAudioSolicitado -= _vista.ReproducirBienvenida;
            _vista.OnSenasSolicitadas -= _vista.MostrarPanelSenas;
            _vista.OnCerrarSenasSolicitado -= _vista.CerrarPanelSenas;
            _vista.OnReproducirSenasSolicitado -= _vista.ReproducirVideoSenas;
            _vista.OnRegresarSolicitado -= Regresar;
            _vista.OnAvanzarSolicitado -= Avanzar;
            _vista.OnInicioSolicitado -= NavegacionNiveles.CargarInicio;
            _vista.OnConfiguracionSolicitada -= AbrirConfiguracion;
        }

        private void Start()
        {
            if (_vista == null || _modelo == null) return;
            if (EsRecompensaNivel1)
            {
                _servicioProgreso.RegistrarRecompensaNivel1(_numeroEscena, this);
            }
            _vista.MostrarProgreso(_numeroEscena, AventuraBienvenidaModel.TotalPuntosProgreso);
            // No permitir avanzar por flecha de cabecera hasta completar/iniciar con el botón principal
            _vista.PermitirNavegacion(NavegacionNiveles.HayAnterior(), false);
        }

        private void IniciarAventura()
        {
            _vista.DetenerAudio();
            if (EsRecompensaNivel1 && !_insigniaNivel1Entregada)
            {
                _insigniaNivel1Entregada = true;
                _servicioProgreso.RegistrarRecompensaNivel1(_numeroEscena, this);
                _vista.MostrarProgreso(_numeroEscena, AventuraBienvenidaModel.TotalPuntosProgreso);
                _vista.PermitirNavegacion(NavegacionNiveles.HayAnterior(), NavegacionNiveles.HaySiguiente(_siguienteEscena));
                _vista.MostrarInsigniaNivel1(CargarSiguienteEscena);
                return;
            }

            if (!_modelo.AventuraIniciada)
            {
                _modelo.IniciarAventura();
                _servicioProgreso.GuardarSeguro(_modelo.Progreso, this);
            }

            CargarSiguienteEscena();
        }

        private void CargarSiguienteEscena()
        {
            if (!NavegacionNiveles.CargarSiguiente(_siguienteEscena))
            {
                if (Application.CanStreamedLevelBeLoaded("Escena02_HU02_Mono"))
                {
                    UnityEngine.SceneManagement.SceneManager.LoadScene("Escena02_HU02_Mono");
                }
                else
                {
                    Debug.Log("BienvenidaNivelPresenter: aún no hay una actividad siguiente en Build Profiles.", this);
                }
            }
        }

        private void Regresar()
        {
            NavegacionNiveles.CargarAnterior();
        }

        private void Avanzar()
        {
            if (EsRecompensaNivel1 && _insigniaNivel1Entregada)
            {
                CargarSiguienteEscena();
            }
        }

        private void AbrirConfiguracion()
        {
            _vista.DetenerAudio();
            _vista.MostrarConfiguracion();
        }
    }
}
