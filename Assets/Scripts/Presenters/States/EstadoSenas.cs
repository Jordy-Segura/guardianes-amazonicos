using UnityEngine;

namespace GuardianesAmazonicos.Presenters.States
{
    /// <summary>
    /// Estado modal de Lengua de Señas (LSEC): recuerda el estado previo para restaurarlo al cerrar.
    /// </summary>
    public sealed class EstadoSenas : EstadoActividadBase
    {
        private readonly IEstadoActividad _estadoPrevio;
        private readonly string _archivoVideo;

        public EstadoSenas(IContextoEstadoActividad contexto, IEstadoActividad estadoPrevio, string archivoVideo)
            : base(contexto)
        {
            _estadoPrevio = estadoPrevio;
            _archivoVideo = archivoVideo;
        }

        public override string Nombre => "Senas";

        public override void AlEntrar()
        {
            Contexto.Vista.DetenerAudio();
            Contexto.Vista.MostrarSenas(true, _archivoVideo);
        }

        public override void AlSalir()
        {
            Contexto.Vista.MostrarSenas(false, null);
        }

        public override void CerrarSenas()
        {
            Contexto.CambiarEstado(_estadoPrevio);
            if (!(_estadoPrevio is EstadoBienvenida))
            {
                Contexto.Vista.EnfocarTarjeta(Contexto.Modelo.IndiceSeleccionado);
            }
        }

        public override AudioClip ObtenerClipLectura()
        {
            return _estadoPrevio != null ? _estadoPrevio.ObtenerClipLectura() : base.ObtenerClipLectura();
        }
    }
}
