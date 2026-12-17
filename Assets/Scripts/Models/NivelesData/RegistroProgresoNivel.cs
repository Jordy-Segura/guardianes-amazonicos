using System;
using System.Collections.Generic;

namespace GuardianesAmazonicos.Models
{
    /// <summary>Identifica actividades superadas; visitar una escena no equivale a resolverla.</summary>
    [Serializable]
    public sealed class RegistroProgresoNivel
    {
        public int nivel;
        public List<int> escenasCompletadas = new List<int>();
        public bool recompensaRecibida;

        public bool EstaCompletada(int escena)
        {
            return escena >= 1 && escena <= 12 && escenasCompletadas != null && escenasCompletadas.Contains(escena);
        }

        public bool Registrar(int escena)
        {
            if (escena < 1 || escena > 12) throw new ArgumentOutOfRangeException(nameof(escena));
            if (escena == 12 && !RetosSuperados) return false;
            if (escenasCompletadas == null) escenasCompletadas = new List<int>();
            if (EstaCompletada(escena)) return false;
            escenasCompletadas.Add(escena);
            escenasCompletadas.Sort();
            return true;
        }

        public int CantidadCompletada
        {
            get
            {
                int cantidad = 0;
                for (int escena = 1; escena <= 12; escena++)
                    if (EstaCompletada(escena)) cantidad++;
                return cantidad;
            }
        }

        public bool RetosSuperados
        {
            get
            {
                for (int escena = 1; escena < 12; escena++)
                    if (!EstaCompletada(escena)) return false;
                return true;
            }
        }

        public bool RecibirRecompensa()
        {
            if (!RetosSuperados || recompensaRecibida) return false;
            Registrar(12);
            recompensaRecibida = true;
            return true;
        }

        public bool NivelCompletado => RetosSuperados && EstaCompletada(12) && recompensaRecibida;
    }
}
