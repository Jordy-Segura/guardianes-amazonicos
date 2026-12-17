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
        protected const string MENSAJE_SIN_SIGUIENTE = GestorRetroalimentacionReto.SIN_SIGUIENTE_DEFECTO;

        [SerializeField] protected RetoSeleccionConfiguracion _configuracion;
        [SerializeField] protected RetoSeleccionView _vista;

        protected RetoSeleccionModel _modelo;
        protected IProgresoRepository _repositorio;
        protected ServicioProgresoAventura _servicioProgreso;

        public RetoSeleccionConfiguracion Configuracion => _configuracion;
        public bool EstaResuelto => _modelo != null && _modelo.Resuelto;

        public event Action OnReintentoMecanica;
        public event Action OnMecanicaActivada;
        public event Action<int> OnRondaCambiada;

        protected void NotificarRondaCambiada(int indiceRonda) => OnRondaCambiada?.Invoke(indiceRonda);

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
            _servicioProgreso = new ServicioProgresoAventura(_repositorio, EtiquetaLog);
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
            _vista.ActualizarEstadoVisualSenas(RetoSeleccionView.ModoSenasActivo);
            if (RetoSeleccionView.ModoLecturaActivo) ReproducirEstadoActual();
            if (RetoSeleccionView.ModoSenasActivo) SincronizarSenasConEstadoActual();
        }

        protected virtual void Comenzar()
        {
            _vista.DetenerAudio();
            _vista.MostrarBienvenida(false);
            OnMecanicaActivada?.Invoke();
            if (RetoSeleccionView.ModoLecturaActivo) ReproducirEstadoActual();
            if (RetoSeleccionView.ModoSenasActivo) SincronizarSenasConEstadoActual();
        }

        /// <summary>
        /// Permite a una mecánica interactiva (lupa, arrastrar a canasta, limpieza, siembra, etc.)
        /// validar y completar el reto pasando por la lógica centralizada de progreso y audio.
        /// </summary>
        public virtual void ResolverPorMecanica(int indiceCorrecto = -1)
        {
            if (_modelo == null || _modelo.Resuelto) return;
            int indice = indiceCorrecto >= 0 ? indiceCorrecto : _configuracion.IndiceCorrecto;
            _modelo.Seleccionar(indice);
            Aceptar();
        }

        /// <summary>
        /// Permite a una mecánica interactiva reportar un intento incorrecto usando el mismo
        /// flujo accesible de corrección visual, rostro del guía y voz de retroalimentación.
        /// </summary>
        public virtual void ReportarErrorPorMecanica(int indiceError, string explicacionPersonalizada = null)
        {
            if (_modelo == null || _modelo.Resuelto) return;
            int cantidad = _configuracion != null && _configuracion.Opciones != null ? _configuracion.Opciones.Length : 3;
            int idx = Mathf.Clamp(indiceError, 0, Mathf.Max(0, cantidad - 1));
            _modelo.Seleccionar(idx);
            AlFallarRespuesta(idx);

            string explicacion = !string.IsNullOrWhiteSpace(explicacionPersonalizada)
                ? explicacionPersonalizada
                : _configuracion.ObtenerExplicacion(idx);

            _vista.MostrarIncorrecta(idx, explicacion);
            if (RetoSeleccionView.ModoSenasActivo)
            {
                NotificarSeccionSenas("error", "Corrección", explicacion);
            }
            if (RetoSeleccionView.ModoLecturaActivo)
            {
                AudioClip clip = ObtenerAudioError(idx);
                if (clip != null) _vista.ReproducirAudio(clip);
            }
        }

        /// <summary>
        /// Actualiza el panel lateral izquierdo de lengua de señas para una sección específica
        /// (p. ej. "paso2", "pista", "error", "acierto", "carta_2"), usando el video específico
        /// si existe o el video base de la escena como respaldo.
        /// </summary>
        public void NotificarSeccionSenas(string sufijoVideo, string nombreSeccion, string textoSeccion)
        {
            if (_vista == null || !RetoSeleccionView.ModoSenasActivo) return;
            string video = ResolverVideoSeccionSenas(sufijoVideo);
            if (!_vista.SenasVisibles)
            {
                _vista.MostrarSenas(true, video, nombreSeccion, textoSeccion);
            }
            else
            {
                _vista.ActualizarSenasSeccion(video, nombreSeccion, textoSeccion);
            }
        }

        protected string ResolverVideoSeccionSenas(string sufijo)
        {
            string baseVideo = _vista != null && _vista.BienvenidaVisible
                ? _configuracion.BienvenidaVideoSenas
                : _configuracion.VideoSenas;

            if (!string.IsNullOrWhiteSpace(sufijo) && !string.IsNullOrWhiteSpace(baseVideo))
            {
                string sinExt = Path.GetFileNameWithoutExtension(baseVideo);
                string candidato = sinExt + "_" + sufijo + ".mp4";
                if (ControladorVideoSenas.ExisteVideo(candidato))
                {
                    return candidato;
                }
            }

            // Respaldo genérico por tipo de sección (pista, error, acierto)
            if (!string.IsNullOrWhiteSpace(sufijo))
            {
                string generico = "senas_comun_" + sufijo + ".mp4";
                if (ControladorVideoSenas.ExisteVideo(generico))
                {
                    return generico;
                }
            }

            return baseVideo;
        }

        protected void SincronizarSenasConEstadoActual()
        {
            if (_vista == null || _configuracion == null) return;

            if (_vista.BienvenidaVisible)
            {
                _vista.MostrarSenas(true, _configuracion.BienvenidaVideoSenas, "Bienvenida", _configuracion.BienvenidaDescripcion);
                return;
            }

            if (_vista.PistaVisible)
            {
                _vista.MostrarSenas(true, ResolverVideoSeccionSenas("pista"), "Ayuda / Pista", _configuracion.Pista);
                return;
            }

            if (_vista.EstadoCorrectoVisible || (_modelo != null && _modelo.Resuelto))
            {
                _vista.MostrarSenas(true, ResolverVideoSeccionSenas("acierto"), "¡Muy bien!", _configuracion.Felicitacion);
                return;
            }

            if (_vista.RespuestaIncorrectaVisible && _modelo != null)
            {
                string exp = _configuracion.ObtenerExplicacion(_modelo.IndiceSeleccionado);
                _vista.MostrarSenas(true, ResolverVideoSeccionSenas("error"), "Corrección", exp);
                return;
            }

            _vista.MostrarSenas(true, _configuracion.VideoSenas, "Instrucción", _configuracion.Pregunta);
        }

        /// <summary>Reproduce el nombre hablado de una opción cuando el modo lectura está encendido.</summary>
        public virtual void ReproducirPronunciacionOpcion(int indice)
        {
            if (!RetoSeleccionView.ModoLecturaActivo) return;
            AudioClip clip = ObtenerAudioOpcion(indice);
            if (clip != null) _vista.ReproducirAudio(clip);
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
                string felicitacion = GestorRetroalimentacionReto.ResolverFelicitacion(_configuracion.Felicitacion);
                _vista.MostrarCorrecta(indice, felicitacion);
                if (RetoSeleccionView.ModoSenasActivo)
                {
                    NotificarSeccionSenas("acierto", "¡Muy bien!", felicitacion);
                }
                if (RetoSeleccionView.ModoLecturaActivo)
                {
                    _vista.ReproducirAudio(ObtenerAudioAcierto());
                }
                _vista.PermitirAvanzar(NavegacionNiveles.HaySiguiente(_configuracion.SiguienteEscena));
                return;
            }

            AlFallarRespuesta(indice);
            string explicacionError = _configuracion.ObtenerExplicacion(indice);
            _vista.MostrarIncorrecta(indice, explicacionError);
            if (RetoSeleccionView.ModoSenasActivo)
            {
                NotificarSeccionSenas("error", "Corrección", explicacionError);
            }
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
            OnReintentoMecanica?.Invoke();
            _vista.EnfocarTarjeta(0);
            if (RetoSeleccionView.ModoLecturaActivo) ReproducirEstadoActual();
            if (RetoSeleccionView.ModoSenasActivo) SincronizarSenasConEstadoActual();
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
            if (RetoSeleccionView.ModoSenasActivo) NotificarSeccionSenas("pista", "Ayuda / Pista", _configuracion.Pista);
        }

        protected void CerrarPista()
        {
            _vista.DetenerAudio();
            _vista.MostrarPista(false);
            _vista.EnfocarTarjeta(_modelo.IndiceSeleccionado);
            if (RetoSeleccionView.ModoLecturaActivo) ReproducirEstadoActual();
            if (RetoSeleccionView.ModoSenasActivo) SincronizarSenasConEstadoActual();
        }

        protected void AbrirSenas()
        {
            RetoSeleccionView.ModoSenasActivo = !RetoSeleccionView.ModoSenasActivo;
            if (!RetoSeleccionView.ModoSenasActivo)
            {
                _vista.MostrarSenas(false, null);
                return;
            }

            SincronizarSenasConEstadoActual();
        }

        protected void CerrarSenas()
        {
            RetoSeleccionView.ModoSenasActivo = false;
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

        protected virtual void AplicarBanderasProgreso(ProgresoEstudianteData progreso) { }

        protected virtual void GuardarProgreso()
        {
            if (_servicioProgreso == null) _servicioProgreso = new ServicioProgresoAventura(_repositorio, EtiquetaLog);
            _servicioProgreso.RegistrarActividadCompletada(
                _configuracion.Nivel,
                _configuracion.NumeroEscena,
                _configuracion.TotalEscenas,
                AplicarBanderasProgreso,
                this);
        }

        protected virtual bool RetoYaCompletado()
        {
            if (_servicioProgreso == null) _servicioProgreso = new ServicioProgresoAventura(_repositorio, EtiquetaLog);
            return _servicioProgreso.EstaActividadCompletada(_configuracion.Nivel, _configuracion.NumeroEscena);
        }
    }
}
