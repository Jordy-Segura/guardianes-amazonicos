using GuardianesAmazonicos.Models;
using GuardianesAmazonicos.Views;
using UnityEngine;

namespace GuardianesAmazonicos.Presenters
{
    /// <summary>
    /// Presenter de HU-11 (Reconocer Árbol) con clips de respaldo para acierto y error.
    /// Reutiliza el ciclo común de <see cref="PresenterRetoBase"/>.
    /// </summary>
    public sealed class ReconocerArbolPresenter : PresenterRetoBase
    {
        [SerializeField] private AudioClip _audioAcierto;
        [SerializeField] private AudioClip _audioError;

        protected override string EtiquetaLog => "HU-11";

        public void Configurar(
            RetoSeleccionConfiguracion configuracion,
            RetoSeleccionView vista,
            AudioClip audioAcierto,
            AudioClip audioError)
        {
            Configurar(configuracion, vista);
            _audioAcierto = audioAcierto;
            _audioError = audioError;
        }

        protected override AudioClip ObtenerAudioAcierto()
        {
            return _audioAcierto != null ? _audioAcierto : base.ObtenerAudioAcierto();
        }

        protected override AudioClip ObtenerAudioError(int indice)
        {
            return base.ObtenerAudioError(indice) ?? _audioError;
        }
    }
}
