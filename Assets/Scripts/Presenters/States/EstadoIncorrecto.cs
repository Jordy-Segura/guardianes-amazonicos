using UnityEngine;

namespace GuardianesAmazonicos.Presenters.States
{
    /// <summary>
    /// Estado de andamiaje DUA no punitivo tras una respuesta incorrecta:
    /// presenta retroalimentación positiva y permite reintentar libremente.
    /// </summary>
    public sealed class EstadoIncorrecto : EstadoActividadBase
    {
        public EstadoIncorrecto(IContextoEstadoActividad contexto) : base(contexto) { }

        public override string Nombre => "Incorrecta";

        public override void AlEntrar()
        {
            int indice = Contexto.Modelo.IndiceSeleccionado;
            string explicacion = Contexto.Configuracion != null
                ? Contexto.Configuracion.ObtenerExplicacion(indice)
                : string.Empty;

            Contexto.Vista.MostrarIncorrecta(indice, explicacion);
            Contexto.ReproducirLecturaSiActiva();
        }

        public override void SeleccionarTarjeta(int indice)
        {
            if (Contexto.Modelo.Seleccionar(indice))
            {
                Contexto.CambiarEstado(Contexto.EstadoTarjetaSeleccionada);
            }
        }

        public override void IntentarloDeNuevo()
        {
            if (Contexto.Modelo.Resuelto) return;

            Contexto.Vista.DetenerAudio();
            Contexto.Modelo.Reintentar();
            Contexto.NotificarReintento();
            Contexto.CambiarEstado(Contexto.EstadoSinSeleccion);
            Contexto.Vista.EnfocarTarjeta(0);
        }

        public override void AbrirPista()
        {
            Contexto.CambiarEstado(Contexto.CrearEstadoPista(this));
        }

        public override void AbrirSenas()
        {
            string video = Contexto.Configuracion != null ? Contexto.Configuracion.VideoSenas : null;
            Contexto.CambiarEstado(Contexto.CrearEstadoSenas(this, video));
        }

        public override AudioClip ObtenerClipLectura()
        {
            AudioClip error = Contexto.ObtenerAudioError(Contexto.Modelo.IndiceSeleccionado);
            return error != null ? error : base.ObtenerClipLectura();
        }
    }
}
