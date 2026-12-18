using UnityEngine;

namespace GuardianesAmazonicos.Presenters.States
{
    /// <summary>
    /// Estado "Lengua de Señas" como superposición: mantiene el panel LSEC abierto
    /// (acorde a <c>RetoSeleccionView.ModoSenasActivo</c>) y reenvía las acciones
    /// al estado pedagógico previo, sin bloquear el juego.
    /// </summary>
    public sealed class EstadoSenas : EstadoActividadBase
    {
        private IEstadoActividad _estadoPrevio;

        public EstadoSenas(IContextoEstadoActividad contexto, IEstadoActividad estadoPrevio, string archivoVideo)
            : base(contexto)
        {
            _estadoPrevio = estadoPrevio;
        }

        public IEstadoActividad EstadoPrevio => _estadoPrevio;

        public void EstablecerEstadoPrevio(IEstadoActividad nuevoEstado)
        {
            if (nuevoEstado != null) _estadoPrevio = nuevoEstado;
        }

        public override string Nombre => "Senas";

        public override void AlEntrar()
        {
            Contexto.SincronizarSenasConEstadoActual();
        }

        public override void AlSalir()
        {
            Contexto.Vista.MostrarSenas(false, null);
        }

        public override void CerrarSenas()
        {
            Contexto.RestaurarEstadoTrasSenas(_estadoPrevio);
            if (!(_estadoPrevio is EstadoBienvenida) && Contexto.Modelo != null && Contexto.Modelo.IndiceSeleccionado >= 0)
            {
                Contexto.Vista.EnfocarTarjeta(Contexto.Modelo.IndiceSeleccionado);
            }
        }

        // Reenvía las acciones al estado previo (el panel LSEC no bloquea el juego).
        public override void Comenzar() => _estadoPrevio?.Comenzar();
        public override void SeleccionarTarjeta(int indice) => _estadoPrevio?.SeleccionarTarjeta(indice);
        public override void Aceptar() => _estadoPrevio?.Aceptar();
        public override void IntentarloDeNuevo() => _estadoPrevio?.IntentarloDeNuevo();
        public override void Siguiente() => _estadoPrevio?.Siguiente();
        public override void AbrirPista() => _estadoPrevio?.AbrirPista();
        public override void CerrarPista() => _estadoPrevio?.CerrarPista();

        public override AudioClip ObtenerClipLectura()
        {
            return _estadoPrevio != null ? _estadoPrevio.ObtenerClipLectura() : base.ObtenerClipLectura();
        }
    }
}
