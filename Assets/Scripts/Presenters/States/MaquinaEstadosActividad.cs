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

        public AudioClip ObtenerClipLecturaActual() => EstadoActual?.ObtenerClipLectura();
    }
}
