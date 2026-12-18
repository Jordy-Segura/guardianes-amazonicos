using System;
using System.Collections;
using GuardianesAmazonicos.Models;
using GuardianesAmazonicos.Views;
using UnityEngine;

namespace GuardianesAmazonicos.Presenters
{
    /// <summary>
    /// Presenter de la Escena 07 del Nivel 2 (HU-17: Relacionar las necesidades vitales
    /// básicas de los animales de la selva). Hereda de <see cref="PresenterRetoBase"/> y
    /// guía al estudiante por las tres necesidades vitales (alimento, agua y lugar seguro)
    /// con explicación visual y apoyo auditivo sincronizado.
    /// </summary>
    public sealed class NecesidadesVitalesPresenter : PresenterRetoBase
    {
        [Serializable]
        public sealed class RondaNecesidad
        {
            [TextArea(2, 4)] public string pregunta;
            [TextArea(2, 4)] public string pista;
            [TextArea(2, 4)] public string explicacionCorrecta;
            public Sprite imagenAnimal;
            public Sprite[] imagenesTarjetas;
            public string[] etiquetasTarjetas;
            [Range(0, 2)] public int indiceCorrecto;
            [TextArea(2, 3)] public string[] explicacionesIncorrectas;
            public AudioClip audioPregunta;
            public AudioClip audioPista;
            public AudioClip audioAcierto;
            public AudioClip[] audioCorrecciones;
            public AudioClip[] audioOpciones;
        }

        [SerializeField] private RondaNecesidad[] _rondas;

        private int _indiceRonda;

        protected override bool PermitirBienvenida => false;
        protected override string EtiquetaLog => nameof(NecesidadesVitalesPresenter);
        public int IndiceRondaActual => _indiceRonda;
        public int TotalRondas => _rondas != null && _rondas.Length > 0 ? _rondas.Length : 1;
        public RondaNecesidad[] ObtenerRondas() => _rondas;

        public void ConfigurarRondas(RondaNecesidad[] rondas)
        {
            _rondas = rondas;
        }

        protected override void Start()
        {
            _indiceRonda = 0;
            AplicarRondaEnConfiguracion(0);
            base.Start();
            SincronizarVistaConRondaActual();
            NotificarRondaCambiada(_indiceRonda);
        }

        protected override void Comenzar()
        {
            _indiceRonda = 0;
            AplicarRondaEnConfiguracion(0);
            SincronizarVistaConRondaActual();
            NotificarRondaCambiada(_indiceRonda);
            base.Comenzar();
        }

        public override void ReportarErrorPorMecanica(int indiceError, string explicacionPersonalizada = null)
        {
            string explicacion = !string.IsNullOrWhiteSpace(explicacionPersonalizada)
                ? explicacionPersonalizada
                : ObtenerExplicacionIncorrectaRonda(indiceError);
            base.ReportarErrorPorMecanica(indiceError, explicacion);
        }

        /// <summary>
        /// Completa las 3 necesidades vitales de una sola vez cuando la mecánica de unir parejas
        /// resuelve Alimento, Agua y Lugar seguro en un mismo tablero interactivo.
        /// </summary>
        public void CompletarTodasLasNecesidades(string felicitacionFinal = null)
        {
            if (_modelo == null || _modelo.Resuelto) return;
            if (_rondas != null && _rondas.Length > 0)
            {
                _indiceRonda = _rondas.Length - 1;
            }

            GuardarProgreso();
            string mensaje = !string.IsNullOrWhiteSpace(felicitacionFinal)
                ? felicitacionFinal
                : "¡Fantástico! Conectaste a cada animal con su alimento, agua limpia y lugar seguro.";

            _configuracion.Felicitacion = mensaje;
            _modelo.Seleccionar(_configuracion.IndiceCorrecto);
            _modelo.Confirmar();
            _vista.ActualizarContenidoRonda(null, null, null, null, "SIGUIENTE RETO");
            _vista.MostrarCorrecta(_configuracion.IndiceCorrecto, mensaje);
            SincronizarEstadoCorrecto();
            if (RetoSeleccionView.ModoLecturaActivo)
            {
                _vista.ReproducirAudio(ObtenerAudioAcierto());
            }
            _vista.PermitirAvanzar(NavegacionNiveles.HaySiguiente(_configuracion.SiguienteEscena));
        }

        protected override void Aceptar()
        {
            if (!_modelo.HaySeleccion || _modelo.Resuelto) return;
            int indice = _modelo.IndiceSeleccionado;

            if (_modelo.Confirmar())
            {
                bool esUltimaRonda = _rondas == null || _indiceRonda >= _rondas.Length - 1;
                if (esUltimaRonda) GuardarProgreso();

                RondaNecesidad actual = RondaActual();
                string felicitacion = actual != null && !string.IsNullOrWhiteSpace(actual.explicacionCorrecta)
                    ? actual.explicacionCorrecta
                    : _configuracion.Felicitacion;

                string textoBoton = esUltimaRonda ? "SIGUIENTE RETO" : "SIGUIENTE NECESIDAD";
                _vista.ActualizarContenidoRonda(null, null, null, null, textoBoton);
                _vista.MostrarCorrecta(indice, felicitacion);

                if (RetoSeleccionView.ModoLecturaActivo)
                {
                    _vista.ReproducirAudio(ObtenerAudioAcierto());
                }

                if (esUltimaRonda)
                {
                    _vista.PermitirAvanzar(NavegacionNiveles.HaySiguiente(_configuracion.SiguienteEscena));
                }
                SincronizarEstadoCorrecto();
                return;
            }

            AlFallarRespuesta(indice);
            string explicacion = ObtenerExplicacionIncorrectaRonda(indice);
            _vista.MostrarIncorrecta(indice, explicacion);
            if (RetoSeleccionView.ModoLecturaActivo)
            {
                _vista.ReproducirAudio(ObtenerAudioError(indice));
            }
            SincronizarEstadoIncorrecto();
        }

        protected override void Siguiente()
        {
            if (_rondas != null && _indiceRonda < _rondas.Length - 1)
            {
                _vista.DetenerAudio();
                _indiceRonda++;
                AplicarRondaEnConfiguracion(_indiceRonda);
                int cantidad = _configuracion.Opciones != null ? _configuracion.Opciones.Length : 3;
                _modelo = new RetoSeleccionModel(_configuracion.IndiceCorrecto, cantidad);
                _vista.MostrarSinSeleccion();
                SincronizarVistaConRondaActual();
                NotificarRondaCambiada(_indiceRonda);
                _vista.EnfocarTarjeta(0);
                if (RetoSeleccionView.ModoLecturaActivo) ReproducirEstadoActual();
                SincronizarEstadoSinSeleccion();
                return;
            }

            base.Siguiente();
        }

        protected override AudioClip ObtenerClipEstadoActual()
        {
            if (_vista.BienvenidaVisible)
            {
                return _configuracion.BienvenidaAudio != null ? _configuracion.BienvenidaAudio : base.ObtenerClipEstadoActual();
            }

            RondaNecesidad actual = RondaActual();
            if (actual != null)
            {
                if (_vista.PistaVisible && actual.audioPista != null) return actual.audioPista;
                if ((_vista.EstadoCorrectoVisible || (_modelo != null && _modelo.Resuelto)) && actual.audioAcierto != null)
                    return actual.audioAcierto;
                if (_vista.RespuestaIncorrectaVisible && _modelo != null)
                    return ObtenerAudioError(_modelo.IndiceSeleccionado) ?? actual.audioPregunta;
                if (actual.audioPregunta != null) return actual.audioPregunta;
            }

            return base.ObtenerClipEstadoActual();
        }

        protected override AudioClip ObtenerAudioAcierto()
        {
            RondaNecesidad actual = RondaActual();
            return actual != null && actual.audioAcierto != null ? actual.audioAcierto : base.ObtenerAudioAcierto();
        }

        protected override AudioClip ObtenerAudioError(int indice)
        {
            RondaNecesidad actual = RondaActual();
            if (actual != null && actual.audioCorrecciones != null && indice >= 0 && indice < actual.audioCorrecciones.Length
                && actual.audioCorrecciones[indice] != null)
            {
                return actual.audioCorrecciones[indice];
            }

            return base.ObtenerAudioError(indice);
        }

        protected override AudioClip ObtenerAudioOpcion(int indice)
        {
            RondaNecesidad actual = RondaActual();
            if (actual != null && actual.audioOpciones != null && indice >= 0 && indice < actual.audioOpciones.Length
                && actual.audioOpciones[indice] != null)
            {
                return actual.audioOpciones[indice];
            }

            return base.ObtenerAudioOpcion(indice);
        }

        private RondaNecesidad RondaActual()
        {
            if (_rondas == null || _indiceRonda < 0 || _indiceRonda >= _rondas.Length) return null;
            return _rondas[_indiceRonda];
        }

        private string ObtenerExplicacionIncorrectaRonda(int indice)
        {
            RondaNecesidad actual = RondaActual();
            if (actual != null && actual.explicacionesIncorrectas != null &&
                indice >= 0 && indice < actual.explicacionesIncorrectas.Length &&
                !string.IsNullOrWhiteSpace(actual.explicacionesIncorrectas[indice]))
            {
                return actual.explicacionesIncorrectas[indice];
            }

            return _configuracion.ObtenerExplicacion(indice);
        }

        private void AplicarRondaEnConfiguracion(int indiceRonda)
        {
            if (_configuracion == null || _rondas == null || indiceRonda < 0 || indiceRonda >= _rondas.Length) return;
            RondaNecesidad ronda = _rondas[indiceRonda];
            if (ronda == null) return;

            _configuracion.IndiceCorrecto = ronda.indiceCorrecto;
            if (!string.IsNullOrWhiteSpace(ronda.pregunta)) _configuracion.Pregunta = ronda.pregunta;
            if (!string.IsNullOrWhiteSpace(ronda.pista)) _configuracion.Pista = ronda.pista;
            if (!string.IsNullOrWhiteSpace(ronda.explicacionCorrecta)) _configuracion.Felicitacion = ronda.explicacionCorrecta;
            if (ronda.explicacionesIncorrectas != null && ronda.explicacionesIncorrectas.Length > 0)
                _configuracion.ExplicacionesIncorrectas = ronda.explicacionesIncorrectas;
            if (ronda.audioPregunta != null) _configuracion.AudioLectura = ronda.audioPregunta;
            if (ronda.audioPista != null) _configuracion.AudioPista = ronda.audioPista;
            if (ronda.audioAcierto != null) _configuracion.AudioFelicitacion = ronda.audioAcierto;
            if (ronda.audioCorrecciones != null && ronda.audioCorrecciones.Length > 0)
                _configuracion.AudioCorrecciones = ronda.audioCorrecciones;
            if (ronda.audioOpciones != null && ronda.audioOpciones.Length > 0)
                _configuracion.pronunciaciones = ronda.audioOpciones;
        }

        private void SincronizarVistaConRondaActual()
        {
            RondaNecesidad ronda = RondaActual();
            if (ronda == null || _vista == null) return;

            bool esUltima = _rondas == null || _indiceRonda >= _rondas.Length - 1;
            _vista.ActualizarContenidoRonda(
                ronda.pregunta,
                ronda.pista,
                ronda.imagenAnimal,
                ronda.imagenesTarjetas,
                esUltima ? "SIGUIENTE RETO" : "SIGUIENTE NECESIDAD",
                ronda.etiquetasTarjetas);
        }
    }
}
