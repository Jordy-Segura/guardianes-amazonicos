using System;
using UnityEngine;

namespace GuardianesAmazonicos.Models
{
    [Serializable]
    public sealed class ProgresoEstudianteData
    {
        public bool bienvenidaSelvaCompletada;
        public bool retoMonoCompletado;
        public bool retoGuacamayoCompletado;
        public bool retoJaguarCompletado;
        public bool retoTortugaCompletado;
        public bool retoPlatanoCompletado;
        public bool aventuraIniciada;
        [SerializeField] private bool _retoMonoCuriosoCompletado;
        [SerializeField] private int _progresoNivel2;
        [SerializeField] private bool _nivel2Completado;

        public int puntoProgresoActual;
        public int totalPuntosProgreso = 12;
        public string fechaInicioUtc;

        public bool RetoMonoCuriosoCompletado
        {
            get => _retoMonoCuriosoCompletado;
            set => _retoMonoCuriosoCompletado = value;
        }

        public int ProgresoNivel2
        {
            get => _progresoNivel2;
            set => _progresoNivel2 = value;
        }

        public bool Nivel2Completado
        {
            get => _nivel2Completado;
            set => _nivel2Completado = value;
        }
    }
}
