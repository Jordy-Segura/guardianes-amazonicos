using System;
using System.IO;
using GuardianesAmazonicos.Models;
using UnityEngine;

namespace GuardianesAmazonicos.Persistence
{
    /// <summary>
    /// Servicio centralizado de progreso para los niveles 1 y 2. Unifica la carga,
    /// validación y guardado seguro de avances sobre <see cref="IProgresoRepository"/>
    /// para evitar duplicar lógica de persistencia entre presenters.
    /// </summary>
    public sealed class ServicioProgresoAventura
    {
        private readonly IProgresoRepository _repositorio;
        private readonly string _etiquetaLog;

        public ServicioProgresoAventura(IProgresoRepository repositorio = null, string etiquetaLog = nameof(ServicioProgresoAventura))
        {
            _repositorio = repositorio ?? new JsonProgresoRepository();
            _etiquetaLog = string.IsNullOrWhiteSpace(etiquetaLog) ? nameof(ServicioProgresoAventura) : etiquetaLog;
        }

        public ProgresoEstudianteData CargarSeguro()
        {
            try
            {
                return _repositorio.Cargar() ?? new ProgresoEstudianteData();
            }
            catch (Exception ex) when (EsErrorPersistencia(ex))
            {
                return new ProgresoEstudianteData();
            }
        }

        public bool GuardarSeguro(ProgresoEstudianteData progreso, UnityEngine.Object contexto = null)
        {
            if (progreso == null) return false;
            try
            {
                _repositorio.Guardar(progreso);
                return true;
            }
            catch (Exception ex) when (EsErrorPersistencia(ex))
            {
                Debug.LogError(_etiquetaLog + ": no se pudo guardar el progreso. " + ex.Message, contexto);
                return false;
            }
        }

        public bool EstaActividadCompletada(int nivel, int numeroEscena)
        {
            ProgresoEstudianteData progreso = CargarSeguro();
            return progreso.ObtenerNivel(nivel).EstaCompletada(numeroEscena);
        }

        public bool RegistrarActividadCompletada(
            int nivel,
            int numeroEscena,
            int totalEscenas,
            Action<ProgresoEstudianteData> ajustesAdicionales = null,
            UnityEngine.Object contexto = null)
        {
            ProgresoEstudianteData progreso = CargarSeguro();
            progreso.ObtenerNivel(nivel).Registrar(numeroEscena);

            if (nivel == 1)
            {
                if (numeroEscena == 2) progreso.retoMonoCompletado = true;
                else if (numeroEscena == 3) progreso.retoGuacamayoCompletado = true;
                else if (numeroEscena == 5) progreso.retoJaguarCompletado = true;
                else if (numeroEscena == 6) progreso.retoTortugaCompletado = true;
                else if (numeroEscena == 9) progreso.retoPlatanoCompletado = true;

                progreso.aventuraIniciada = true;
                progreso.puntoProgresoActual = Math.Max(progreso.puntoProgresoActual, numeroEscena);
                progreso.totalPuntosProgreso = Math.Max(progreso.totalPuntosProgreso, totalEscenas);
            }
            else if (nivel == 2)
            {
                if (numeroEscena == 1) progreso.RetoMonoCuriosoCompletado = true;
                progreso.ProgresoNivel2 = Math.Max(progreso.ProgresoNivel2, numeroEscena);
            }

            ajustesAdicionales?.Invoke(progreso);
            return GuardarSeguro(progreso, contexto);
        }

        public bool RegistrarRecompensaNivel1(int numeroEscenaRecompensa = 12, UnityEngine.Object contexto = null)
        {
            ProgresoEstudianteData progreso = CargarSeguro();
            progreso.aventuraIniciada = true;
            progreso.puntoProgresoActual = Math.Max(progreso.puntoProgresoActual, numeroEscenaRecompensa);
            progreso.Nivel1Completado = true;
            progreso.ObtenerNivel(1).Registrar(numeroEscenaRecompensa);
            return GuardarSeguro(progreso, contexto);
        }

        public bool RegistrarRecompensaNivel2(int numeroEscenaRecompensa, UnityEngine.Object contexto = null)
        {
            ProgresoEstudianteData progreso = CargarSeguro();
            progreso.ProgresoNivel2 = Math.Max(progreso.ProgresoNivel2, numeroEscenaRecompensa);
            progreso.Nivel2Completado = true;
            return GuardarSeguro(progreso, contexto);
        }

        private static bool EsErrorPersistencia(Exception ex)
        {
            return ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException;
        }
    }
}
