using System.Collections.Generic;
using GuardianesAmazonicos.Models;
using UnityEngine;

namespace GuardianesAmazonicos.Views
{
    /// <summary>Vista autocontenida para el reto final de selección múltiple.</summary>
    public sealed class RetoIntegradorFinalView : MonoBehaviour
    {
        private readonly string[] _opciones =
        {
            "Proteger el río", "Cuidar los árboles", "Tirar basura", "Molestar a los animales"
        };
        private readonly HashSet<int> _seleccion = new HashSet<int>();
        private RetoIntegradorFinalModel _modelo;
        private GUIStyle _titulo, _boton, _seleccionado, _mensaje;
        private string _mensajeEstado = "Selecciona todas las acciones que protegen la selva.";
        private bool _resuelto;

        private void Awake() => _modelo = new RetoIntegradorFinalModel();

        private void OnGUI()
        {
            PrepararEstilos();
            const float ancho = 760f;
            float x = (Screen.width - ancho) / 2f;
            GUI.color = new Color(0.82f, 0.95f, 0.84f, 0.98f);
            GUI.Box(new Rect(0f, 0f, Screen.width, Screen.height), GUIContent.none);
            GUI.color = Color.white;
            GUI.Box(new Rect(x - 30f, 70f, ancho + 60f, 560f), GUIContent.none);
            GUI.Label(new Rect(x, 95f, ancho, 50f), "Nivel 2 • Reto integrador final", _titulo);
            GUI.Label(new Rect(x, 155f, ancho, 55f), "¿Qué acciones protegen la selva? Selecciona las correctas.", _mensaje);
            for (int i = 0; i < _opciones.Length; i++)
            {
                Rect area = new Rect(x + (i % 2) * 390f, 240f + (i / 2) * 120f, 350f, 85f);
                GUIStyle estilo = _seleccion.Contains(i) ? _seleccionado : _boton;
                if (GUI.Button(area, (_seleccion.Contains(i) ? "✓ " : "") + _opciones[i], estilo) && !_resuelto)
                {
                    _modelo.Alternar(i);
                    if (!_seleccion.Add(i)) _seleccion.Remove(i);
                }
            }
            if (!_resuelto && GUI.Button(new Rect(x + 170f, 500f, 420f, 65f), "Confirmar respuesta", _boton))
            {
                if (_modelo.Confirmar())
                {
                    _resuelto = true;
                    _mensajeEstado = "¡Muy bien! Protegiste el río y los árboles.";
                    RegistrarProgreso();
                }
                else _mensajeEstado = "Revisa tu selección: elige solo acciones que cuidan la selva.";
            }
            GUI.Label(new Rect(x, 580f, ancho, 40f), _mensajeEstado, _mensaje);
        }

        private void RegistrarProgreso()
        {
            var repositorio = new GuardianesAmazonicos.Persistence.JsonProgresoRepository();
            var progreso = repositorio.Cargar();
            progreso.ObtenerNivel(2).Registrar(11);
            repositorio.Guardar(progreso);
        }

        private void PrepararEstilos()
        {
            if (_titulo != null) return;
            _titulo = new GUIStyle(GUI.skin.label) { fontSize = 30, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            _mensaje = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            _boton = new GUIStyle(GUI.skin.button) { fontSize = 20, wordWrap = true };
            _seleccionado = new GUIStyle(_boton) { normal = _boton.hover, fontStyle = FontStyle.Bold };
        }
    }
}
