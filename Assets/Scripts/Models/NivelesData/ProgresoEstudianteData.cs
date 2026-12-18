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
        [SerializeField] private bool _nivel1Completado;
        [SerializeField] private bool _retoMonoCuriosoCompletado;
        [SerializeField] private int _progresoNivel2;
        [SerializeField] private bool _nivel2Completado;

        public int puntoProgresoActual;
        public int totalPuntosProgreso = 12;
        public string fechaInicioUtc;

        public RegistroProgresoNivel nivel1 = new RegistroProgresoNivel { nivel = 1 };
        public RegistroProgresoNivel nivel2 = new RegistroProgresoNivel { nivel = 2 };

        public RegistroProgresoNivel ObtenerNivel(int numero)
        {
            if (numero != 1 && numero != 2) throw new ArgumentOutOfRangeException(nameof(numero));
            if (nivel1 == null) nivel1 = new RegistroProgresoNivel { nivel = 1 };
            if (nivel2 == null) nivel2 = new RegistroProgresoNivel { nivel = 2 };
            // Las banderas antiguas son evidencia; el máximo de escena visitada no lo es.
            if (bienvenidaSelvaCompletada) nivel1.Registrar(1);
            if (retoMonoCompletado) nivel1.Registrar(2);
            if (retoGuacamayoCompletado) nivel1.Registrar(3);
            if (retoJaguarCompletado) nivel1.Registrar(5);
            if (retoTortugaCompletado) nivel1.Registrar(6);
            if (retoPlatanoCompletado) nivel1.Registrar(9);
            if (_retoMonoCuriosoCompletado) nivel2.Registrar(1);
            return numero == 1 ? nivel1 : nivel2;
        }

        public bool Nivel1Completado
        {
            get => _nivel1Completado;
            set => _nivel1Completado = value;
        }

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
