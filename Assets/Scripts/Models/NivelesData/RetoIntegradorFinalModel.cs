using System.Collections.Generic;

namespace GuardianesAmazonicos.Models
{
    /// <summary>Regla de selección múltiple para el reto integrador HU-22.</summary>
    public sealed class RetoIntegradorFinalModel
    {
        private readonly HashSet<int> _seleccion = new HashSet<int>();
        private readonly HashSet<int> _respuestasCorrectas = new HashSet<int> { 0, 1 };

        public bool Resuelto { get; private set; }
        public IReadOnlyCollection<int> Seleccion => _seleccion;

        public bool Alternar(int indice)
        {
            if (Resuelto || indice < 0 || indice > 3) return false;
            if (!_seleccion.Add(indice)) _seleccion.Remove(indice);
            return true;
        }

        public bool Confirmar()
        {
            if (Resuelto || _seleccion.Count == 0) return false;
            if (_seleccion.SetEquals(_respuestasCorrectas))
            {
                Resuelto = true;
                return true;
            }
            return false;
        }

        public void Reintentar()
        {
            if (!Resuelto) _seleccion.Clear();
        }
    }
}
