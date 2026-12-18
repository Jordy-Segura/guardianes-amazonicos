using UnityEngine;

namespace GuardianesAmazonicos.Presenters.States
{
    /// <summary>
    /// Clase base abstracta para los estados de la actividad.
    /// Evita duplicar implementaciones vacías en los estados que no responden a todas las acciones.
    /// </summary>
    public abstract class EstadoActividadBase : IEstadoActividad
    {
        protected readonly IContextoEstadoActividad Contexto;

        protected EstadoActividadBase(IContextoEstadoActividad contexto)
        {
            Contexto = contexto;
        }

        public abstract string Nombre { get; }

        public virtual void AlEntrar() { }
        public virtual void AlSalir() { }
        public virtual void Comenzar() { }
        public virtual void SeleccionarTarjeta(int indice) { }
        public virtual void Aceptar() { }
        public virtual void IntentarloDeNuevo() { }
        public virtual void Siguiente() { }
        public virtual void AbrirPista() { }
        public virtual void CerrarPista() { }
        public virtual void AbrirSenas() { }
        public virtual void CerrarSenas() { }

        public virtual AudioClip ObtenerClipLectura()
        {
            return Contexto.Configuracion != null ? Contexto.Configuracion.AudioLectura : null;
        }
    }
}
