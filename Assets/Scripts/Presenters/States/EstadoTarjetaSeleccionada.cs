namespace GuardianesAmazonicos.Presenters.States
{
    /// <summary>
    /// Estado en el que el estudiante eligió una tarjeta y puede cambiarla o confirmarla.
    /// </summary>
    public sealed class EstadoTarjetaSeleccionada : EstadoActividadBase
    {
        public EstadoTarjetaSeleccionada(IContextoEstadoActividad contexto) : base(contexto) { }

        public override string Nombre => "TarjetaSeleccionada";

        public override void AlEntrar()
        {
            Contexto.Vista.MostrarSeleccion(Contexto.Modelo.IndiceSeleccionado);
        }

        public override void SeleccionarTarjeta(int indice)
        {
            if (Contexto.Modelo.Seleccionar(indice))
            {
                Contexto.Vista.MostrarSeleccion(indice);
            }
        }

        public override void Aceptar()
        {
            if (!Contexto.Modelo.HaySeleccion || Contexto.Modelo.Resuelto) return;

            int indice = Contexto.Modelo.IndiceSeleccionado;
            if (Contexto.Modelo.Confirmar())
            {
                Contexto.GuardarProgresoReto();
                Contexto.CambiarEstado(Contexto.EstadoCorrecto);
                return;
            }

            Contexto.NotificarFallo(indice);
            Contexto.CambiarEstado(Contexto.EstadoIncorrecto);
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
