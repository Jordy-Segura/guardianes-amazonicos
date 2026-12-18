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
    /// Genera la Escena 08 del Nivel 2 (HU-20): sendero interactivo «Explorador Respetuoso»
    /// para reconocer la conducta respetuosa hacia los animales silvestres (observarlos sin
    /// molestarlos) frente a darles comida humana o perseguirlos. Mantiene la plantilla base
    /// accesible (RetoSeleccionConfiguracion + RetoSeleccionView + RetoSeleccionPresenter) y
    /// el Mono como personaje guía; la mecánica interactiva
    /// <see cref="GuardianesAmazonicos.Views.Mecanicas.MecanicaSenderoRespeto"/> se registra
    /// por nombre de escena. Las tres opciones heredadas se conservan solo por compatibilidad
    /// con la validación de la plantilla, porque la interfaz las oculta y usa las tarjetas
    /// ilustradas editables del sendero.
    /// </summary>
    public static class BuildNivel02Escena09
    {
        public const string RutaConfig = "Assets/Scripts/Models/NivelesData/RespetarAnimalesSilvestres.asset";
        public const string RutaEscena = "Assets/Scenes/Niveles/Nivel02/Escena08_RespetarAnimalesSilvestres.unity";

        private const string FondoNivel2 = "Assets/Art/Backgrounds/Niveles/N2_Cuido_los_animales.png";
        private const string Mono = "Assets/Art/Characters/Mono.png";
        private const string MonoPreocupado = "Assets/Art/Characters/MonoPreocupado.png";

        // Arte del sendero y de las tarjetas ilustradas de conducta (HU-20).
        private const string EscenaSelva = "Assets/Art/Escenas/Selva tropical con animales y cascadas.png";
        private const string AnimalesDescansando = "Assets/Art/Escenas/animales_descansando.png";
        private const string ComidaHumana = "Assets/Art/Escenas/Comida_humana.png";
        private const string Persecucion = "Assets/Art/Escenas/Persecución.png";
        private const string Insignia = "Assets/Art/UI/Recompensa/InsigniaGuardianAnimales.png";

        private const string Lectura = "Assets/Audio/Voice/Lectura/";

        [MenuItem("Guardianes/Nivel 2/Generar Escena 08 (HU-20 Respetar animales silvestres)")]
        public static void Generar()
        {
            try
            {
                PlantillaUIBuilder.Preparar();

                RetoSeleccionConfiguracion configuracion = CrearConfiguracion(RutaConfig);
                configuracion.Nivel = 2;
                configuracion.NumeroEscena = 8;
                configuracion.TotalEscenas = 10;
                configuracion.textoProgreso = "8 de 10";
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
                    SpriteHoja(ComidaHumana, "Comida_humana_0"),
                    SpriteHoja(AnimalesDescansando, "animales_descansando_0"),
                    SpriteHoja(Persecucion, "Persecución_0")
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
                configuracion.ImagenEscena = SpriteHoja(EscenaSelva, "Selva tropical con animales y cascadas_0");
                configuracion.MostrarImagenEscena = true;
                configuracion.ElementoEscena = null;
                configuracion.RectElementoEscena = Rect.zero;
                configuracion.Fondo = PlantillaUIBuilder.S(FondoNivel2);
                configuracion.Personaje = PlantillaUIBuilder.S(Mono);
                configuracion.PersonajeIncorrecto = PlantillaUIBuilder.S(MonoPreocupado);
                configuracion.FotogramasCelebracion = BuildAssignedScenes.CargarFotogramasMono();

                // Recursos de accesibilidad de HU-20 (locuciones oficiales es-EC-AndreaNeural).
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
                // No se sobrescribe SiguienteEscena: se conserva el enlace configurado en el asset.
                configuracion.Fuente = PlantillaUIBuilder.Cargar<TMPro.TMP_FontAsset>(PlantillaUIBuilder.FUENTE);
                EditorUtility.SetDirty(configuracion);
                AssetDatabase.SaveAssets();

                BuildAssignedScenes.CrearEscena(RutaEscena, configuracion);
                GenerarVistaPreviaEnEscena(configuracion);
                BuildAssignedScenes.AgregarEscenasBuild(RutaEscena);
                AssetDatabase.SaveAssets();

                RetoSeleccionConfiguracion verificada = AssetDatabase.LoadAssetAtPath<RetoSeleccionConfiguracion>(RutaConfig);
                if (verificada == null || verificada.AudioLectura == null || verificada.AudioPista == null ||
                    verificada.AudioFelicitacion == null || verificada.ImagenEscena == null)
                {
                    throw new InvalidOperationException("No se pudieron enlazar los recursos del sendero en la configuración de HU-20.");
                }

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

        /// <summary>
        /// Deja la escena mostrando el sendero también en la vista de edición: registra la
        /// mecánica en la escena y guarda una vista previa estática editable (marco con la
        /// selva y focos sobre los animales, barra de progreso, banner de instrucción, panel
        /// final y tarjetas ilustradas). Al pulsar Play, la mecánica reutiliza esa jerarquía
        /// y respeta las ediciones de posición, tamaño, sprites y textos.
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

            MecanicaSenderoRespeto mecanica = vista.GetComponent<MecanicaSenderoRespeto>();
            if (mecanica == null)
            {
                mecanica = vista.gameObject.AddComponent<MecanicaSenderoRespeto>();
            }

            mecanica.AsignarRecursosSendero(
                SpriteHoja(ComidaHumana, "Comida_humana_0"),
                SpriteHoja(AnimalesDescansando, "animales_descansando_0"),
                SpriteHoja(Persecucion, "Persecución_0"),
                PlantillaUIBuilder.S(Insignia),
                CargarOpcional<AudioClip>(Lectura + "pista_02_08.wav"),
                CargarOpcional<AudioClip>(Lectura + "acierto_02_08.wav"),
                CargarOpcional<AudioClip>(Lectura + "correccion_02_08_comida.wav"),
                CargarOpcional<AudioClip>(Lectura + "correccion_02_08_perseguir.wav"));

            vista.OcultarTarjetasTradicionales(true);

            RectTransform capaActividad = vista.ObtenerCapaActividad();
            Transform previaAnterior = capaActividad.Find(MecanicaSenderoRespeto.NombreVistaPrevia);
            if (previaAnterior != null)
            {
                UnityEngine.Object.DestroyImmediate(previaAnterior.gameObject);
            }

            GameObject previaGo = new GameObject(MecanicaSenderoRespeto.NombreVistaPrevia, typeof(RectTransform));
            RectTransform previaRt = previaGo.transform as RectTransform;
            previaRt.SetParent(capaActividad, false);
            previaRt.anchorMin = Vector2.zero;
            previaRt.anchorMax = Vector2.one;
            previaRt.offsetMin = Vector2.zero;
            previaRt.offsetMax = Vector2.zero;

            mecanica.GenerarVistaPreviaEdicion(previaRt, vista, configuracion.Fuente, configuracion);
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
