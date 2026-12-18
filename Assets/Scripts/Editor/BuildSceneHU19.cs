using GuardianesAmazonicos.Models;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace GuardianesAmazonicos.Editor
{
    /// <summary>
    /// Genera la actividad HU-19 (Nivel 2 - Escena 7): descubrir al jaguar a partir
    /// de pistas descriptivas. El Guacamayo narra y el estudiante elige entre tres
    /// animales; no se muestra una ilustración que revele la respuesta.
    /// </summary>
    public static class BuildSceneHU19
    {
        public const string NombreEscena = "Escena07_HU19_AnimalEscondido";
        public const string ConfigAnimalEscondidoPath =
            "Assets/Scripts/Models/NivelesData/RetoAnimalEscondido.asset";
        public const string EscenaAnimalEscondidoPath =
            "Assets/Scenes/Niveles/Nivel02/" + NombreEscena + ".unity";

        private const string FondoNivel2 = "Assets/Art/Backgrounds/Niveles/N2_Cuido_los_animales.png";
        private const string Guacamayo = "Assets/Art/Characters/Guacamayo.png";
        private const string Jaguar = "Assets/Art/Characters/Jaguar.png";
        private const string Tortuga = "Assets/Art/Characters/Tortuga.png";
        private const string ExploradorPreocupado = "Assets/Art/Characters/ExploradorPreocupado.png";

        [MenuItem("Guardianes/Sahid/Generar Escena 07 (HU-19 Animal escondido)")]
        public static void Generar()
        {
            BuildAssignedScenes.PrepararRecursos();
            PlantillaUIBuilder.ImportarComoSprite(Jaguar);
            PlantillaUIBuilder.ImportarComoSprite(Tortuga);
            PlantillaUIBuilder.ImportarComoSprite(Guacamayo);

            RetoSeleccionConfiguracion configuracion =
                AssetDatabase.LoadAssetAtPath<RetoSeleccionConfiguracion>(ConfigAnimalEscondidoPath);
            if (configuracion == null)
            {
                configuracion = ScriptableObject.CreateInstance<RetoSeleccionConfiguracion>();
                AssetDatabase.CreateAsset(configuracion, ConfigAnimalEscondidoPath);
            }

            configuracion.Nivel = 2;
            configuracion.NumeroEscena = 7;
            configuracion.TotalEscenas = 10;
            configuracion.TituloNivel = "Nivel 2 \u2022 Cuido los animales";
            configuracion.Pregunta =
                "Tiene manchas en su cuerpo, camina por la selva y necesita un bosque para vivir.\n" +
                "\u00BFDe qu\u00E9 animal hablamos?";
            configuracion.Opciones = new[] { "Jaguar", "Tortuga", "Guacamayo" };
            configuracion.ImagenesOpciones = new[]
            {
                PlantillaUIBuilder.S(Jaguar),
                PlantillaUIBuilder.S(Tortuga),
                PlantillaUIBuilder.S(Guacamayo)
            };
            configuracion.IndiceCorrecto = 0;
            configuracion.ExplicacionesIncorrectas = new[]
            {
                string.Empty,
                "La tortuga tiene caparaz\u00F3n y vive cerca del agua. Busca al animal con manchas en el cuerpo.",
                "El guacamayo tiene plumas rojas y azules. Busca al animal que camina por la selva y tiene manchas."
            };
            configuracion.Pista = "F\u00EDjate en las manchas de su cuerpo y en que camina por la selva.";
            configuracion.Felicitacion =
                "\u00A1Muy bien! Las pistas te ayudaron a encontrar al jaguar.";
            configuracion.ImagenEscena = null;
            configuracion.MostrarImagenEscena = false;
            configuracion.ElementoEscena = null;
            configuracion.RectElementoEscena = Rect.zero;
            configuracion.Fondo = PlantillaUIBuilder.S(FondoNivel2);
            configuracion.Personaje = PlantillaUIBuilder.S(Guacamayo);
            configuracion.PersonajeIncorrecto = PlantillaUIBuilder.S(ExploradorPreocupado);
            configuracion.FotogramasCelebracion = BuildAssignedScenes.CargarFotogramasExplorador();
            // La locución queda pendiente: no se inventa audio para esta actividad.
            configuracion.AudioLectura = null;
            configuracion.AudioPista = null;
            configuracion.AudioFelicitacion = null;
            configuracion.AudioCorrecciones = new AudioClip[] { null, null, null };
            configuracion.VideoSenas = "senas_nivel_02_pregunta_08.mp4";
            configuracion.MostrarBienvenida = false;
            configuracion.SiguienteEscena = IntegrarNivel02.EscenaRespetar;
            configuracion.Fuente = PlantillaUIBuilder.Cargar<TMP_FontAsset>(PlantillaUIBuilder.FUENTE);
            configuracion.textoProgreso = "7 de 10";
            EditorUtility.SetDirty(configuracion);

            AssetDatabase.SaveAssets();
            BuildAssignedScenes.CrearEscena(EscenaAnimalEscondidoPath, configuracion);
            IntegrarNivel02.RegistrarEscena(EscenaAnimalEscondidoPath);
            Debug.Log("HU-19: escena del animal escondido generada en " + EscenaAnimalEscondidoPath);
        }
    }
}
