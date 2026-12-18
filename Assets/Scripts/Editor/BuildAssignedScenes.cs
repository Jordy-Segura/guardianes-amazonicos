using System.Collections.Generic;
using System.Linq;
using GuardianesAmazonicos.Models;
using GuardianesAmazonicos.Presenters;
using GuardianesAmazonicos.Views;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Editor
{
    /// <summary>
    /// Genera SOLO las actividades asignadas a Jordy con la plantilla base aprobada:
    /// Nivel 1 – Escena 5 (jaguar), Nivel 1 – Escena 9 (plátano) y
    /// Nivel 2 – Escena 1 (bienvenida del nivel + Mono Curioso).
    /// No abre ni modifica las escenas de otros integrantes.
    /// </summary>
    public static class BuildAssignedScenes
    {
        private const string ConfigMonoPath = "Assets/Scripts/Models/NivelesData/RetoMono.asset";
        private const string ConfigJaguarPath = "Assets/Scripts/Models/NivelesData/RetoJaguar.asset";
        private const string ConfigPlatanoPath = "Assets/Scripts/Models/NivelesData/RetoPlatano.asset";
        private const string ConfigMonoCuriosoPath = "Assets/Scripts/Models/NivelesData/ProtegerHabitatMono.asset";
        private const string ConfigGuacamayoHogarPath = "Assets/Scripts/Models/NivelesData/RetoHU14HogarGuacamayo.asset";
        private const string ConfigBasuraSelvaPath = "Assets/Scripts/Models/NivelesData/RetoHU18BasuraSelva.asset";
        public const string SceneJaguarPath = "Assets/Scenes/Niveles/Nivel01/Escena05_IdentificarJaguar.unity";
        public const string ScenePlatanoPath = "Assets/Scenes/Niveles/Nivel01/Escena09_IdentificarPlatano.unity";
        public const string SceneMonoCuriosoPath = "Assets/Scenes/Niveles/Nivel02/Escena01_ProtegerHabitatMono.unity";
        public const string SceneGuacamayoHogarPath = "Assets/Scenes/Niveles/Nivel02/Escena02_HU14_HogarGuacamayo.unity";
        public const string SceneBasuraSelvaPath = "Assets/Scenes/Niveles/Nivel02/Escena06_HU18_BasuraSelva.unity";
        public const string SceneRetoFinalPath = "Assets/Scenes/Niveles/Nivel02/Escena11_HU22_RetoIntegrador.unity";

        private const string FondoNivel1 = "Assets/Art/Backgrounds/Niveles/N1_Conozco_la_selva.png";
        private const string FondoNivel2 = "Assets/Art/Backgrounds/Niveles/N2_Cuido_los_animales.png";
        private const string Explorador = "Assets/Art/Characters/Explorador.png";
        private const string ExploradorPreocupado = "Assets/Art/Characters/ExploradorPreocupado.png";
        private const string CarpetaFotogramasExplorador = "Assets/Art/Animaciones/Explorador/Fotogramas";
        private const string MonoCurioso = "Assets/Art/Characters/Mono.png";
        private const string MonoPreocupado = "Assets/Art/Characters/MonoPreocupado.png";
        private const string CarpetaFotogramasMono = "Assets/Art/Animaciones/Mono/Fotogramas";
        private const string Escenas = "Assets/Art/Escenas/";
        private const string Respuestas = "Assets/Art/Items/Respuestas/";
        private const string Lectura = "Assets/Audio/Voice/Lectura/";

        private static readonly string[] RecursosNuevos =
        {
            ExploradorPreocupado, MonoPreocupado,
            Escenas + "pregunta_01_05_escena.png", Escenas + "pregunta_01_09_escena.png",
            Escenas + "pregunta_02_01_escena.png", Escenas + "bienvenida_nivel_01.png", Escenas + "bienvenida_nivel_02.png",
            Respuestas + "respuesta_01_09_a.png", Respuestas + "respuesta_01_09_b.png", Respuestas + "respuesta_01_09_c.png",
            Respuestas + "respuesta_02_01_a.png", Respuestas + "respuesta_02_01_b.png", Respuestas + "respuesta_02_01_c.png"
        };

        [MenuItem("Guardianes/Generar mis escenas con la plantilla (Bienvenida N1, Escenas 5 y 9, Nivel 2 Escena 1)")]
        public static void GenerarTodas()
        {
            BuildWelcomeScene.Build();
            Generar();
            GenerarActividadMonoCurioso();
        }

        [MenuItem("Guardianes/Generar retos del jaguar y del plátano")]
        public static void Generar()
        {
            PrepararRecursos();
            RetoSeleccionConfiguracion jaguar = CrearConfiguracion(ConfigJaguarPath);
            jaguar.Nivel = 1;
            jaguar.NumeroEscena = 5;
            jaguar.TituloNivel = "Nivel 1 • Conozco la selva";
            jaguar.Pregunta = "Observa la selva. ¿Cuál de estos animales es el jaguar?";
            jaguar.Opciones = new[] { "Mono", "Jaguar", "Guacamayo" };
            jaguar.ImagenesOpciones = new[]
            {
                PlantillaUIBuilder.S("Assets/Art/Characters/Mono.png"),
                PlantillaUIBuilder.S("Assets/Art/Characters/Jaguar.png"),
                PlantillaUIBuilder.S("Assets/Art/Characters/Guacamayo.png")
            };
            jaguar.IndiceCorrecto = 1;
            jaguar.ExplicacionesIncorrectas = new[]
            {
                "El mono trepa los árboles y tiene una cola larga. El jaguar es un felino con manchas.",
                string.Empty,
                "El guacamayo es un ave de plumas de colores. El jaguar es un felino con manchas."
            };
            jaguar.Pista = "Busca un animal parecido a un gato grande, de pelaje amarillo con manchas oscuras.";
            jaguar.Felicitacion = "¡Lo lograste! Encontraste al jaguar.";
            jaguar.ImagenEscena = PlantillaUIBuilder.S(Escenas + "pregunta_01_05_escena.png");
            jaguar.ElementoEscena = null;
            jaguar.Fondo = PlantillaUIBuilder.S(FondoNivel1);
            jaguar.Personaje = PlantillaUIBuilder.S(Explorador);
            jaguar.PersonajeIncorrecto = PlantillaUIBuilder.S(ExploradorPreocupado);
            jaguar.FotogramasCelebracion = CargarFotogramasExplorador();
            jaguar.AudioLectura = PlantillaUIBuilder.Cargar<AudioClip>(Lectura + "lectura_01_05.wav");
            jaguar.AudioPista = PlantillaUIBuilder.Cargar<AudioClip>(Lectura + "pista_01_05.wav");
            jaguar.AudioFelicitacion = PlantillaUIBuilder.Cargar<AudioClip>(Lectura + "acierto_01_05.wav");
            jaguar.AudioCorrecciones = new[]
            {
                PlantillaUIBuilder.Cargar<AudioClip>(Lectura + "correccion_01_05_mono.wav"),
                null,
                PlantillaUIBuilder.Cargar<AudioClip>(Lectura + "correccion_01_05_guacamayo.wav")
            };
            jaguar.VideoSenas = "senas_nivel_01_pregunta_05.mp4";
            jaguar.MostrarBienvenida = false;
            jaguar.SiguienteEscena = string.Empty;
            jaguar.Fuente = PlantillaUIBuilder.Cargar<TMPro.TMP_FontAsset>(PlantillaUIBuilder.FUENTE);
            EditorUtility.SetDirty(jaguar);

            RetoSeleccionConfiguracion platano = CrearConfiguracion(ConfigPlatanoPath);
            platano.Nivel = 1;
            platano.NumeroEscena = 9;
            platano.TituloNivel = "Nivel 1 • Conozco la selva";
            platano.Pregunta = "Observa la selva. ¿Cuál de estos frutos es el plátano?";
            platano.Opciones = new[] { "Heliconia", "Cacao", "Plátano" };
            platano.ImagenesOpciones = new[]
            {
                PlantillaUIBuilder.S(Respuestas + "respuesta_01_09_a.png"),
                PlantillaUIBuilder.S(Respuestas + "respuesta_01_09_b.png"),
                PlantillaUIBuilder.S(Respuestas + "respuesta_01_09_c.png")
            };
            platano.IndiceCorrecto = 2;
            platano.ExplicacionesIncorrectas = new[]
            {
                "La heliconia es una planta de flores rojas de la selva. El plátano es un fruto largo, curvo y amarillo.",
                "El cacao es un fruto morado con semillas blancas. El plátano es largo, curvo y amarillo.",
                string.Empty
            };
            platano.Pista = "Busca una fruta larga y curva que se vuelve amarilla cuando está madura.";
            platano.Felicitacion = "¡Lo lograste! Identificaste el plátano.";
            platano.ImagenEscena = PlantillaUIBuilder.S(Escenas + "pregunta_01_09_escena.png");
            platano.ElementoEscena = null;
            platano.Fondo = PlantillaUIBuilder.S(FondoNivel1);
            platano.Personaje = PlantillaUIBuilder.S(Explorador);
            platano.PersonajeIncorrecto = PlantillaUIBuilder.S(ExploradorPreocupado);
            platano.FotogramasCelebracion = CargarFotogramasExplorador();
            platano.AudioLectura = PlantillaUIBuilder.Cargar<AudioClip>(Lectura + "lectura_01_09.wav");
            platano.AudioPista = PlantillaUIBuilder.Cargar<AudioClip>(Lectura + "pista_01_09.wav");
            platano.AudioFelicitacion = PlantillaUIBuilder.Cargar<AudioClip>(Lectura + "acierto_01_09.wav");
            platano.AudioCorrecciones = new[]
            {
                PlantillaUIBuilder.Cargar<AudioClip>(Lectura + "correccion_01_09_heliconia.wav"),
                PlantillaUIBuilder.Cargar<AudioClip>(Lectura + "correccion_01_09_cacao.wav"),
                null
            };
            platano.VideoSenas = "senas_nivel_01_pregunta_09.mp4";
            platano.MostrarBienvenida = false;
            platano.SiguienteEscena = string.Empty;
            platano.Fuente = jaguar.Fuente;
            EditorUtility.SetDirty(platano);

            RetoSeleccionConfiguracion retoMono = AssetDatabase.LoadAssetAtPath<RetoSeleccionConfiguracion>(ConfigMonoPath);
            if (retoMono != null)
            {
                retoMono.PersonajeIncorrecto = PlantillaUIBuilder.S(ExploradorPreocupado);
                retoMono.FotogramasCelebracion = jaguar.FotogramasCelebracion;
                retoMono.AudioLectura = PlantillaUIBuilder.Cargar<AudioClip>(Lectura + "lectura_01_02.wav");
                retoMono.AudioPista = PlantillaUIBuilder.Cargar<AudioClip>(Lectura + "pista_01_02.wav");
                retoMono.AudioFelicitacion = PlantillaUIBuilder.Cargar<AudioClip>(Lectura + "acierto_01_02.wav");
                retoMono.AudioCorrecciones = new[]
                {
                    null,
                    PlantillaUIBuilder.Cargar<AudioClip>(Lectura + "correccion_01_02_guacamayo.wav"),
                    PlantillaUIBuilder.Cargar<AudioClip>(Lectura + "correccion_01_02_tortuga.wav")
                };
                EditorUtility.SetDirty(retoMono);
            }

            AssetDatabase.SaveAssets();
            CrearEscena(SceneJaguarPath, jaguar);
            CrearEscena(ScenePlatanoPath, platano);
            AgregarEscenasBuild(SceneJaguarPath, ScenePlatanoPath);
            Debug.Log("Escenas 5 y 9 del Nivel 1 generadas con la plantilla base.");
        }

        [MenuItem("Guardianes/Generar actividad del Mono Curioso")]
        public static void GenerarActividadMonoCurioso()
        {
            PrepararRecursos();
            RetoSeleccionConfiguracion mono = CrearConfiguracion(ConfigMonoCuriosoPath);
            mono.Nivel = 2;
            mono.NumeroEscena = 1;
            mono.TituloNivel = "Nivel 2 • Cuido los animales";
            mono.Pregunta = "¿Qué acción ayuda a proteger el hogar del Mono Curioso?";
            mono.Opciones = new[] { "Tirar basura", "Cuidar el bosque", "Cortar árboles" };
            mono.ImagenesOpciones = new[]
            {
                PlantillaUIBuilder.S(Respuestas + "respuesta_02_01_a.png"),
                PlantillaUIBuilder.S(Respuestas + "respuesta_02_01_b.png"),
                PlantillaUIBuilder.S(Respuestas + "respuesta_02_01_c.png")
            };
            mono.IndiceCorrecto = 1;
            mono.ExplicacionesIncorrectas = new[]
            {
                "La basura ensucia el bosque y puede lastimar a los animales. Busca la acción que cuida su hogar.",
                string.Empty,
                "Si cortamos los árboles, el mono pierde su casa. Busca la acción que cuida el bosque."
            };
            mono.Pista = "Piensa en lo que necesita el mono para vivir: árboles sanos y un bosque limpio.";
            mono.Felicitacion = "¡Lo lograste! Cuidar el bosque protege su hogar.";
            mono.ImagenEscena = PlantillaUIBuilder.S(Escenas + "pregunta_02_01_escena.png");
            mono.ElementoEscena = null;
            mono.RectElementoEscena = Rect.zero;
            mono.Fondo = PlantillaUIBuilder.S(FondoNivel2);
            mono.Personaje = PlantillaUIBuilder.S(MonoCurioso);
            mono.PersonajeIncorrecto = PlantillaUIBuilder.S(MonoPreocupado);
            mono.FotogramasCelebracion = CargarFotogramasMono();
            mono.AudioLectura = PlantillaUIBuilder.Cargar<AudioClip>(Lectura + "lectura_02_01.wav");
            mono.AudioPista = PlantillaUIBuilder.Cargar<AudioClip>(Lectura + "pista_02_01.wav");
            mono.AudioFelicitacion = PlantillaUIBuilder.Cargar<AudioClip>(Lectura + "acierto_02_01.wav");
            mono.AudioCorrecciones = new[]
            {
                PlantillaUIBuilder.Cargar<AudioClip>(Lectura + "correccion_02_01_basura.wav"),
                null,
                PlantillaUIBuilder.Cargar<AudioClip>(Lectura + "correccion_02_01_cortar.wav")
            };
            mono.VideoSenas = "senas_nivel_02_pregunta_01.mp4";
            mono.MostrarBienvenida = true;
            mono.BienvenidaEtiquetaNivel = "Nivel 2";
            mono.BienvenidaNombreNivel = "¡Cuido los animales!";
            mono.BienvenidaSaludo = "¡Hola, guardián!";
            mono.BienvenidaDescripcion = "Soy el Mono Curioso. En este nivel aprenderás a cuidar a los animales de la selva y su hogar.";
            mono.BienvenidaImagen = PlantillaUIBuilder.S(Escenas + "bienvenida_nivel_02.png");
            mono.BienvenidaAudio = PlantillaUIBuilder.Cargar<AudioClip>(Lectura + "lectura_02_00_bienvenida.wav");
            mono.BienvenidaVideoSenas = "senas_nivel_02_bienvenida.mp4";
            // El nivel 2 continúa en orden desde la escena 1 hacia HU-14 (escena 2).
            mono.SiguienteEscena = "Escena02_HU14_HogarGuacamayo";
            mono.Fuente = PlantillaUIBuilder.Cargar<TMPro.TMP_FontAsset>(PlantillaUIBuilder.FUENTE);
            EditorUtility.SetDirty(mono);

            AssetDatabase.SaveAssets();
            CrearEscena(SceneMonoCuriosoPath, mono);
            AgregarEscenasBuild(SceneMonoCuriosoPath);
            Debug.Log("Escena 1 del Nivel 2 generada: bienvenida del nivel y actividad del Mono Curioso.");
        }

        public static void PrepararRecursos()
        {
            PlantillaUIBuilder.Preparar();
            foreach (string ruta in RecursosNuevos) PlantillaUIBuilder.ImportarComoSprite(ruta);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        [MenuItem("Guardianes/Generar HU-14 y HU-18 (Nivel 2)")]
        public static void GenerarHU14YHU18()
        {
            PrepararRecursos();
            RetoSeleccionConfiguracion hogar = CrearConfiguracion(ConfigGuacamayoHogarPath);
            ConfigurarReto(hogar, 2, "Lee el texto y localiza el hogar del Guacamayo Lector. ¿Dónde vive?",
                new[] { "En los árboles", "En el río", "Debajo de una piedra" }, 0,
                "Busca el lugar alto donde las aves construyen su nido.",
                "El Guacamayo Lector vive entre las ramas de los árboles.",
                "¡Muy bien! Encontraste el hogar del Guacamayo Lector.", "HU11_Escena_Referencia.png", "senas_nivel_01_pregunta_03.mp4",
                new[] { "respuesta_02_01_a.png", "respuesta_02_01_b.png", "respuesta_02_01_c.png" });
            hogar.SiguienteEscena = "Escena03_HU15_JaguarBosque";
            hogar.ImagenesOpciones = new[]
            {
                PlantillaUIBuilder.S("Assets/Art/Characters/Guacamayo.png"),
                PlantillaUIBuilder.S("Assets/Art/Characters/Mono.png"),
                PlantillaUIBuilder.S("Assets/Art/Characters/Tortuga.png")
            };

            RetoSeleccionConfiguracion basura = CrearConfiguracion(ConfigBasuraSelvaPath);
            ConfigurarReto(basura, 6, "Observa la escena. ¿Qué acción ayuda a cuidar la selva cuando encuentras basura?",
                new[] { "Recogerla y ponerla en su lugar", "Dejarla en el suelo", "Tirar más basura" }, 0,
                "Elige la acción que deja la selva limpia y segura.",
                "Recoger la basura mantiene limpio el hogar de los animales.",
                "¡Excelente! Cuidaste la selva y sus animales.", "pregunta_02_01_escena.png", "senas_nivel_02_pregunta_01.mp4",
                new[] { "respuesta_02_01_b.png", "respuesta_02_01_a.png", "respuesta_02_01_c.png" });
            basura.SiguienteEscena = "Escena07_HU19_AnimalEscondido";

            AssetDatabase.SaveAssets();
            CrearEscena(SceneGuacamayoHogarPath, hogar);
            CrearEscena(SceneBasuraSelvaPath, basura);
            AgregarEscenasBuild(SceneGuacamayoHogarPath, SceneBasuraSelvaPath);
            Debug.Log("HU-14 y HU-18 generadas con la plantilla estándar.");
        }

        [MenuItem("Guardianes/Generar HU-22 reto integrador final")]
        public static void GenerarHU22()
        {
            Scene escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PlantillaUIBuilder.CrearCamaraYEventos();
            GameObject reto = new GameObject("RetoIntegradorFinal");
            reto.AddComponent<RetoIntegradorFinalView>();
            EditorSceneManager.SaveScene(escena, SceneRetoFinalPath);
            AgregarEscenasBuild(SceneRetoFinalPath);
            Debug.Log("HU-22 generada con cuatro opciones de selección múltiple.");
        }

        private static void ConfigurarReto(RetoSeleccionConfiguracion reto, int escena, string pregunta,
            string[] opciones, int correcta, string pista, string explicacion, string felicitacion,
            string imagenEscena, string videoSenas, string[] imagenes)
        {
            reto.Nivel = 2;
            reto.NumeroEscena = escena;
            reto.TituloNivel = "Nivel 2 • Cuido los animales";
            reto.Pregunta = pregunta;
            reto.Opciones = opciones;
            reto.IndiceCorrecto = correcta;
            reto.ExplicacionesIncorrectas = new[] { string.Empty, explicacion, explicacion };
            reto.Pista = pista;
            reto.Felicitacion = felicitacion;
            reto.ImagenEscena = PlantillaUIBuilder.S(Escenas + imagenEscena);
            reto.ImagenesOpciones = imagenes.Select(n => PlantillaUIBuilder.S(Respuestas + n)).ToArray();
            reto.Fondo = PlantillaUIBuilder.S(FondoNivel2);
            reto.Personaje = PlantillaUIBuilder.S(Explorador);
            reto.PersonajeIncorrecto = PlantillaUIBuilder.S(ExploradorPreocupado);
            reto.FotogramasCelebracion = CargarFotogramasExplorador();
            reto.VideoSenas = videoSenas;
            reto.MostrarBienvenida = false;
            reto.Fuente = PlantillaUIBuilder.Cargar<TMPro.TMP_FontAsset>(PlantillaUIBuilder.FUENTE);
            EditorUtility.SetDirty(reto);
        }

        /// <summary>Fotograma central del saludo (brazo levantado) para la bienvenida.</summary>
        public static Sprite FotogramaSaludo(Sprite[] fotogramas, Sprite respaldo)
        {
            return fotogramas != null && fotogramas.Length > 0 ? fotogramas[fotogramas.Length / 2] : respaldo;
        }

        public static Sprite[] CargarFotogramasExplorador()
        {
            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { CarpetaFotogramasExplorador });
            return guids.Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(ruta => ruta, System.StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<Sprite>)
                .Where(sprite => sprite != null)
                .ToArray();
        }

        public static Sprite[] CargarFotogramasMono()
        {
            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { CarpetaFotogramasMono });
            return guids.Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(ruta => ruta, System.StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<Sprite>)
                .Where(sprite => sprite != null)
                .ToArray();
        }

        private static RetoSeleccionConfiguracion CrearConfiguracion(string ruta)
        {
            RetoSeleccionConfiguracion configuracion = AssetDatabase.LoadAssetAtPath<RetoSeleccionConfiguracion>(ruta);
            if (configuracion == null)
            {
                configuracion = ScriptableObject.CreateInstance<RetoSeleccionConfiguracion>();
                AssetDatabase.CreateAsset(configuracion, ruta);
            }

            return configuracion;
        }

        /// <summary>
        /// Genera una escena de actividad con la plantilla aprobada. Se expone para
        /// que otras herramientas del editor (como EstandarizarEscenas) reutilicen
        /// exactamente la misma composición y referencias serializadas.
        /// </summary>
        public static void CrearEscena(string ruta, RetoSeleccionConfiguracion c)
        {
            Scene escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PlantillaUIBuilder.CrearCamaraYEventos();
            if (Camera.main != null) Camera.main.backgroundColor = new Color(0.12f, 0.48f, 0.62f);

            Canvas canvas = PlantillaUIBuilder.CrearCanvas("CanvasActividad");
            RetoSeleccionView.ReferenciasActividad r = new RetoSeleccionView.ReferenciasActividad();

            // Capa base: fondo → actividad → bienvenida (si corresponde) → cabecera.
            RectTransform capaBase = PlantillaUIBuilder.Capa("CapaBase", canvas.transform);
            r.capaBase = capaBase.gameObject.AddComponent<CanvasGroup>();
            PlantillaUIBuilder.Imagen("FondoNivel", capaBase, c.Fondo, 0f, 0f, PlantillaUIBuilder.ANCHO, PlantillaUIBuilder.ALTO);
            PlantillaUIBuilder.ConstruirActividad(capaBase, c.Pregunta, c.Opciones, c.ImagenesOpciones, c.Personaje,
                c.PersonajeIncorrecto, c.FotogramasCelebracion, c.ImagenEscena, c.ElementoEscena, c.RectElementoEscena, r);
            OcultarNombresYCentrarIlustracionesTarjetas(r);

            if (c.MostrarBienvenida)
            {
                PlantillaUIBuilder.Bienvenida b = PlantillaUIBuilder.ConstruirBienvenida(capaBase, new PlantillaUIBuilder.DatosBienvenida
                {
                    etiquetaNivel = c.BienvenidaEtiquetaNivel,
                    nombreNivel = c.BienvenidaNombreNivel,
                    saludo = c.BienvenidaSaludo,
                    descripcion = c.BienvenidaDescripcion,
                    fondo = c.Fondo,
                    imagen = c.BienvenidaImagen,
                    personaje = FotogramaSaludo(c.FotogramasCelebracion, c.Personaje),
                    fotogramas = c.FotogramasCelebracion
                });
                r.estadoBienvenida = b.raiz;
                r.botonComenzar = b.comenzar;
                r.animacionBienvenida = b.animacion;
            }

            PlantillaUIBuilder.Cabecera cabecera = PlantillaUIBuilder.ConstruirCabecera(capaBase, c.TituloNivel, c.NumeroEscena, c.TotalEscenas, true);
            r.botonLectura = cabecera.lectura;
            r.botonSenas = cabecera.senas;
            r.botonAyuda = cabecera.ayuda;
            r.botonRegresar = cabecera.regresar;
            r.botonAvanzar = cabecera.avanzar;
            r.botonInicio = cabecera.inicio;
            r.botonConfiguracion = cabecera.configuracion;
            r.textoProgreso = cabecera.progreso;
            if (c.MostrarBienvenida && r.botonAyuda != null) r.botonAyuda.gameObject.SetActive(false);

            // Ventanas independientes: nunca se muestran dos a la vez.
            PlantillaUIBuilder.ConstruirEstadoCorrecto(canvas.transform, c.Personaje, c.FotogramasCelebracion, c.Felicitacion, r);
            PlantillaUIBuilder.ConstruirPanelPista(canvas.transform, c.Pista, c.Personaje, c.FotogramasCelebracion, r);
            PlantillaUIBuilder.PanelSenas senas = PlantillaUIBuilder.ConstruirPanelSenas(canvas.transform);
            r.panelSenas = senas.raiz;
            r.botonReproducirSenas = senas.reproducir;
            r.botonCerrarSenas = senas.cerrar;
            r.textoEstadoSenas = senas.estado;
            r.pantallaVideo = senas.pantalla;
            r.reproductorSenas = senas.reproductor;

            GameObject controlador = new GameObject("RetoSeleccion");
            r.fuenteAudio = controlador.AddComponent<AudioSource>();
            r.fuenteAudio.playOnAwake = false;
            r.fuenteAudio.loop = false;
            RetoSeleccionView vista = controlador.AddComponent<RetoSeleccionView>();
            vista.Enlazar(r);
            RetoSeleccionPresenter presenter = controlador.AddComponent<RetoSeleccionPresenter>();
            presenter.Configurar(c, vista);
            EditorUtility.SetDirty(vista);
            EditorUtility.SetDirty(presenter);

            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena, ruta);
            VerificarReferenciasGuardadas(ruta);
        }

        private static void OcultarNombresYCentrarIlustracionesTarjetas(RetoSeleccionView.ReferenciasActividad r)
        {
            if (r == null || r.tarjetas == null) return;
            foreach (RetoSeleccionView.TarjetaRespuestaVista tarjeta in r.tarjetas)
            {
                if (tarjeta == null) continue;
                if (tarjeta.nombre != null)
                {
                    tarjeta.nombre.gameObject.SetActive(false);
                    EditorUtility.SetDirty(tarjeta.nombre.gameObject);
                }

                if (tarjeta.ilustracion != null)
                {
                    RectTransform rectIlustracion = tarjeta.ilustracion.rectTransform;
                    PlantillaUIBuilder.Colocar(rectIlustracion, 20f, -28f, 216f, 250f);
                    tarjeta.ilustracion.preserveAspect = true;
                    EditorUtility.SetDirty(rectIlustracion);
                }
            }
        }

        private static void VerificarReferenciasGuardadas(string ruta)
        {
            Scene escena = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
            RetoSeleccionPresenter presenter = escena.GetRootGameObjects()
                .SelectMany(objeto => objeto.GetComponentsInChildren<RetoSeleccionPresenter>(true))
                .FirstOrDefault();
            if (presenter == null)
                throw new System.InvalidOperationException("No se guardó el presenter en la escena: " + ruta);

            SerializedObject datos = new SerializedObject(presenter);
            if (datos.FindProperty("_configuracion").objectReferenceValue == null ||
                datos.FindProperty("_vista").objectReferenceValue == null)
                throw new System.InvalidOperationException("La escena quedó sin referencias del reto: " + ruta);

            RetoSeleccionConfiguracion configuracion =
                datos.FindProperty("_configuracion").objectReferenceValue as RetoSeleccionConfiguracion;
            int tarjetas = escena.GetRootGameObjects()
                .SelectMany(objeto => objeto.GetComponentsInChildren<Button>(true))
                .Count(boton => boton.name.StartsWith("Respuesta"));
            int esperadas = configuracion != null && configuracion.Opciones != null
                ? configuracion.Opciones.Length
                : RetoSeleccionConfiguracion.CANTIDAD_OPCIONES;
            if (tarjetas != esperadas)
                throw new System.InvalidOperationException(
                    "La plantilla debe tener " + esperadas + " tarjetas de respuesta: " + ruta);
        }

        public static void AgregarEscenasBuild(params string[] rutas)
        {
            List<EditorBuildSettingsScene> escenas = EditorBuildSettings.scenes
                .Where(escena => System.IO.File.Exists(escena.path))
                .ToList();
            bool cambio = escenas.Count != EditorBuildSettings.scenes.Length;
            foreach (string ruta in rutas)
            {
                if (escenas.Any(escena => escena.path == ruta)) continue;
                escenas.Add(new EditorBuildSettingsScene(ruta, true));
                cambio = true;
            }

            if (cambio) EditorBuildSettings.scenes = escenas.ToArray();
        }
    }
}
