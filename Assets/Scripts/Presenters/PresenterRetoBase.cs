using System;
using System.IO;
using GuardianesAmazonicos.Models;
using GuardianesAmazonicos.Persistence;
using GuardianesAmazonicos.Presenters.States;
using GuardianesAmazonicos.Views;
using UnityEngine;

namespace GuardianesAmazonicos.Presenters
{
    /// <summary>
    /// Clase base reutilizable para todos los presenters de actividades de selección
    /// (MVP + Patrón State). Orquesta la vista pasiva (<see cref="IActividadRetoView"/>),
    /// el modelo de dominio (<see cref="RetoSeleccionModel"/>), la persistencia
    /// (<see cref="IProgresoRepository"/>) y delega el ciclo de estados a
    /// <see cref="MaquinaEstadosActividad"/>.
    /// </summary>
    public abstract class PresenterRetoBase : MonoBehaviour, IContextoEstadoActividad
    {
        protected const string MENSAJE_SIN_SIGUIENTE =
            "¡Progreso guardado! La siguiente actividad se agregará pronto.";

        [SerializeField] protected RetoSeleccionConfiguracion _configuracion;
        [SerializeField] protected RetoSeleccionView _vista;

        protected RetoSeleccionModel _modelo;
        protected IProgresoRepository _repositorio;

        private MaquinaEstadosActividad _maquinaEstados;
        private EstadoBienvenida _estadoBienvenida;
        private EstadoSinSeleccion _estadoSinSeleccion;
        private EstadoTarjetaSeleccionada _estadoTarjetaSeleccionada;
        private EstadoIncorrecto _estadoIncorrecto;
        private EstadoCorrecto _estadoCorrecto;

        public RetoSeleccionConfiguracion Configuracion => _configuracion;
        public string EstadoActualNombre => _maquinaEstados?.EstadoActual?.Nombre ?? string.Empty;

        IActividadRetoView IContextoEstadoActividad.Vista => _vista;
        RetoSeleccionModel IContextoEstadoActividad.Modelo => _modelo;
        RetoSeleccionConfiguracion IContextoEstadoActividad.Configuracion => _configuracion;
        bool IContextoEstadoActividad.ModoLecturaActivo => RetoSeleccionView.ModoLecturaActivo;

        IEstadoActividad IContextoEstadoActividad.EstadoSinSeleccion => _estadoSinSeleccion;
        IEstadoActividad IContextoEstadoActividad.EstadoTarjetaSeleccionada => _estadoTarjetaSeleccionada;
        IEstadoActividad IContextoEstadoActividad.EstadoIncorrecto => _estadoIncorrecto;
        IEstadoActividad IContextoEstadoActividad.EstadoCorrecto => _estadoCorrecto;

        public void Configurar(RetoSeleccionConfiguracion configuracion, RetoSeleccionView vista)
        {
            _configuracion = configuracion;
            _vista = vista;
        }

        protected virtual bool PermitirBienvenida => false;
        protected virtual string EtiquetaLog => GetType().Name;

        protected virtual void Awake()
        {
            if (_vista == null) _vista = GetComponent<RetoSeleccionView>();
            if (!ValidarConfiguracionInicial())
            {
                Debug.LogError(EtiquetaLog + ": falta la vista o la configuración válida de la actividad.", this);
                enabled = false;
                return;
            }

            _vista.Construir(_configuracion);
            int cantidad = _configuracion.Opciones != null ? _configuracion.Opciones.Length : 0;
            _modelo = new RetoSeleccionModel(_configuracion.IndiceCorrecto, cantidad);
            _repositorio = new JsonProgresoRepository();
            InicializarMaquinaEstados();
        }

        private void InicializarMaquinaEstados()
        {
            _maquinaEstados = new MaquinaEstadosActividad();
            _estadoBienvenida = new EstadoBienvenida(this);
            _estadoSinSeleccion = new EstadoSinSeleccion(this);
            _estadoTarjetaSeleccionada = new EstadoTarjetaSeleccionada(this);
            _estadoIncorrecto = new EstadoIncorrecto(this);
            _estadoCorrecto = new EstadoCorrecto(this);
        }

        protected virtual bool ValidarConfiguracionInicial()
        {
            return _vista != null && _configuracion != null &&
                   _configuracion.Opciones != null && _configuracion.Opciones.Length > 0 &&
                   _configuracion.IndiceCorrecto >= 0 && _configuracion.IndiceCorrecto < _configuracion.Opciones.Length;
        }

        protected virtual void OnEnable()
        {
            if (_vista == null || _modelo == null) return;
            IActividadRetoView vista = _vista;
            if (PermitirBienvenida) vista.OnComenzarSolicitado += Comenzar;
            vista.OnTarjetaSeleccionada += SeleccionarTarjeta;
            vista.OnAceptarSolicitado += Aceptar;
            vista.OnIntentarloDeNuevoSolicitado += IntentarloDeNuevo;
            vista.OnSiguienteSolicitado += Siguiente;
            vista.OnLecturaSolicitada += Leer;
            vista.OnAyudaSolicitada += AbrirPista;
            vista.OnCerrarPistaSolicitado += CerrarPista;
            vista.OnSenasSolicitadas += AbrirSenas;
            vista.OnCerrarSenasSolicitado += CerrarSenas;
            vista.OnReproducirSenasSolicitado += vista.AlternarVideo;
            vista.OnRegresarSolicitado += Regresar;
            vista.OnAvanzarSolicitado += Avanzar;
            vista.OnInicioSolicitado += IrAlInicio;
            vista.OnConfiguracionSolicitada += AbrirConfiguracion;
        }

        protected virtual void OnDisable()
        {
            if (_vista == null) return;
            IActividadRetoView vista = _vista;
            if (PermitirBienvenida) vista.OnComenzarSolicitado -= Comenzar;
            vista.OnTarjetaSeleccionada -= SeleccionarTarjeta;
            vista.OnAceptarSolicitado -= Aceptar;
            vista.OnIntentarloDeNuevoSolicitado -= IntentarloDeNuevo;
            vista.OnSiguienteSolicitado -= Siguiente;
            vista.OnLecturaSolicitada -= Leer;
            vista.OnAyudaSolicitada -= AbrirPista;
            vista.OnCerrarPistaSolicitado -= CerrarPista;
            vista.OnSenasSolicitadas -= AbrirSenas;
            vista.OnCerrarSenasSolicitado -= CerrarSenas;
            vista.OnReproducirSenasSolicitado -= vista.AlternarVideo;
            vista.OnRegresarSolicitado -= Regresar;
            vista.OnAvanzarSolicitado -= Avanzar;
            vista.OnInicioSolicitado -= IrAlInicio;
            vista.OnConfiguracionSolicitada -= AbrirConfiguracion;
        }

        protected virtual void Start()
        {
            if (_modelo == null || _maquinaEstados == null) return;

            IActividadRetoView vista = _vista;
            vista.MostrarProgreso(_configuracion.NumeroEscena, _configuracion.TotalEscenas);
            vista.MostrarPista(false);
            vista.MostrarSenas(false, null);
            if (!PermitirBienvenida || !_configuracion.MostrarBienvenida)
            {
                vista.MostrarBienvenida(false);
            }

            vista.PermitirRegresar(NavegacionNiveles.HayAnterior());
            vista.PermitirAvanzar(RetoYaCompletado() && NavegacionNiveles.HaySiguiente(_configuracion.SiguienteEscena));
            vista.ActualizarEstadoVisualLectura(RetoSeleccionView.ModoLecturaActivo);

            IEstadoActividad estadoInicial = PermitirBienvenida && _configuracion.MostrarBienvenida
                ? (IEstadoActividad)_estadoBienvenida
                : _estadoSinSeleccion;
            _maquinaEstados.Iniciar(estadoInicial);
        }

        // ----- Delegación al Patrón State -----

        protected virtual void Comenzar() => _maquinaEstados?.EstadoActual?.Comenzar();
        protected void SeleccionarTarjeta(int indice) => _maquinaEstados?.EstadoActual?.SeleccionarTarjeta(indice);
        protected void Aceptar() => _maquinaEstados?.EstadoActual?.Aceptar();
        protected void IntentarloDeNuevo() => _maquinaEstados?.EstadoActual?.IntentarloDeNuevo();
        protected void Siguiente() => _maquinaEstados?.EstadoActual?.Siguiente();
        protected void AbrirPista() => _maquinaEstados?.EstadoActual?.AbrirPista();
        protected void CerrarPista() => _maquinaEstados?.EstadoActual?.CerrarPista();
        protected void AbrirSenas() => _maquinaEstados?.EstadoActual?.AbrirSenas();
        protected void CerrarSenas() => _maquinaEstados?.EstadoActual?.CerrarSenas();

        protected void Leer()
        {
            RetoSeleccionView.ModoLecturaActivo = !RetoSeleccionView.ModoLecturaActivo;
            _vista.ActualizarEstadoVisualLectura(RetoSeleccionView.ModoLecturaActivo);
            if (!RetoSeleccionView.ModoLecturaActivo)
            {
                _vista.DetenerAudio();
                return;
            }

            ReproducirEstadoActual();
        }

        protected void ReproducirEstadoActual()
        {
            AudioClip clip = ObtenerClipEstadoActual();
            if (clip != null) _vista.ReproducirAudio(clip);
        }

        protected virtual AudioClip ObtenerClipEstadoActual() => _maquinaEstados?.ObtenerClipLecturaActual();
        protected virtual AudioClip ObtenerAudioAcierto() => _configuracion.AudioFelicitacion;
        protected virtual AudioClip ObtenerAudioError(int indice) => _configuracion.ObtenerAudioCorreccion(indice);
        protected virtual void AlFallarRespuesta(int indice) { }
        protected virtual void AlReintentar() { }

        protected void Regresar() => NavegacionNiveles.CargarAnterior();
        protected void IrAlInicio() => NavegacionNiveles.CargarInicio();

        protected void Avanzar()
        {
            if ((_modelo != null && _modelo.Resuelto) || RetoYaCompletado())
            {
                NavegarSiguiente();
            }
        }

        protected void AbrirConfiguracion()
        {
            _vista.DetenerAudio();
            _vista.MostrarConfiguracion(true);
        }

        // ----- Implementación de IContextoEstadoActividad -----

        void IContextoEstadoActividad.CambiarEstado(IEstadoActividad nuevoEstado) =>
            _maquinaEstados?.CambiarEstado(nuevoEstado);

        void IContextoEstadoActividad.ReproducirLecturaSiActiva()
        {
            if (RetoSeleccionView.ModoLecturaActivo) ReproducirEstadoActual();
        }

        void IContextoEstadoActividad.GuardarProgresoReto() => GuardarProgreso();
        void IContextoEstadoActividad.NotificarFallo(int indice) => AlFallarRespuesta(indice);
        void IContextoEstadoActividad.NotificarReintento() => AlReintentar();

        void IContextoEstadoActividad.NavegarSiguiente() => NavegarSiguiente();

        AudioClip IContextoEstadoActividad.ObtenerAudioAcierto() => ObtenerAudioAcierto();
        AudioClip IContextoEstadoActividad.ObtenerAudioError(int indice) => ObtenerAudioError(indice);

        IEstadoActividad IContextoEstadoActividad.CrearEstadoPista(IEstadoActividad estadoPrevio) =>
            new EstadoPista(this, estadoPrevio);

        IEstadoActividad IContextoEstadoActividad.CrearEstadoSenas(IEstadoActividad estadoPrevio, string archivoVideo) =>
            new EstadoSenas(this, estadoPrevio, archivoVideo);

        private void NavegarSiguiente()
        {
            _vista.DetenerAudio();
            if (!NavegacionNiveles.CargarSiguiente(_configuracion.SiguienteEscena))
            {
                _vista.MostrarAvisoSinSiguiente(MENSAJE_SIN_SIGUIENTE);
            }
        }

        // ----- Persistencia de Progreso -----

        protected virtual void AplicarBanderasProgreso(ProgresoEstudianteData progreso)
        {
            int nivel = _configuracion.Nivel;
            int escena = _configuracion.NumeroEscena;

            if (nivel == 1)
            {
                if (escena == 2) progreso.retoMonoCompletado = true;
                else if (escena == 3) progreso.retoGuacamayoCompletado = true;
                else if (escena == 5) progreso.retoJaguarCompletado = true;
                else if (escena == 6) progreso.retoTortugaCompletado = true;
                else if (escena == 9) progreso.retoPlatanoCompletado = true;

                progreso.aventuraIniciada = true;
                progreso.puntoProgresoActual = Math.Max(progreso.puntoProgresoActual, escena);
                progreso.totalPuntosProgreso = Math.Max(progreso.totalPuntosProgreso, _configuracion.TotalEscenas);
            }
            else if (nivel == 2)
            {
                if (escena == 1) progreso.RetoMonoCuriosoCompletado = true;
                progreso.ProgresoNivel2 = Math.Max(progreso.ProgresoNivel2, escena);
            }
        }

        protected virtual void GuardarProgreso()
        {
            try
            {
                ProgresoEstudianteData progreso = _repositorio.Cargar();
                AplicarBanderasProgreso(progreso);
                _repositorio.Guardar(progreso);
            }
            catch (Exception excepcion) when (excepcion is IOException || excepcion is UnauthorizedAccessException || excepcion is ArgumentException)
            {
                Debug.LogError(EtiquetaLog + ": no se pudo guardar el avance. " + excepcion.Message, this);
            }
        }

        protected virtual bool RetoYaCompletado()
        {
            try
            {
                ProgresoEstudianteData progreso = _repositorio.Cargar();
                int nivel = _configuracion.Nivel;
                int escena = _configuracion.NumeroEscena;
                if (nivel == 2) return (escena == 1 && progreso.RetoMonoCuriosoCompletado) || progreso.ProgresoNivel2 >= escena;
                if (progreso.puntoProgresoActual >= escena) return true;
                if (escena == 2) return progreso.retoMonoCompletado;
                if (escena == 3) return progreso.retoGuacamayoCompletado;
                if (escena == 5) return progreso.retoJaguarCompletado;
                if (escena == 6) return progreso.retoTortugaCompletado;
                if (escena == 9) return progreso.retoPlatanoCompletado;
                return false;
            }
            catch (Exception excepcion) when (excepcion is IOException || excepcion is UnauthorizedAccessException || excepcion is ArgumentException)
            {
                return false;
            }
        }
    }
}
