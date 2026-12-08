using GuardianesAmazonicos.Models;
using GuardianesAmazonicos.Views;
using UnityEngine;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Presenters
{
    /// <summary>
    /// Presenter de actividades con reacción directa de sprite en el personaje guía
    /// (HU-03 y HU-08). Reutiliza el flujo base de <see cref="PresenterRetoBase"/>.
    /// </summary>
    public sealed class GuacamayoPresenter : PresenterRetoBase
    {
        [SerializeField] private Image _personajeGuia;
        [SerializeField] private Sprite _personajePreocupado;

        public void Configurar(
            RetoSeleccionConfiguracion configuracion,
            RetoSeleccionView vista,
            Image personajeGuia,
            Sprite personajePreocupado)
        {
            Configurar(configuracion, vista);
            _personajeGuia = personajeGuia;
            _personajePreocupado = personajePreocupado;
        }

        protected override void AlFallarRespuesta(int indice)
        {
            if (_personajeGuia != null && _personajePreocupado != null)
            {
                _personajeGuia.sprite = _personajePreocupado;
            }
        }

        protected override void AlReintentar()
        {
            if (_personajeGuia != null && _configuracion != null && _configuracion.Personaje != null)
            {
                _personajeGuia.sprite = _configuracion.Personaje;
            }
        }
    }
}
