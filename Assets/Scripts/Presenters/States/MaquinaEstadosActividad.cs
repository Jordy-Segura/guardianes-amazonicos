using UnityEngine;

namespace GuardianesAmazonicos.Presenters.States
{
    /// <summary>
    /// Máquina de estados del Patrón State que gobierna el ciclo de vida de una actividad.
    /// </summary>
    public sealed class MaquinaEstadosActividad
    {
        public IEstadoActividad EstadoActual { get; private set; }

        public void Iniciar(IEstadoActividad estadoInicial)
        {
            EstadoActual = estadoInicial;
            EstadoActual?.AlEntrar();
        }

        public void CambiarEstado(IEstadoActividad nuevoEstado)
        {
            if (nuevoEstado == null || ReferenceEquals(EstadoActual, nuevoEstado))
            {
                return;
            }

            EstadoActual?.AlSalir();
            EstadoActual = nuevoEstado;
            EstadoActual.AlEntrar();
        }

        /// <summary>
        /// Reemplaza el estado actual sin ejecutar sus efectos (usado por presenters
        /// personalizados que ya mostraron su propia interfaz).
        /// </summary>
        public void SincronizarEstado(IEstadoActividad estado)
        {
            if (estado != null) EstadoActual = estado;
        }

        public AudioClip ObtenerClipLecturaActual() => EstadoActual?.ObtenerClipLectura();
    }
}
