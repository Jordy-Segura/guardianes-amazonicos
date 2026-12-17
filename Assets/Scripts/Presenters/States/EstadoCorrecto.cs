using UnityEngine;

namespace GuardianesAmazonicos.Presenters.States
{
    /// <summary>
    /// Estado de acierto: celebra el logro del estudiante y habilita el avance.
    /// </summary>
    public sealed class EstadoCorrecto : EstadoActividadBase
    {
        public EstadoCorrecto(IContextoEstadoActividad contexto) : base(contexto) { }

        public override string Nombre => "Correcta";

        public override void AlEntrar()
        {
            string felicitacion = Contexto.Configuracion != null &&
                                  !string.IsNullOrWhiteSpace(Contexto.Configuracion.Felicitacion)
                ? Contexto.Configuracion.Felicitacion
                : "¡Lo lograste!";

            Contexto.Vista.MostrarCorrecta(Contexto.Modelo.IndiceSeleccionado, felicitacion);
            Contexto.ReproducirLecturaSiActiva();

            string siguiente = Contexto.Configuracion != null ? Contexto.Configuracion.SiguienteEscena : null;
            Contexto.Vista.PermitirAvanzar(NavegacionNiveles.HaySiguiente(siguiente));
        }

        public override void Siguiente()
        {
            Contexto.NavegarSiguiente();
        }

        public override void AbrirSenas()
        {
            string video = Contexto.Configuracion != null ? Contexto.Configuracion.VideoSenas : null;
            Contexto.CambiarEstado(Contexto.CrearEstadoSenas(this, video));
        }

        public override AudioClip ObtenerClipLectura()
        {
            AudioClip acierto = Contexto.ObtenerAudioAcierto();
            return acierto != null ? acierto : base.ObtenerClipLectura();
        }
    }
}
