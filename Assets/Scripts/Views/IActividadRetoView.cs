using System;
using GuardianesAmazonicos.Models;
using UnityEngine;

namespace GuardianesAmazonicos.Views
{
    /// <summary>
    /// Contrato de Vista Pasiva (MVP) para las actividades de selección.
    /// Desacopla al Presenter y a los Estados del detalle visual de Unity uGUI.
    /// </summary>
    public interface IActividadRetoView
    {
        event Action OnComenzarSolicitado;
        event Action<int> OnTarjetaSeleccionada;
        event Action OnAceptarSolicitado;
        event Action OnIntentarloDeNuevoSolicitado;
        event Action OnSiguienteSolicitado;
        event Action OnLecturaSolicitada;
        event Action OnAyudaSolicitada;
        event Action OnCerrarPistaSolicitado;
        event Action OnSenasSolicitadas;
        event Action OnCerrarSenasSolicitado;
        event Action OnReproducirSenasSolicitado;
        event Action OnRegresarSolicitado;
        event Action OnAvanzarSolicitado;
        event Action OnInicioSolicitado;
        event Action OnConfiguracionSolicitada;

        bool BienvenidaVisible { get; }
        bool PistaVisible { get; }
        bool SenasVisibles { get; }
        bool RespuestaIncorrectaVisible { get; }
        bool EstadoCorrectoVisible { get; }

        void Construir(RetoSeleccionConfiguracion configuracion);
        void MostrarBienvenida(bool visible);
        void MostrarSinSeleccion();
        void MostrarSeleccion(int indice);
        void MostrarIncorrecta(int indice, string explicacion);
        void MostrarCorrecta(int indice, string felicitacion);
        void MostrarAvisoSinSiguiente(string mensaje);
        void MostrarPista(bool visible);
        void MostrarSenas(bool visible, string archivoVideo, string nombreSeccion = "Instrucción", string textoSeccion = null);
        void AlternarVideo();
        void PermitirAvanzar(bool permitido);
        void PermitirRegresar(bool permitido);
        void MostrarConfiguracion(bool visible);
        void MostrarProgreso(int escenaActual, int totalEscenas);
        void ReproducirAudio(AudioClip clip);
        void DetenerAudio();
        void ActualizarEstadoVisualLectura(bool activo);
        void EnfocarTarjeta(int indice);
    }
}
