using UnityEngine;

namespace GuardianesAmazonicos.Presenters.States
{
    /// <summary>
    /// Estado de bienvenida del nivel antes de iniciar la primera pregunta.
    /// </summary>
    public sealed class EstadoBienvenida : EstadoActividadBase
    {
        public EstadoBienvenida(IContextoEstadoActividad contexto) : base(contexto) { }

        public override string Nombre => "Bienvenida";

        public override void AlEntrar()
        {
            Contexto.Vista.MostrarBienvenida(true);
            Contexto.ReproducirLecturaSiActiva();
        }

        public override void AlSalir()
        {
            Contexto.Vista.DetenerAudio();
            Contexto.Vista.MostrarBienvenida(false);
        }

        public override void Comenzar()
        {
            Contexto.CambiarEstado(Contexto.EstadoSinSeleccion);
        }

        public override void AbrirSenas()
        {
            string video = Contexto.Configuracion != null ? Contexto.Configuracion.BienvenidaVideoSenas : null;
            Contexto.CambiarEstado(Contexto.CrearEstadoSenas(this, video));
        }

        public override AudioClip ObtenerClipLectura()
        {
            if (Contexto.Configuracion != null && Contexto.Configuracion.BienvenidaAudio != null)
            {
                return Contexto.Configuracion.BienvenidaAudio;
            }

            return base.ObtenerClipLectura();
        }
    }
}
