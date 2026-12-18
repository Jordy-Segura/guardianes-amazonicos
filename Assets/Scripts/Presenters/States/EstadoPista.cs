using UnityEngine;

namespace GuardianesAmazonicos.Presenters.States
{
    /// <summary>
    /// Estado modal de Pista/Ayuda: recuerda el estado previo para restaurarlo al cerrar.
    /// </summary>
    public sealed class EstadoPista : EstadoActividadBase
    {
        private readonly IEstadoActividad _estadoPrevio;

        public EstadoPista(IContextoEstadoActividad contexto, IEstadoActividad estadoPrevio)
            : base(contexto)
        {
            _estadoPrevio = estadoPrevio;
        }

        public override string Nombre => "Pista";

        public override void AlEntrar()
        {
            Contexto.Vista.MostrarPista(true);
            Contexto.ReproducirLecturaSiActiva();
        }

        public override void AlSalir()
        {
            Contexto.Vista.DetenerAudio();
            Contexto.Vista.MostrarPista(false);
        }

        public override void CerrarPista()
        {
            Contexto.CambiarEstado(_estadoPrevio);
            Contexto.Vista.EnfocarTarjeta(Contexto.Modelo.IndiceSeleccionado);
        }

        public override void AbrirSenas()
        {
            string video = Contexto.Configuracion != null ? Contexto.Configuracion.VideoSenas : null;
            Contexto.CambiarEstado(Contexto.CrearEstadoSenas(_estadoPrevio, video));
        }

        public override AudioClip ObtenerClipLectura()
        {
            if (Contexto.Configuracion != null && Contexto.Configuracion.AudioPista != null)
            {
                return Contexto.Configuracion.AudioPista;
            }

            return base.ObtenerClipLectura();
        }
    }
}
