using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views
{
    /// <summary>
    /// Componente reutilizable para gestionar las tarjetas de opciones de las actividades
    /// interactivas de los niveles 1 y 2: selección, resaltado visual, estados de acierto/error,
    /// actualización dinámica de imágenes/etiquetas y accesibilidad por foco.
    /// </summary>
    public static class GestorTarjetasReto
    {
        public static UnityAction[] RegistrarSeleccion(
            RetoSeleccionView.TarjetaRespuestaVista[] tarjetas,
            Action<int> alSeleccionar)
        {
            int cantidad = tarjetas != null ? tarjetas.Length : 0;
            if (cantidad == 0) return null;

            UnityAction[] acciones = new UnityAction[cantidad];
            for (int i = 0; i < cantidad; i++)
            {
                int indice = i;
                acciones[i] = () => alSeleccionar?.Invoke(indice);
                ControladorAudioReto.Escuchar(tarjetas[i]?.boton, acciones[i]);
            }

            return acciones;
        }

        public static void DesregistrarSeleccion(
            RetoSeleccionView.TarjetaRespuestaVista[] tarjetas,
            UnityAction[] acciones)
        {
            if (tarjetas == null || acciones == null) return;
            for (int i = 0; i < tarjetas.Length && i < acciones.Length; i++)
            {
                ControladorAudioReto.Olvidar(tarjetas[i]?.boton, acciones[i]);
            }
        }

        public static void PrepararEstados(
            RetoSeleccionView.TarjetaRespuestaVista[] tarjetas,
            int indiceSeleccion,
            int indiceIncorrecta,
            int indiceCorrecta,
            bool interactuables)
        {
            if (tarjetas == null) return;
            for (int i = 0; i < tarjetas.Length; i++)
            {
                RetoSeleccionView.TarjetaRespuestaVista tarjeta = tarjetas[i];
                if (tarjeta == null) continue;

                ControladorAudioReto.Activar(tarjeta.brilloSeleccion, i == indiceSeleccion);
                ControladorAudioReto.Activar(tarjeta.bordeIncorrecto, i == indiceIncorrecta);
                ControladorAudioReto.Activar(tarjeta.bordeCorrecto, i == indiceCorrecta);
                if (tarjeta.boton != null) tarjeta.boton.interactable = interactuables;
            }
        }

        public static void ActualizarContenido(
            RetoSeleccionView.TarjetaRespuestaVista[] tarjetas,
            Sprite[] imagenes,
            string[] etiquetas)
        {
            if (tarjetas == null) return;
            for (int i = 0; i < tarjetas.Length; i++)
            {
                RetoSeleccionView.TarjetaRespuestaVista tarjeta = tarjetas[i];
                if (tarjeta == null) continue;

                if (imagenes != null && i < imagenes.Length && tarjeta.ilustracion != null && imagenes[i] != null)
                {
                    tarjeta.ilustracion.sprite = imagenes[i];
                }

                if (etiquetas != null && i < etiquetas.Length && tarjeta.nombre != null && !string.IsNullOrWhiteSpace(etiquetas[i]))
                {
                    tarjeta.nombre.text = etiquetas[i];
                    tarjeta.nombre.gameObject.SetActive(true);
                }
            }
        }

        public static Button ObtenerBoton(RetoSeleccionView.TarjetaRespuestaVista[] tarjetas, int indice)
        {
            if (tarjetas == null || indice < 0 || indice >= tarjetas.Length || tarjetas[indice] == null)
            {
                return null;
            }

            return tarjetas[indice].boton;
        }
    }
}
