using UnityEngine;

namespace GuardianesAmazonicos.Presenters.States
{
    /// <summary>
    /// Contrato base del Patrón State para los estados de una actividad educativa.
    /// Cada estado encapsula su comportamiento visual, auditivo y sus transiciones válidas.
    /// </summary>
    public interface IEstadoActividad
    {
        string Nombre { get; }
        void AlEntrar();
        void AlSalir();
        void Comenzar();
        void SeleccionarTarjeta(int indice);
        void Aceptar();
        void IntentarloDeNuevo();
        void Siguiente();
        void AbrirPista();
        void CerrarPista();
        void AbrirSenas();
        void CerrarSenas();
        AudioClip ObtenerClipLectura();
    }
}
