using System.Linq;
using GuardianesAmazonicos.Models;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace GuardianesAmazonicos.Editor
{
    /// <summary>
    /// Genera la actividad HU-15 (Nivel 2 - Escena 3): el jaguar necesita un bosque
    /// grande y protegido. Usa la plantilla común de tres tarjetas, la narración
    /// breve con pictogramas y la retroalimentación formativa sin penalización.
    /// </summary>
    public static class BuildSceneHU15
    {
        public const string NombreEscena = "Escena04_HU15_JaguarBosque";
        public const string ConfigJaguarBosquePath = "Assets/Scripts/Models/NivelesData/RetoJaguarBosque.asset";
        public const string EscenaJaguarBosquePath = "Assets/Scenes/Niveles/Nivel02/" + NombreEscena + ".unity";

        private const string FondoNivel2 = "Assets/Art/Backgrounds/Niveles/N2_Cuido_los_animales.png";
        private const string Jaguar = "Assets/Art/Characters/Jaguar.png";
        private const string JaguarEnSuBosque = "Assets/Art/Characters/Jaguar sonriente entre plantas y rocas.png";
        private const string ExploradorPreocupado = "Assets/Art/Characters/ExploradorPreocupado.png";
        private const string Respuestas = "Assets/Art/Items/Respuestas/";

        [MenuItem("Guardianes/Sahid/Generar Escena 03 (HU-15 Jaguar y su bosque)")]
        public static void Generar()
        {
            BuildAssignedScenes.PrepararRecursos();
            PlantillaUIBuilder.ImportarComoSprite(Respuestas + "respuesta_02_04_a.png");
            PlantillaUIBuilder.ImportarComoSprite(Respuestas + "respuesta_02_04_b.png");
            PlantillaUIBuilder.ImportarComoSprite(Respuestas + "respuesta_02_04_c.png");

            RetoSeleccionConfiguracion configuracion =
                AssetDatabase.LoadAssetAtPath<RetoSeleccionConfiguracion>(ConfigJaguarBosquePath);
            if (configuracion == null)
            {
                configuracion = ScriptableObject.CreateInstance<RetoSeleccionConfiguracion>();
                AssetDatabase.CreateAsset(configuracion, ConfigJaguarBosquePath);
            }

            configuracion.Nivel = 2;
            configuracion.NumeroEscena = 3;
            configuracion.TotalEscenas = 10;
            configuracion.TituloNivel = "Nivel 2 \u2022 Cuido los animales";
            configuracion.Pregunta =
                "El jaguar necesita un lugar tranquilo para vivir y encontrar alimento.\n" +
                "\u00BFQu\u00E9 debemos proteger para ayudarlo?";
            configuracion.Opciones = new[] { "Bosque protegido", "Jaula", "Carretera" };
            configuracion.ImagenesOpciones = new[]
            {
                PlantillaUIBuilder.S(Respuestas + "respuesta_02_04_a.png"),
                PlantillaUIBuilder.S(Respuestas + "respuesta_02_04_b.png"),
                PlantillaUIBuilder.S(Respuestas + "respuesta_02_04_c.png")
            };
            configuracion.IndiceCorrecto = 0;
            configuracion.ExplicacionesIncorrectas = new[]
            {
                string.Empty,
                "La jaula lo encierra y no lo deja vivir libre. El jaguar necesita un bosque grande y protegido.",
                "La carretera es peligrosa para el jaguar. Su hogar es un bosque grande y protegido."
            };
            configuracion.Pista =
                "El jaguar es un animal libre: necesita \u00E1rboles, sombra y espacio para caminar y cazar.";
            configuracion.Felicitacion =
                "\u00A1Muy bien! El bosque protegido es el hogar del jaguar y respeta su vida libre.";
            configuracion.ImagenEscena = CargarSprite(JaguarEnSuBosque);
            configuracion.MostrarImagenEscena = true;
            configuracion.ElementoEscena = null;
            configuracion.RectElementoEscena = Rect.zero;
            configuracion.Fondo = PlantillaUIBuilder.S(FondoNivel2);
            configuracion.Personaje = PlantillaUIBuilder.S(Jaguar);
            configuracion.PersonajeIncorrecto = PlantillaUIBuilder.S(ExploradorPreocupado);
            configuracion.FotogramasCelebracion = BuildAssignedScenes.CargarFotogramasExplorador();
            // La locución queda pendiente: no se inventa audio para esta actividad.
            configuracion.AudioLectura = null;
            configuracion.AudioPista = null;
            configuracion.AudioFelicitacion = null;
            configuracion.AudioCorrecciones = new AudioClip[] { null, null, null };
            configuracion.VideoSenas = "senas_nivel_02_pregunta_04.mp4";
            configuracion.MostrarBienvenida = false;
            configuracion.SiguienteEscena = IntegrarNivel02.EscenaCuidarRio;
            configuracion.Fuente = PlantillaUIBuilder.Cargar<TMP_FontAsset>(PlantillaUIBuilder.FUENTE);
            configuracion.textoProgreso = "3 de 10";
            EditorUtility.SetDirty(configuracion);

            AssetDatabase.SaveAssets();
            BuildAssignedScenes.CrearEscena(EscenaJaguarBosquePath, configuracion);
            IntegrarNivel02.RegistrarEscena(EscenaJaguarBosquePath);
            Debug.Log("HU-15: escena del jaguar y su bosque generada en " + EscenaJaguarBosquePath);
        }

        /// <summary>
        /// Carga el sprite sin reimportar la textura: la ilustración del jaguar es un
        /// atlas en modo múltiple compartido con HU-04, así que se toma su sub-sprite.
        /// </summary>
        private static Sprite CargarSprite(string ruta)
        {
            Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(ruta)
                .OfType<Sprite>()
                .OrderBy(actual => actual.name, System.StringComparer.Ordinal)
                .FirstOrDefault();
            if (sprite == null)
            {
                throw new System.InvalidOperationException("No se encontró el sprite: " + ruta);
            }

            return sprite;
        }
    }
}
