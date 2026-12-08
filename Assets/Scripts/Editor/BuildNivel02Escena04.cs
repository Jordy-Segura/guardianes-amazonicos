using System;
using System.Linq;
using GuardianesAmazonicos.Models;
using UnityEditor;
using UnityEngine;

namespace GuardianesAmazonicos.Editor
{
    /// <summary>
    /// Genera la Escena 04 del Nivel 2 (HU-16): reconocer cómo mantener limpio el
    /// río para la Tortuga Sabia. Reutiliza la plantilla base y el patrón data-driven
    /// de la Escena 01 del Nivel 2, con el Mono como personaje guía.
    /// </summary>
    public static class BuildNivel02Escena04
    {
        public const string RutaConfig = "Assets/Scripts/Models/NivelesData/CuidarRioTortugaSabia.asset";
        public const string RutaEscena = "Assets/Scenes/Niveles/Nivel02/Escena04_CuidarRioTortugaSabia.unity";

        private const string FondoNivel2 = "Assets/Art/Backgrounds/Niveles/N2_Cuido_los_animales.png";
        private const string Mono = "Assets/Art/Characters/Mono.png";
        private const string MonoPreocupado = "Assets/Art/Characters/MonoPreocupado.png";
        private const string EscenaTortugaRio = "Assets/Art/Escenas/pregunta_01_06_escena.png";
        private const string HojaAgua = "Assets/Art/Escenas/HU07_Agua_Triptych.png";
        private const string HojaRespuestasAgua = "Assets/Art/Escenas/HU07_Respuestas_2x2.png";
        private const string RespuestaBotarPlasticos = "Assets/Art/Items/Respuestas/respuesta_02_01_a.png";
        private const string Lectura = "Assets/Audio/Voice/Lectura/";

        [MenuItem("Guardianes/Nivel 2/Generar Escena 04 (HU-16 Cuidar el río - Tortuga Sabia)")]
        public static void Generar()
        {
            try
            {
                PlantillaUIBuilder.Preparar();

                RetoSeleccionConfiguracion configuracion = CrearConfiguracion(RutaConfig);
                configuracion.Nivel = 2;
                configuracion.NumeroEscena = 4;
                configuracion.TotalEscenas = 12;
                configuracion.textoProgreso = "4 de 12";
                configuracion.TituloNivel = "Nivel 2 • Cuido los animales";
                configuracion.Pregunta = "La Tortuga Sabia vive junto al río amazónico. ¿Qué acción ayuda a mantener limpio su hogar?";
                configuracion.Opciones = new[]
                {
                    "Botar plásticos",
                    "Cuidar el río y no tirar basura",
                    "Ensuciar el agua"
                };
                configuracion.ImagenesOpciones = new[]
                {
                    PlantillaUIBuilder.S(RespuestaBotarPlasticos),
                    SpriteHoja(HojaAgua, "HU07_Rio"),
                    SpriteHoja(HojaRespuestasAgua, "HU07_Charco")
                };
                configuracion.IndiceCorrecto = 1;
                configuracion.ExplicacionesIncorrectas = new[]
                {
                    "Botar plásticos ensucia el agua y puede lastimar a la Tortuga Sabia. Busca la acción que mantiene el río limpio.",
                    string.Empty,
                    "Ensuciar el agua quita a la Tortuga Sabia un hogar limpio y sano. Busca la acción que cuida el río."
                };
                configuracion.Pista = "Piensa en la acción que deja el agua limpia y segura para la Tortuga Sabia y los animales del río.";
                configuracion.Felicitacion = "¡Correcto! Mantener limpio el río ayuda a los animales";
                configuracion.ImagenEscena = PlantillaUIBuilder.S(EscenaTortugaRio);
                configuracion.MostrarImagenEscena = true;
                configuracion.ElementoEscena = null;
                configuracion.RectElementoEscena = Rect.zero;
                configuracion.Fondo = PlantillaUIBuilder.S(FondoNivel2);
                configuracion.Personaje = PlantillaUIBuilder.S(Mono);
                configuracion.PersonajeIncorrecto = PlantillaUIBuilder.S(MonoPreocupado);
                configuracion.FotogramasCelebracion = BuildAssignedScenes.CargarFotogramasMono();

                // Recursos de accesibilidad pendientes de grabación para HU-16.
                // Se cargan solo si ya existen; así la escena compila y queda lista
                // para enlazarlos al volver a ejecutar este menú.
                configuracion.AudioLectura = CargarOpcional<AudioClip>(Lectura + "lectura_02_04.wav");
                configuracion.AudioPista = CargarOpcional<AudioClip>(Lectura + "pista_02_04.wav");
                configuracion.AudioFelicitacion = CargarOpcional<AudioClip>(Lectura + "acierto_02_04.wav");
                configuracion.AudioCorrecciones = new[]
                {
                    CargarOpcional<AudioClip>(Lectura + "correccion_02_04_plastico.wav"),
                    null,
                    CargarOpcional<AudioClip>(Lectura + "correccion_02_04_ensuciar.wav")
                };
                configuracion.VideoSenas = "senas_nivel_02_pregunta_04.mp4";
                configuracion.MostrarBienvenida = false;
                configuracion.SiguienteEscena = string.Empty;
                configuracion.Fuente = PlantillaUIBuilder.Cargar<TMPro.TMP_FontAsset>(PlantillaUIBuilder.FUENTE);
                EditorUtility.SetDirty(configuracion);
                AssetDatabase.SaveAssets();

                BuildAssignedScenes.CrearEscena(RutaEscena, configuracion);
                BuildAssignedScenes.AgregarEscenasBuild(RutaEscena);
                AssetDatabase.SaveAssets();

                Debug.Log("HU-16: Escena 04 del Nivel 2 generada en " + RutaEscena);
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception excepcion)
            {
                Debug.LogError("HU-16: no se pudo generar la Escena 04 del Nivel 2. " + excepcion);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                throw;
            }
        }

        private static RetoSeleccionConfiguracion CrearConfiguracion(string ruta)
        {
            RetoSeleccionConfiguracion configuracion =
                AssetDatabase.LoadAssetAtPath<RetoSeleccionConfiguracion>(ruta);
            if (configuracion == null)
            {
                configuracion = ScriptableObject.CreateInstance<RetoSeleccionConfiguracion>();
                AssetDatabase.CreateAsset(configuracion, ruta);
            }

            return configuracion;
        }

        /// <summary>Carga un sub-sprite de una hoja importada como Multiple.</summary>
        private static Sprite SpriteHoja(string ruta, string nombre)
        {
            Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(ruta)
                .OfType<Sprite>()
                .FirstOrDefault(candidato => candidato.name == nombre);
            if (sprite == null)
            {
                throw new InvalidOperationException("No se encontró el sprite '" + nombre + "' en " + ruta);
            }

            return sprite;
        }

        private static T CargarOpcional<T>(string ruta) where T : UnityEngine.Object
        {
            return AssetDatabase.LoadAssetAtPath<T>(ruta);
        }
    }
}
