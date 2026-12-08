using System;
using GuardianesAmazonicos.Models;
using UnityEditor;
using UnityEngine;

namespace GuardianesAmazonicos.Editor
{
    /// <summary>
    /// Genera la Escena 09 del Nivel 2 (HU-20): reconocer la conducta respetuosa
    /// hacia los animales silvestres (observarlos sin molestarlos) frente a darles
    /// comida humana o perseguirlos. Reutiliza la plantilla base y el patrón
    /// data-driven de la Escena 04, con el Mono como personaje guía.
    /// </summary>
    public static class BuildNivel02Escena09
    {
        public const string RutaConfig = "Assets/Scripts/Models/NivelesData/RespetarAnimalesSilvestres.asset";
        public const string RutaEscena = "Assets/Scenes/Niveles/Nivel02/Escena09_RespetarAnimalesSilvestres.unity";

        private const string FondoNivel2 = "Assets/Art/Backgrounds/Niveles/N2_Cuido_los_animales.png";
        private const string Mono = "Assets/Art/Characters/Mono.png";
        private const string MonoPreocupado = "Assets/Art/Characters/MonoPreocupado.png";

        // Arte provisional mientras no exista el arte dedicado de HU-20.
        // Muestra animales silvestres en la selva; las tarjetas reutilizan
        // comida, animales tranquilos y el mono asustado como apoyo visual.
        private const string EscenaAnimalesSilvestres = "Assets/Art/Escenas/pregunta_01_10_escena.png";
        private const string AnimalesTranquilos = "Assets/Art/Escenas/pregunta_01_05_escena.png";
        private const string ComidaHumana = "Assets/Art/Items/Respuestas/respuesta_01_06_b.png";

        private const string Lectura = "Assets/Audio/Voice/Lectura/";

        [MenuItem("Guardianes/Nivel 2/Generar Escena 09 (HU-20 Respetar animales silvestres)")]
        public static void Generar()
        {
            try
            {
                PlantillaUIBuilder.Preparar();

                RetoSeleccionConfiguracion configuracion = CrearConfiguracion(RutaConfig);
                configuracion.Nivel = 2;
                configuracion.NumeroEscena = 9;
                configuracion.TotalEscenas = 12;
                configuracion.textoProgreso = "9 de 12";
                configuracion.TituloNivel = "Nivel 2 • Cuido los animales";
                configuracion.Pregunta = "Unos visitantes caminan por la selva y encuentran animales silvestres. ¿Cuál es la conducta respetuosa hacia ellos?";
                configuracion.Opciones = new[]
                {
                    "Darles comida humana",
                    "Observarlos sin molestarlos",
                    "Perseguirlos"
                };
                configuracion.ImagenesOpciones = new[]
                {
                    PlantillaUIBuilder.S(ComidaHumana),
                    PlantillaUIBuilder.S(AnimalesTranquilos),
                    PlantillaUIBuilder.S(MonoPreocupado)
                };
                configuracion.IndiceCorrecto = 1;
                configuracion.ExplicacionesIncorrectas = new[]
                {
                    "La comida humana puede enfermar a los animales silvestres. Ellos encuentran su propio alimento en la selva.",
                    string.Empty,
                    "Perseguir a los animales los asusta y puede ponerlos en peligro. Es mejor observarlos de lejos, sin molestarlos."
                };
                configuracion.Pista = "Los animales silvestres necesitan vivir libres y encontrar su propio alimento. Míralos de lejos, sin tocarlos, alimentarlos ni perseguirlos.";
                configuracion.Felicitacion = "¡Correcto! Observar a los animales sin molestarlos demuestra respeto por la vida silvestre";
                configuracion.ImagenEscena = PlantillaUIBuilder.S(EscenaAnimalesSilvestres);
                configuracion.MostrarImagenEscena = true;
                configuracion.ElementoEscena = null;
                configuracion.RectElementoEscena = Rect.zero;
                configuracion.Fondo = PlantillaUIBuilder.S(FondoNivel2);
                configuracion.Personaje = PlantillaUIBuilder.S(Mono);
                configuracion.PersonajeIncorrecto = PlantillaUIBuilder.S(MonoPreocupado);
                configuracion.FotogramasCelebracion = BuildAssignedScenes.CargarFotogramasMono();

                // Recursos de accesibilidad de HU-20. Se cargan solo si ya existen;
                // así la escena compila y queda lista para enlazarlos al volver a
                // ejecutar este menú después de grabar las locuciones.
                configuracion.AudioLectura = CargarOpcional<AudioClip>(Lectura + "lectura_02_08.wav");
                configuracion.AudioPista = CargarOpcional<AudioClip>(Lectura + "pista_02_08.wav");
                configuracion.AudioFelicitacion = CargarOpcional<AudioClip>(Lectura + "acierto_02_08.wav");
                configuracion.AudioCorrecciones = new[]
                {
                    CargarOpcional<AudioClip>(Lectura + "correccion_02_08_comida.wav"),
                    null,
                    CargarOpcional<AudioClip>(Lectura + "correccion_02_08_perseguir.wav")
                };
                configuracion.VideoSenas = "senas_nivel_02_pregunta_09.mp4";
                configuracion.MostrarBienvenida = false;
                configuracion.SiguienteEscena = string.Empty;
                configuracion.Fuente = PlantillaUIBuilder.Cargar<TMPro.TMP_FontAsset>(PlantillaUIBuilder.FUENTE);
                EditorUtility.SetDirty(configuracion);
                AssetDatabase.SaveAssets();

                BuildAssignedScenes.CrearEscena(RutaEscena, configuracion);
                BuildAssignedScenes.AgregarEscenasBuild(RutaEscena);
                AssetDatabase.SaveAssets();

                Debug.Log("HU-20: Escena 09 del Nivel 2 generada en " + RutaEscena);
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception excepcion)
            {
                Debug.LogError("HU-20: no se pudo generar la Escena 09 del Nivel 2. " + excepcion);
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

        private static T CargarOpcional<T>(string ruta) where T : UnityEngine.Object
        {
            return AssetDatabase.LoadAssetAtPath<T>(ruta);
        }
    }
}
