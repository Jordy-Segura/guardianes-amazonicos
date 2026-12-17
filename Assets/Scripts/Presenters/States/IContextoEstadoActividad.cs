using GuardianesAmazonicos.Models;
using GuardianesAmazonicos.Views;
using UnityEngine;

namespace GuardianesAmazonicos.Presenters.States
{
    /// <summary>
    /// Contexto expuesto por el Presenter hacia los estados concretos de la máquina de estados.
    /// </summary>
    public interface IContextoEstadoActividad
    {
        IActividadRetoView Vista { get; }
        RetoSeleccionModel Modelo { get; }
        RetoSeleccionConfiguracion Configuracion { get; }
        bool ModoLecturaActivo { get; }

        IEstadoActividad EstadoSinSeleccion { get; }
        IEstadoActividad EstadoTarjetaSeleccionada { get; }
        IEstadoActividad EstadoIncorrecto { get; }
        IEstadoActividad EstadoCorrecto { get; }

        void CambiarEstado(IEstadoActividad nuevoEstado);
        void ReproducirLecturaSiActiva();
        void GuardarProgresoReto();
        void NotificarFallo(int indice);
        void NotificarReintento();
        void NavegarSiguiente();
        void SincronizarSenasConEstadoActual();
        void RestaurarEstadoTrasSenas(IEstadoActividad estadoPrevio);
        AudioClip ObtenerAudioAcierto();
        AudioClip ObtenerAudioError(int indice);
        IEstadoActividad CrearEstadoPista(IEstadoActividad estadoPrevio);
        IEstadoActividad CrearEstadoSenas(IEstadoActividad estadoPrevio, string archivoVideo);
    }
}
