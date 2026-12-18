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
    /// (MVP + Patrón State + accesibilidad LSEC).
    /// Orquesta la vista pasiva (<see cref="IActividadRetoView"/>),
    /// el modelo de dominio (<see cref="RetoSeleccionModel"/>), la persistencia
    /// y delega el ciclo de estados a <see cref="MaquinaEstadosActividad"/>.
    /// </summary>
    public abstract class PresenterRetoBase : MonoBehaviour, IContextoEstadoActividad
    {
        protected const string MENSAJE_SIN_SIGUIENTE = GestorRetroalimentacionReto.SIN_SIGUIENTE_DEFECTO;

        [SerializeField] protected RetoSeleccionConfiguracion _configuracion;
        [SerializeField] protected RetoSeleccionView _vista;

        protected RetoSeleccionModel _modelo;
        protected IProgresoRepository _repositorio;
        protected ServicioProgresoAventura _servicioProgreso;

        private MaquinaEstadosActividad _maquinaEstados;
        private EstadoBienvenida _estadoBienvenida;
        private EstadoSinSeleccion _estadoSinSeleccion;
        private EstadoTarjetaSeleccionada _estadoTarjetaSeleccionada;
        private EstadoIncorrecto _estadoIncorrecto;
        private EstadoCorrecto _estadoCorrecto;
        private bool _retoCompletadoGuardado;

        public RetoSeleccionConfiguracion Configuracion => _configuracion;
        public bool EstaResuelto => _modelo != null && _modelo.Resuelto;

        public event Action OnReintentoMecanica;
        public event Action OnMecanicaActivada;
        public event Action<int> OnRondaCambiada;

        protected void NotificarRondaCambiada(int indiceRonda) => OnRondaCambiada?.Invoke(indiceRonda);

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
                Debug.LogError(EtiquetaLog + ": falta la vista o la configuracion valida de la actividad.", this);
                enabled = false;
                return;
            }

            _vista.Construir(_configuracion);
            int cantidad = _configuracion.Opciones != null ? _configuracion.Opciones.Length : 0;
            _modelo = new RetoSeleccionModel(_configuracion.IndiceCorrecto, cantidad);
            _repositorio = new JsonProgresoRepository();
            _servicioProgreso = new ServicioProgresoAventura(_repositorio, EtiquetaLog);
            InicializarMaquinaEstados();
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
            if (vista != null)
            {
                vista.MostrarProgreso(_configuracion.NumeroEscena, _configuracion.TotalEscenas);
                vista.MostrarPista(false);
                vista.MostrarSenas(false, null);
                if (!PermitirBienvenida || !_configuracion.MostrarBienvenida)
                {
                    vista.MostrarBienvenida(false);
                }

                vista.PermitirRegresar(NavegacionNiveles.HayAnterior());
                // Al volver a una escena ya completada, conservar habilitado el avance.
                // El progreso persistido permite revisar retos anteriores sin rehacerlos.
                _retoCompletadoGuardado = RetoYaCompletado();
                vista.PermitirAvanzar(_retoCompletadoGuardado && NavegacionNiveles.HaySiguiente(_configuracion.SiguienteEscena));
                vista.ActualizarEstadoVisualLectura(RetoSeleccionView.ModoLecturaActivo);
            }

            if (_vista != null)
            {
                _vista.ActualizarEstadoVisualSenas(RetoSeleccionView.ModoSenasActivo);
            }

            IEstadoActividad estadoInicial = PermitirBienvenida && _configuracion.MostrarBienvenida
                ? (IEstadoActividad)_estadoBienvenida
                : _estadoSinSeleccion;
            _maquinaEstados.Iniciar(estadoInicial);

            if (RetoSeleccionView.ModoSenasActivo && _maquinaEstados.EstadoActual != null)
            {
                // La LSEC queda abierta como superposición sin ejecutar AlSalir() del estado inicial
                // (evita cerrar Bienvenida al entrar con ModoSenasActivo).
                ActivarSuperposicionSenas(_maquinaEstados.EstadoActual);
            }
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

        // ----- Delegación al Patrón State -----

        protected virtual void Comenzar()
        {
            if (_vista != null) _vista.DetenerAudio();
            if (_vista != null) _vista.MostrarBienvenida(false);
            OnMecanicaActivada?.Invoke();
            if (_maquinaEstados != null) _maquinaEstados.EstadoActual?.Comenzar();
            if (RetoSeleccionView.ModoLecturaActivo && _vista != null && !_vista.AudioReproduciendose)
            {
                ReproducirEstadoActual();
            }
            if (RetoSeleccionView.ModoSenasActivo) SincronizarSenasConEstadoActual();
        }

        protected void SeleccionarTarjeta(int indice)
        {
            if (_maquinaEstados != null) _maquinaEstados.EstadoActual?.SeleccionarTarjeta(indice);

            if (_modelo == null || _modelo.IndiceSeleccionado != indice || _vista == null) return;

            string nombreOpcion = ObtenerNombreOpcion(indice);

            // En el modo lectura, la opción elegida se dice en voz alta (con respaldo por nombre en AudioSecciones).
            if (RetoSeleccionView.ModoLecturaActivo)
            {
                AudioClip clipOpcion = ObtenerAudioOpcion(indice);
                if (clipOpcion != null) _vista.ReproducirAudio(clipOpcion);
            }

            // En el modo señas, el panel LSEC refleja inmediatamente la opción elegida.
            if (RetoSeleccionView.ModoSenasActivo && !string.IsNullOrWhiteSpace(nombreOpcion))
            {
                NotificarSeccionSenas(
                    null,
                    "Opción elegida",
                    "Elegiste: " + nombreOpcion + ". Pulsa Aceptar para comprobar.");
            }
        }

        protected virtual void Aceptar() => _maquinaEstados?.EstadoActual?.Aceptar();

        protected void IntentarloDeNuevo() => _maquinaEstados?.EstadoActual?.IntentarloDeNuevo();

        protected virtual void Siguiente() => _maquinaEstados?.EstadoActual?.Siguiente();

        protected void AbrirPista() => _maquinaEstados?.EstadoActual?.AbrirPista();

        protected void CerrarPista() => _maquinaEstados?.EstadoActual?.CerrarPista();

        protected virtual void AbrirSenas()
        {
            if (RetoSeleccionView.ModoSenasActivo)
            {
                CerrarSenas();
                return;
            }

            RetoSeleccionView.ModoSenasActivo = true;
            if (_maquinaEstados == null) return;

            IEstadoActividad estadoActual = _maquinaEstados.EstadoActual;
            if (estadoActual == null || estadoActual is EstadoSenas) return;

            ActivarSuperposicionSenas(estadoActual);
        }

        private void ActivarSuperposicionSenas(IEstadoActividad estadoSubyacente)
        {
            if (_maquinaEstados == null || estadoSubyacente == null) return;
            IContextoEstadoActividad contexto = this;
            IEstadoActividad estadoSenas = contexto.CrearEstadoSenas(estadoSubyacente, null);
            _maquinaEstados.SincronizarEstado(estadoSenas);
            estadoSenas.AlEntrar();
        }

        protected virtual void CerrarSenas()
        {
            RetoSeleccionView.ModoSenasActivo = false;
            if (_maquinaEstados == null) return;

            if (_maquinaEstados.EstadoActual is EstadoSenas)
            {
                IEstadoActividad previo = ((EstadoSenas)_maquinaEstados.EstadoActual).EstadoPrevio;
                ((IContextoEstadoActividad)this).RestaurarEstadoTrasSenas(previo);
            }
        }

        protected void Leer()
        {
            RetoSeleccionView.ModoLecturaActivo = !RetoSeleccionView.ModoLecturaActivo;
            if (_vista != null) _vista.ActualizarEstadoVisualLectura(RetoSeleccionView.ModoLecturaActivo);
            if (!RetoSeleccionView.ModoLecturaActivo)
            {
                if (_vista != null) _vista.DetenerAudio();
                return;
            }

            ReproducirEstadoActual();
        }

        protected void ReproducirEstadoActual()
        {
            AudioClip clip = ObtenerClipEstadoActual();
            if (clip != null && _vista != null) _vista.ReproducirAudio(clip);
        }

        protected virtual AudioClip ObtenerClipEstadoActual() => _maquinaEstados?.ObtenerClipLecturaActual();

        protected virtual AudioClip ObtenerAudioAcierto() => _configuracion != null ? _configuracion.AudioFelicitacion : null;
        protected virtual AudioClip ObtenerAudioError(int indice) => _configuracion != null ? _configuracion.ObtenerAudioCorreccion(indice) : null;
        protected virtual void AlFallarRespuesta(int indice) { }
        protected virtual void AlReintentar() { }

        protected void Regresar() => NavegacionNiveles.CargarAnterior();
        protected void IrAlInicio() => NavegacionNiveles.CargarInicio();

        protected void Avanzar()
        {
            if ((_modelo != null && _modelo.Resuelto) || _retoCompletadoGuardado)
            {
                NavegarSiguiente();
            }
        }

        protected void AbrirConfiguracion()
        {
            if (_vista != null) _vista.DetenerAudio();
            if (_vista != null) _vista.MostrarConfiguracion(true);
        }

        private void NavegarSiguiente()
        {
            if (_vista != null) _vista.DetenerAudio();
            if (!NavegacionNiveles.CargarSiguiente(_configuracion.SiguienteEscena))
            {
                if (_vista != null) _vista.MostrarAvisoSinSiguiente(MENSAJE_SIN_SIGUIENTE);
            }
        }

        // ----- Mecánicas interactivas (develop) -----

        /// <summary>
        /// Permite a una mecánica interactiva (lupa, arrastrar a canasta, limpieza, siembra, etc.)
        /// validar y completar el reto pasando por la lógica centralizada de progreso y audio.
        /// </summary>
        public virtual void ResolverPorMecanica(int indiceCorrecto = -1)
        {
            if (_modelo == null || _modelo.Resuelto) return;
            int indice = indiceCorrecto >= 0 ? indiceCorrecto : _configuracion.IndiceCorrecto;
            if (!_modelo.Seleccionar(indice)) return;

            // Asegura que el estado de la máquina esté en "tarjeta seleccionada" para
            // que Aceptar() gestione el resultado como en el flujo normal.
            SincronizarEstadoActividadSilenciosa(_estadoTarjetaSeleccionada);
            Aceptar();
        }

        /// <summary>
        /// Permite a una mecánica interactiva reportar un intento incorrecto usando el
        /// mismo flujo accesible de corrección visual, rostro del guía y voz de retroalimentación.
        /// </summary>
        public virtual void ReportarErrorPorMecanica(int indiceError, string explicacionPersonalizada = null)
        {
            if (_modelo == null || _modelo.Resuelto) return;
            int cantidad = _configuracion != null && _configuracion.Opciones != null ? _configuracion.Opciones.Length : 3;
            int idx = Mathf.Clamp(indiceError, 0, Mathf.Max(0, cantidad - 1));
            if (!_modelo.Seleccionar(idx)) return;

            AlFallarRespuesta(idx);

            string explicacion = !string.IsNullOrWhiteSpace(explicacionPersonalizada)
                ? explicacionPersonalizada
                : _configuracion.ObtenerExplicacion(idx);

            if (_vista != null) _vista.MostrarIncorrecta(idx, explicacion);
            SincronizarEstadoIncorrecto();
            if (RetoSeleccionView.ModoSenasActivo)
            {
                NotificarSeccionSenas("error", "Corrección", explicacion);
            }
            if (RetoSeleccionView.ModoLecturaActivo && _vista != null)
            {
                AudioClip clip = ObtenerAudioError(idx);
                if (clip != null) _vista.ReproducirAudio(clip);
            }
        }

        /// <summary>
        /// Actualiza el panel lateral izquierdo de lengua de señas para una sección específica
        /// (p. ej. "pista", "error", "acierto", "Bienvenida"), usando el video específico
        /// si existe o el video base de la escena como respaldo.
        /// </summary>
        public void NotificarSeccionSenas(string sufijoVideo, string nombreSeccion, string textoSeccion)
        {
            if (_vista == null || !RetoSeleccionView.ModoSenasActivo) return;
            string video = ResolverVideoSeccionSenas(sufijoVideo);
            MostrarOActualizarSenas(video, nombreSeccion, textoSeccion);
        }

        /// <summary>
        /// Reproduce el nombre hablado de una opción cuando el modo lectura está encendido.
        /// </summary>
        public virtual void ReproducirPronunciacionOpcion(int indice)
        {
            if (!RetoSeleccionView.ModoLecturaActivo || _vista == null) return;
            AudioClip clip = ObtenerAudioOpcion(indice);
            if (clip != null) _vista.ReproducirAudio(clip);
        }

        protected virtual AudioClip ObtenerAudioOpcion(int indice)
        {
            if (_configuracion != null && _configuracion.pronunciaciones != null &&
                indice >= 0 && indice < _configuracion.pronunciaciones.Length &&
                _configuracion.pronunciaciones[indice] != null)
            {
                return _configuracion.pronunciaciones[indice];
            }

            string nombre = ObtenerNombreOpcion(indice);
            if (!string.IsNullOrWhiteSpace(nombre))
            {
                string clave = "opt_" + NormalizarClaveAudio(nombre);
                return GuardianesAmazonicos.Views.Mecanicas.LocutorSeccionesJuego.CargarClip(clave);
            }

            return null;
        }

        public string ObtenerNombreOpcion(int indice)
        {
            if (_configuracion == null || _configuracion.Opciones == null ||
                indice < 0 || indice >= _configuracion.Opciones.Length)
            {
                return string.Empty;
            }
            return _configuracion.Opciones[indice] ?? string.Empty;
        }

        private static string NormalizarClaveAudio(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return string.Empty;
            string s = texto.Trim().ToLowerInvariant()
                .Replace("á", "a").Replace("é", "e").Replace("í", "i")
                .Replace("ó", "o").Replace("ú", "u").Replace("ü", "u")
                .Replace("ñ", "n");
            System.Text.StringBuilder sb = new System.Text.StringBuilder(s.Length);
            bool ultimoGuion = false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'))
                {
                    sb.Append(c);
                    ultimoGuion = false;
                }
                else if (!ultimoGuion && sb.Length > 0)
                {
                    sb.Append('_');
                    ultimoGuion = true;
                }
            }
            return sb.ToString().Trim('_');
        }

        protected string ResolverVideoSeccionSenas(string sufijo)
        {
            if (_configuracion == null) return null;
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
            if (_vista == null || _configuracion == null || !RetoSeleccionView.ModoSenasActivo) return;

            if (_vista.BienvenidaVisible)
            {
                MostrarOActualizarSenas(_configuracion.BienvenidaVideoSenas, "Bienvenida", _configuracion.BienvenidaDescripcion);
                return;
            }

            if (_vista.PistaVisible)
            {
                MostrarOActualizarSenas(ResolverVideoSeccionSenas("pista"), "Ayuda / Pista", _configuracion.Pista);
                return;
            }

            if (_vista.EstadoCorrectoVisible || (_modelo != null && _modelo.Resuelto))
            {
                MostrarOActualizarSenas(ResolverVideoSeccionSenas("acierto"), "¡Muy bien!", _configuracion.Felicitacion);
                return;
            }

            if (_vista.RespuestaIncorrectaVisible && _modelo != null)
            {
                string exp = _configuracion.ObtenerExplicacion(_modelo.IndiceSeleccionado);
                MostrarOActualizarSenas(ResolverVideoSeccionSenas("error"), "Corrección", exp);
                return;
            }

            MostrarOActualizarSenas(_configuracion.VideoSenas, "Instrucción", _configuracion.Pregunta);
        }

        private void MostrarOActualizarSenas(string video, string nombreSeccion, string textoSeccion)
        {
            if (_vista.SenasVisibles)
            {
                _vista.ActualizarSenasSeccion(video, nombreSeccion, textoSeccion);
            }
            else
            {
                _vista.MostrarSenas(true, video, nombreSeccion, textoSeccion);
            }
        }

        // ----- Sincronización silenciosa para presenters personalizados -----

        protected void SincronizarEstadoCorrecto() => SincronizarEstadoActividadSilenciosa(_estadoCorrecto);
        protected void SincronizarEstadoIncorrecto() => SincronizarEstadoActividadSilenciosa(_estadoIncorrecto);
        protected void SincronizarEstadoSinSeleccion() => SincronizarEstadoActividadSilenciosa(_estadoSinSeleccion);

        private void SincronizarEstadoActividadSilenciosa(IEstadoActividad estadoNuevo)
        {
            if (_maquinaEstados == null || estadoNuevo == null) return;

            if (_maquinaEstados.EstadoActual is EstadoSenas)
            {
                EstadoSenas senas = _maquinaEstados.EstadoActual as EstadoSenas;
                if (senas != null) senas.EstablecerEstadoPrevio(estadoNuevo);
            }
            else
            {
                _maquinaEstados.SincronizarEstado(estadoNuevo);
            }

            if (RetoSeleccionView.ModoSenasActivo) SincronizarSenasConEstadoActual();
        }

        // ----- Persistencia de Progreso -----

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

        // ----- Implementación de IContextoEstadoActividad -----

        void IContextoEstadoActividad.CambiarEstado(IEstadoActividad nuevoEstado)
        {
            if (_maquinaEstados == null || nuevoEstado == null) return;

            // Mientras hay LSEC abierta, la superposición mantiene el estado real del
            // flujo y solo actualiza el estado previo envolvente.
            if (_maquinaEstados.EstadoActual is EstadoSenas)
            {
                if (nuevoEstado is EstadoSenas)
                {
                    _maquinaEstados.CambiarEstado(nuevoEstado);
                    return;
                }

                EstadoSenas senas = _maquinaEstados.EstadoActual as EstadoSenas;
                IEstadoActividad anterior = senas.EstadoPrevio;
                if (anterior != null && !ReferenceEquals(nuevoEstado, anterior))
                {
                    anterior.AlSalir();
                    // Actualizar el estado previo ANTES de AlEntrar() para que ReproducirLecturaSiActiva()
                    // lea el clip del nuevo estado (pista, acierto o corrección) sincronizado con LSEC.
                    senas.EstablecerEstadoPrevio(nuevoEstado);
                    nuevoEstado.AlEntrar();
                    SincronizarSenasConEstadoActual();
                }
                return;
            }

            _maquinaEstados.CambiarEstado(nuevoEstado);
        }

        void IContextoEstadoActividad.ReproducirLecturaSiActiva()
        {
            if (RetoSeleccionView.ModoLecturaActivo) ReproducirEstadoActual();
        }

        void IContextoEstadoActividad.GuardarProgresoReto() => GuardarProgreso();

        void IContextoEstadoActividad.NotificarFallo(int indice) => AlFallarRespuesta(indice);

        void IContextoEstadoActividad.NotificarReintento()
        {
            AlReintentar();
            OnReintentoMecanica?.Invoke();
        }

        void IContextoEstadoActividad.NavegarSiguiente() => NavegarSiguiente();

        void IContextoEstadoActividad.SincronizarSenasConEstadoActual() => SincronizarSenasConEstadoActual();

        void IContextoEstadoActividad.RestaurarEstadoTrasSenas(IEstadoActividad estadoPrevio)
        {
            RetoSeleccionView.ModoSenasActivo = false;
            if (_maquinaEstados != null)
            {
                IEstadoActividad estadoActual = _maquinaEstados.EstadoActual;
                if (estadoActual is EstadoSenas)
                {
                    estadoActual.AlSalir();
                    _maquinaEstados.SincronizarEstado(estadoPrevio);
                }
            }

            if (estadoPrevio != null && !(estadoPrevio is EstadoBienvenida) &&
                _modelo != null && _modelo.IndiceSeleccionado >= 0 && _vista != null)
            {
                ((IActividadRetoView)_vista).EnfocarTarjeta(_modelo.IndiceSeleccionado);
            }
        }

        AudioClip IContextoEstadoActividad.ObtenerAudioAcierto() => ObtenerAudioAcierto();

        AudioClip IContextoEstadoActividad.ObtenerAudioError(int indice) => ObtenerAudioError(indice);

        IEstadoActividad IContextoEstadoActividad.CrearEstadoPista(IEstadoActividad estadoPrevio) => new EstadoPista(this, estadoPrevio);

        IEstadoActividad IContextoEstadoActividad.CrearEstadoSenas(IEstadoActividad estadoPrevio, string archivoVideo) => new EstadoSenas(this, estadoPrevio, archivoVideo);
    }
}
