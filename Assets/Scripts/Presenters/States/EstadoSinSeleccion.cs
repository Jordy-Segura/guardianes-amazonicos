namespace GuardianesAmazonicos.Presenters.States
{
    /// <summary>
    /// Estado inicial de la pregunta cuando el estudiante aún no ha elegido una tarjeta.
    /// </summary>
    public sealed class EstadoSinSeleccion : EstadoActividadBase
    {
        public EstadoSinSeleccion(IContextoEstadoActividad contexto) : base(contexto) { }

        public override string Nombre => "SinSeleccion";

        public override void AlEntrar()
        {
            Contexto.Vista.MostrarSinSeleccion();
            Contexto.ReproducirLecturaSiActiva();
        }

        public override void SeleccionarTarjeta(int indice)
        {
            if (Contexto.Modelo.Seleccionar(indice))
            {
                Contexto.CambiarEstado(Contexto.EstadoTarjetaSeleccionada);
            }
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
    }
}
