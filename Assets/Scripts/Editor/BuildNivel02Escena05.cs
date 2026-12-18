using System;
using System.Linq;
using GuardianesAmazonicos.Models;
using GuardianesAmazonicos.Views;
using GuardianesAmazonicos.Views.Mecanicas;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GuardianesAmazonicos.Editor
{
    /// <summary>
    /// Genera la Escena 05 del Nivel 2 (HU-16): minijuego «Río limpio para la Tortuga Sabia».
    /// Mantiene la plantilla base accesible (RetoSeleccionConfiguracion + RetoSeleccionView +
    /// RetoSeleccionPresenter) y el Mono como personaje guía; la mecánica interactiva
    /// <see cref="GuardianesAmazonicos.Views.Mecanicas.MecanicaLimpiezaRio"/> se registra por
    /// nombre de escena. Las tres opciones heredadas se conservan solo por compatibilidad
    /// con la validación de la plantilla, porque la interfaz las oculta.
    /// </summary>
    public static class BuildNivel02Escena05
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
        private const string AudioSecciones = "Assets/Resources/AudioSecciones/";

        [MenuItem("Guardianes/Nivel 2/Generar Escena 04 (HU-16 Cuidar el río - Tortuga Sabia)")]
        public static void Generar()
        {
            try
            {
                PlantillaUIBuilder.Preparar();

                RetoSeleccionConfiguracion configuracion = CrearConfiguracion(RutaConfig);
                configuracion.Nivel = 2;
                configuracion.NumeroEscena = 4;
                configuracion.TotalEscenas = 10;
                configuracion.textoProgreso = "4 de 10";
                configuracion.TituloNivel = "Nivel 2 • Cuido los animales";
                configuracion.Pregunta = "¡Oh, no! ¡El río de la Tortuga Sabia está lleno de basura! Ayúdame a limpiarlo.";
                // Opciones heredadas de la plantilla (ocultas en la mecánica interactiva).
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
                    "Botar plásticos ensucia el río y lastima a los animales. Ayúdame tocando la basura que flota.",
                    string.Empty,
                    "Ensuciar el agua quita el hogar limpio a la Tortuga Sabia. Ayúdala tocando la basura del río."
                };
                configuracion.Pista = "Las botellas, las fundas y las latas son basura: tócalas para retirarlas del río. Los peces son nuestros amigos, no se tocan.";
                configuracion.Felicitacion = "¡Excelente trabajo, guardián! ¡Ahora mi hogar está limpio y puedo vivir feliz!";
                configuracion.ImagenEscena = PlantillaUIBuilder.S(EscenaTortugaRio);
                configuracion.MostrarImagenEscena = true;
                configuracion.ElementoEscena = null;
                configuracion.RectElementoEscena = Rect.zero;
                configuracion.Fondo = PlantillaUIBuilder.S(FondoNivel2);
                configuracion.Personaje = PlantillaUIBuilder.S(Mono);
                configuracion.PersonajeIncorrecto = PlantillaUIBuilder.S(MonoPreocupado);
                configuracion.FotogramasCelebracion = BuildAssignedScenes.CargarFotogramasMono();

                // Audios nuevos de la mecánica (voz es-EC-AndreaNeural y efectos sintetizados).
                configuracion.AudioLectura = CargarOpcional<AudioClip>(AudioSecciones + "s205_lectura.wav");
                configuracion.AudioPista = CargarOpcional<AudioClip>(AudioSecciones + "s205_pista.wav");
                configuracion.AudioFelicitacion = CargarOpcional<AudioClip>(AudioSecciones + "s205_acierto.wav");
                configuracion.AudioCorrecciones = new[]
                {
                    CargarOpcional<AudioClip>(AudioSecciones + "s205_correccion_1.wav"),
                    null,
                    CargarOpcional<AudioClip>(AudioSecciones + "s205_correccion_2.wav")
                };
                configuracion.VideoSenas = "senas_nivel_02_pregunta_05.mp4";
                configuracion.MostrarBienvenida = false;
                configuracion.SiguienteEscena = IntegrarNivel02.NombreEscenaNecesidadesVitales;
                configuracion.Fuente = PlantillaUIBuilder.Cargar<TMPro.TMP_FontAsset>(PlantillaUIBuilder.FUENTE);
                EditorUtility.SetDirty(configuracion);
                AssetDatabase.SaveAssets();

                BuildAssignedScenes.CrearEscena(RutaEscena, configuracion);
                GenerarVistaPreviaEnEscena(configuracion);
                BuildAssignedScenes.AgregarEscenasBuild(RutaEscena);
                AssetDatabase.SaveAssets();

                RetoSeleccionConfiguracion verificada = AssetDatabase.LoadAssetAtPath<RetoSeleccionConfiguracion>(RutaConfig);
                if (verificada == null || verificada.AudioLectura == null || verificada.AudioPista == null || verificada.AudioFelicitacion == null)
                {
                    throw new InvalidOperationException("No se pudieron enlazar los audios nuevos s205_* en la configuración.");
                }

                Debug.Log("HU-16: Escena 05 del Nivel 2 generada en " + RutaEscena);
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception excepcion)
            {
                Debug.LogError("HU-16: no se pudo generar la Escena 05 del Nivel 2. " + excepcion);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                throw;
            }
        }

        /// <summary>
        /// Deja la escena mostrando el minijuego también en la vista de edición: registra la
        /// mecánica en la escena y guarda una vista previa estática del río, contador, banner y
        /// leyenda (sin panel final). Al pulsar Play, la mecánica retira esa vista previa y
        /// construye la versión interactiva animada.
        /// </summary>
        private static void GenerarVistaPreviaEnEscena(RetoSeleccionConfiguracion configuracion)
        {
            Scene escena = SceneManager.GetActiveScene();
            if (escena.path != RutaEscena)
            {
                escena = EditorSceneManager.OpenScene(RutaEscena, OpenSceneMode.Single);
            }

            RetoSeleccionView vista = UnityEngine.Object.FindAnyObjectByType<RetoSeleccionView>();
            if (vista == null)
            {
                throw new InvalidOperationException("No se encontró RetoSeleccionView en la escena generada: " + RutaEscena);
            }

            MecanicaLimpiezaRio mecanica = vista.GetComponent<MecanicaLimpiezaRio>();
            if (mecanica == null)
            {
                mecanica = vista.gameObject.AddComponent<MecanicaLimpiezaRio>();
            }

            vista.OcultarTarjetasTradicionales(true);

            RectTransform capaActividad = vista.ObtenerCapaActividad();
            Transform previaAnterior = capaActividad.Find(MecanicaLimpiezaRio.NombreVistaPrevia);
            if (previaAnterior != null)
            {
                UnityEngine.Object.DestroyImmediate(previaAnterior.gameObject);
            }

            GameObject previaGo = new GameObject(MecanicaLimpiezaRio.NombreVistaPrevia, typeof(RectTransform));
            RectTransform previaRt = previaGo.transform as RectTransform;
            previaRt.SetParent(capaActividad, false);
            previaRt.anchorMin = Vector2.zero;
            previaRt.anchorMax = Vector2.one;
            previaRt.offsetMin = Vector2.zero;
            previaRt.offsetMax = Vector2.zero;

            mecanica.GenerarVistaPreviaEdicion(previaRt, vista, configuracion.Fuente);
            EditorUtility.SetDirty(mecanica);
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena, RutaEscena);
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
