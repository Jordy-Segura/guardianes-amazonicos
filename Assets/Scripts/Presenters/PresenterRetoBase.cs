using System;
using System.IO;
using GuardianesAmazonicos.Models;
using GuardianesAmazonicos.Persistence;
using GuardianesAmazonicos.Views;
using UnityEngine;

namespace GuardianesAmazonicos.Presenters
{
    /// <summary>
    /// Clase base reutilizable para todos los presenters de actividades de selección
    /// (MVP). Centraliza eventos de vista, lectura en voz alta, pistas, lengua de señas,
    /// navegación y persistencia del progreso (AC-17, AC-18).
    /// </summary>
    public abstract class PresenterRetoBase : MonoBehaviour
    {
        protected const string MENSAJE_SIN_SIGUIENTE =
            "¡Progreso guardado! La siguiente actividad se agregará pronto.";

        [SerializeField] protected RetoSeleccionConfiguracion _configuracion;
        [SerializeField] protected RetoSeleccionView _vista;

        protected RetoSeleccionModel _modelo;
        protected IProgresoRepository _repositorio;

        public RetoSeleccionConfiguracion Configuracion => _configuracion;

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
            if (PermitirBienvenida) _vista.OnComenzarSolicitado += Comenzar;
            _vista.OnTarjetaSeleccionada += SeleccionarTarjeta;
            _vista.OnAceptarSolicitado += Aceptar;
            _vista.OnIntentarloDeNuevoSolicitado += IntentarloDeNuevo;
            _vista.OnSiguienteSolicitado += Siguiente;
            _vista.OnLecturaSolicitada += Leer;
            _vista.OnAyudaSolicitada += AbrirPista;
            _vista.OnCerrarPistaSolicitado += CerrarPista;
            _vista.OnSenasSolicitadas += AbrirSenas;
            _vista.OnCerrarSenasSolicitado += CerrarSenas;
            _vista.OnReproducirSenasSolicitado += _vista.AlternarVideo;
            _vista.OnRegresarSolicitado += Regresar;
            _vista.OnAvanzarSolicitado += Avanzar;
            _vista.OnInicioSolicitado += IrAlInicio;
            _vista.OnConfiguracionSolicitada += AbrirConfiguracion;
        }

        protected virtual void OnDisable()
        {
            if (_vista == null) return;
            if (PermitirBienvenida) _vista.OnComenzarSolicitado -= Comenzar;
            _vista.OnTarjetaSeleccionada -= SeleccionarTarjeta;
            _vista.OnAceptarSolicitado -= Aceptar;
            _vista.OnIntentarloDeNuevoSolicitado -= IntentarloDeNuevo;
            _vista.OnSiguienteSolicitado -= Siguiente;
            _vista.OnLecturaSolicitada -= Leer;
            _vista.OnAyudaSolicitada -= AbrirPista;
            _vista.OnCerrarPistaSolicitado -= CerrarPista;
            _vista.OnSenasSolicitadas -= AbrirSenas;
            _vista.OnCerrarSenasSolicitado -= CerrarSenas;
            _vista.OnReproducirSenasSolicitado -= _vista.AlternarVideo;
            _vista.OnRegresarSolicitado -= Regresar;
            _vista.OnAvanzarSolicitado -= Avanzar;
            _vista.OnInicioSolicitado -= IrAlInicio;
            _vista.OnConfiguracionSolicitada -= AbrirConfiguracion;
        }

        protected virtual void Start()
        {
            if (_modelo == null) return;
            _vista.MostrarProgreso(_configuracion.NumeroEscena, _configuracion.TotalEscenas);
            _vista.MostrarSinSeleccion();
            _vista.MostrarPista(false);
            _vista.MostrarSenas(false, null);
            if (PermitirBienvenida) _vista.MostrarBienvenida(_configuracion.MostrarBienvenida);
            _vista.PermitirRegresar(NavegacionNiveles.HayAnterior());
            // Si el reto ya fue completado, se puede reanudar desde aquí sin perder
            // el avance guardado; un reto nuevo permanece bloqueado.
            _vista.PermitirAvanzar(RetoYaCompletado() && NavegacionNiveles.HaySiguiente(_configuracion.SiguienteEscena));
            _vista.ActualizarEstadoVisualLectura(RetoSeleccionView.ModoLecturaActivo);
            if (RetoSeleccionView.ModoLecturaActivo) ReproducirEstadoActual();
        }

        protected virtual void Comenzar()
        {
            _vista.DetenerAudio();
            _vista.MostrarBienvenida(false);
            if (RetoSeleccionView.ModoLecturaActivo) ReproducirEstadoActual();
        }

        protected virtual void SeleccionarTarjeta(int indice)
        {
            if (!_modelo.Seleccionar(indice)) return;
            _vista.MostrarSeleccion(indice);

            if (RetoSeleccionView.ModoLecturaActivo)
            {
                AudioClip clipOpcion = ObtenerAudioOpcion(indice);
                if (clipOpcion != null) _vista.ReproducirAudio(clipOpcion);
            }
        }

        protected virtual AudioClip ObtenerAudioOpcion(int indice)
        {
            if (_configuracion == null || _configuracion.pronunciaciones == null) return null;
            return indice >= 0 && indice < _configuracion.pronunciaciones.Length
                ? _configuracion.pronunciaciones[indice]
                : null;
        }

        protected virtual void Aceptar()
        {
            if (!_modelo.HaySeleccion || _modelo.Resuelto) return;
            int indice = _modelo.IndiceSeleccionado;

            if (_modelo.Confirmar())
            {
                GuardarProgreso();
                string felicitacion = !string.IsNullOrWhiteSpace(_configuracion.Felicitacion)
                    ? _configuracion.Felicitacion
                    : "¡Lo lograste!";
                _vista.MostrarCorrecta(indice, felicitacion);
                if (RetoSeleccionView.ModoLecturaActivo)
                {
                    _vista.ReproducirAudio(ObtenerAudioAcierto());
                }
                _vista.PermitirAvanzar(NavegacionNiveles.HaySiguiente(_configuracion.SiguienteEscena));
                return;
            }

            AlFallarRespuesta(indice);
            _vista.MostrarIncorrecta(indice, _configuracion.ObtenerExplicacion(indice));
            if (RetoSeleccionView.ModoLecturaActivo)
            {
                _vista.ReproducirAudio(ObtenerAudioError(indice));
            }
        }

        protected void IntentarloDeNuevo()
        {
            if (_modelo.Resuelto) return;
            _vista.DetenerAudio();
            _modelo.Reintentar();
            AlReintentar();
            _vista.MostrarSinSeleccion();
            _vista.EnfocarTarjeta(0);
            if (RetoSeleccionView.ModoLecturaActivo) ReproducirEstadoActual();
        }

        protected virtual void Siguiente()
        {
            _vista.DetenerAudio();
            if (!NavegacionNiveles.CargarSiguiente(_configuracion.SiguienteEscena))
            {
                _vista.MostrarAvisoSinSiguiente(MENSAJE_SIN_SIGUIENTE);
            }
        }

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

        protected virtual AudioClip ObtenerClipEstadoActual()
        {
            if (_vista.BienvenidaVisible)
                return _configuracion.BienvenidaAudio != null ? _configuracion.BienvenidaAudio : _configuracion.AudioLectura;
            if (_vista.PistaVisible)
                return _configuracion.AudioPista != null ? _configuracion.AudioPista : _configuracion.AudioLectura;
            if (_vista.EstadoCorrectoVisible || (_modelo != null && _modelo.Resuelto))
                return ObtenerAudioAcierto() ?? _configuracion.AudioLectura;
            if (_vista.RespuestaIncorrectaVisible && _modelo != null)
                return ObtenerAudioError(_modelo.IndiceSeleccionado) ?? _configuracion.AudioLectura;
            return _configuracion.AudioLectura;
        }

        protected virtual AudioClip ObtenerAudioAcierto() => _configuracion.AudioFelicitacion;
        protected virtual AudioClip ObtenerAudioError(int indice) => _configuracion.ObtenerAudioCorreccion(indice);
        protected virtual void AlFallarRespuesta(int indice) { }
        protected virtual void AlReintentar() { }

        protected void AbrirPista()
        {
            if (_vista.BienvenidaVisible || _modelo.Resuelto) return;
            _vista.MostrarPista(true);
            if (RetoSeleccionView.ModoLecturaActivo) ReproducirEstadoActual();
        }

        protected void CerrarPista()
        {
            _vista.DetenerAudio();
            _vista.MostrarPista(false);
            _vista.EnfocarTarjeta(_modelo.IndiceSeleccionado);
            if (RetoSeleccionView.ModoLecturaActivo) ReproducirEstadoActual();
        }

        protected void AbrirSenas()
        {
            if (_vista.SenasVisibles)
            {
                CerrarSenas();
                return;
            }

            string video = _vista.BienvenidaVisible ? _configuracion.BienvenidaVideoSenas : _configuracion.VideoSenas;
            _vista.MostrarSenas(true, video);
        }

        protected void CerrarSenas()
        {
            _vista.MostrarSenas(false, null);
            if (!_vista.BienvenidaVisible) _vista.EnfocarTarjeta(_modelo.IndiceSeleccionado);
        }

        protected void Regresar() => NavegacionNiveles.CargarAnterior();
        protected void IrAlInicio() => NavegacionNiveles.CargarInicio();

        protected void Avanzar()
        {
            if ((_modelo != null && _modelo.Resuelto) || RetoYaCompletado())
            {
                Siguiente();
            }
        }

        protected void AbrirConfiguracion()
        {
            _vista.DetenerAudio();
            _vista.MostrarConfiguracion(true);
        }

        protected virtual void AplicarBanderasProgreso(ProgresoEstudianteData progreso)
        {
            int nivel = _configuracion.Nivel;
            int escena = _configuracion.NumeroEscena;
            progreso.ObtenerNivel(nivel).Registrar(escena);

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
                return progreso.ObtenerNivel(nivel).EstaCompletada(escena);
            }
            catch (Exception excepcion) when (excepcion is IOException || excepcion is UnauthorizedAccessException || excepcion is ArgumentException)
            {
                return false;
            }
        }
    }
}
