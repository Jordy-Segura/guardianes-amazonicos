using System.Collections;
using GuardianesAmazonicos.Views;
using UnityEngine;

namespace GuardianesAmazonicos.Presenters
{
    /// <summary>
    /// Presenter de la Escena 10 del Nivel 2 (HU-21: Identificar acciones que protegen
    /// el hábitat de los animales amazónicos). Al seleccionar «Sembrar árboles», reproduce
    /// la animación de crecimiento de árboles antes de mostrar la celebración.
    /// </summary>
    public sealed class ProtegerHabitatArbolesPresenter : PresenterRetoBase
    {
        private const float ESPERA_ANIMACION_ARBOLES = 1.45f;

        [SerializeField] private Sprite _spriteArbolCreciente;

        private AnimacionCrecimientoArboles _animacionArboles;
        private Coroutine _secuenciaAcierto;

        protected override string EtiquetaLog => nameof(ProtegerHabitatArbolesPresenter);

        public void ConfigurarSpriteArbol(Sprite spriteArbol)
        {
            _spriteArbolCreciente = spriteArbol;
        }

        protected override void Awake()
        {
            base.Awake();
            _animacionArboles = GetComponent<AnimacionCrecimientoArboles>();
            if (_animacionArboles == null) _animacionArboles = gameObject.AddComponent<AnimacionCrecimientoArboles>();
            if (_spriteArbolCreciente != null) _animacionArboles.ConfigurarSprite(_spriteArbolCreciente);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (_secuenciaAcierto != null)
            {
                StopCoroutine(_secuenciaAcierto);
                _secuenciaAcierto = null;
            }
        }

        protected override void Aceptar()
        {
            if (!_modelo.HaySeleccion || _modelo.Resuelto) return;
            int indice = _modelo.IndiceSeleccionado;

            if (_modelo.Confirmar())
            {
                GuardarProgreso();
                string felicitacion = !string.IsNullOrWhiteSpace(_configuracion.Felicitacion)
                    ? _configuracion.Felicitacion
                    : "¡Maravilloso! Sembrar árboles hace crecer la selva y protege a los animales.";

                if (_animacionArboles != null)
                {
                    _animacionArboles.Reproducir(_vista.ObtenerMarcoEscena());
                }

                if (RetoSeleccionView.ModoLecturaActivo)
                {
                    _vista.ReproducirAudio(ObtenerAudioAcierto());
                }

                _vista.PermitirAvanzar(NavegacionNiveles.HaySiguiente(_configuracion.SiguienteEscena));

                if (!Application.isPlaying)
                {
                    _vista.MostrarCorrecta(indice, felicitacion);
                    return;
                }

                if (_secuenciaAcierto != null) StopCoroutine(_secuenciaAcierto);
                _secuenciaAcierto = StartCoroutine(MostrarCelebracionTrasCrecimiento(indice, felicitacion));
                return;
            }

            AlFallarRespuesta(indice);
            _vista.MostrarIncorrecta(indice, _configuracion.ObtenerExplicacion(indice));
            if (RetoSeleccionView.ModoLecturaActivo)
            {
                _vista.ReproducirAudio(ObtenerAudioError(indice));
            }
        }

        private IEnumerator MostrarCelebracionTrasCrecimiento(int indice, string felicitacion)
        {
            float espera = PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.35f : ESPERA_ANIMACION_ARBOLES;
            yield return new WaitForSecondsRealtime(espera);
            _vista.MostrarCorrecta(indice, felicitacion);
            _secuenciaAcierto = null;
        }
    }
}
