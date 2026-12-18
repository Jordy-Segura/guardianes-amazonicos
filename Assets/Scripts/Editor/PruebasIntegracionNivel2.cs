using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GuardianesAmazonicos.Models;
using GuardianesAmazonicos.Presenters;
using GuardianesAmazonicos.Views;
using GuardianesAmazonicos.Views.Mecanicas;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Editor
{
    /// <summary>
    /// Comprueba el contenido construido del Nivel 2: orden en Build Profiles,
    /// cadena de navegación, datos de las actividades y presencia de las escenas.
    /// </summary>
    public static class PruebasIntegracionNivel2
    {
        [MenuItem("Guardianes/Sahid/Verificar Integración Nivel 2")]
        public static void EjecutarPruebas()
        {
            Debug.Log("================ INICIANDO PRUEBAS DE INTEGRACIÓN DEL NIVEL 2 ================");

            ProbarOrdenDeEscenas();
            ProbarEnlacesSiguiente();
            ProbarContenido();

            Debug.Log("================ INTEGRACIÓN DEL NIVEL 2: TODAS LAS PRUEBAS PASARON ================");
        }

        /// <summary>Punto de entrada para Unity en modo batch: -executeMethod.</summary>
        public static void EjecutarPorLote()
        {
            try
            {
                EjecutarPruebas();
                EditorApplication.Exit(0);
            }
            catch (Exception excepcion)
            {
                Debug.LogError("PruebasIntegracionNivel2: falló la verificación. " + excepcion);
                EditorApplication.Exit(1);
            }
        }

        private static void ProbarOrdenDeEscenas()
        {
            List<string> rutas = EditorBuildSettings.scenes
                .Where(escena => escena.enabled)
                .Select(escena => escena.path)
                .ToList();

            Assert(rutas.Count == rutas.Distinct().Count(), "No hay escenas duplicadas en Build Profiles");

            int mono = rutas.IndexOf(IntegrarNivel02.EscenaMonoCurioso);
            int jaguar = rutas.IndexOf(BuildSceneHU15.EscenaJaguarBosquePath);
            int cuidarRio = rutas.IndexOf(BuildNivel02Escena05.RutaEscena);
            int escondido = rutas.IndexOf(BuildSceneHU19.EscenaAnimalEscondidoPath);
            int respetar = rutas.IndexOf(BuildNivel02Escena09.RutaEscena);
            int recompensa = rutas.IndexOf(BuildSceneHU23.EscenaRecompensaPath);

            Assert(mono >= 0, "La escena del Mono Curioso está habilitada en Build Profiles");
            Assert(jaguar == mono + 2, "El Guacamayo (HU-14) ocupa la escena 2 y el jaguar (HU-15) la escena 3");
            Assert(cuidarRio > jaguar, "El río de la Tortuga Sabia (HU-16) va después del jaguar (HU-15)");
            Assert(escondido > cuidarRio, "El animal escondido (HU-19) va después del río (HU-16)");
            Assert(respetar > escondido, "El respeto animal (HU-20) va después del animal escondido (HU-19)");
            Assert(recompensa > respetar, "La recompensa (HU-23) cierra el Nivel 2 después de HU-20");

            Debug.Log("Integración Nivel 2: orden de escenas verificado.");
        }

        private static void ProbarEnlacesSiguiente()
        {
            RetoSeleccionConfiguracion mono = Cargar(IntegrarNivel02.ConfigMonoCurioso);
            RetoSeleccionConfiguracion guacamayo = Cargar(IntegrarNivel02.ConfigHogarGuacamayo);
            RetoSeleccionConfiguracion jaguar = Cargar(BuildSceneHU15.ConfigJaguarBosquePath);
            RetoSeleccionConfiguracion cuidarRio = Cargar(IntegrarNivel02.ConfigCuidarRio);
            RetoSeleccionConfiguracion necesidades = Cargar(IntegrarNivel02.ConfigNecesidadesVitales);
            RetoSeleccionConfiguracion basura = Cargar(IntegrarNivel02.ConfigBasuraSelva);
            RetoSeleccionConfiguracion escondido = Cargar(BuildSceneHU19.ConfigAnimalEscondidoPath);
            RetoSeleccionConfiguracion respetar = Cargar(IntegrarNivel02.ConfigRespetar);
            RetoSeleccionConfiguracion arboles = Cargar(IntegrarNivel02.ConfigProtegerArboles);

            Assert(mono.SiguienteEscena == IntegrarNivel02.NombreEscenaHogarGuacamayo,
                "El Mono Curioso enlaza con el hogar del Guacamayo (HU-14)");
            Assert(guacamayo.SiguienteEscena == BuildSceneHU15.NombreEscena,
                "El Guacamayo (HU-14) enlaza con el jaguar (HU-15)");
            Assert(jaguar.SiguienteEscena == IntegrarNivel02.EscenaCuidarRio,
                "El jaguar (HU-15) enlaza con el río de la Tortuga Sabia (HU-16)");
            Assert(cuidarRio.SiguienteEscena == IntegrarNivel02.NombreEscenaNecesidadesVitales,
                "El río enlaza con las necesidades vitales (HU-17)");
            Assert(necesidades.SiguienteEscena == IntegrarNivel02.NombreEscenaBasuraSelva,
                "Las necesidades vitales enlazan con la limpieza de la selva (HU-18)");
            Assert(basura.SiguienteEscena == BuildSceneHU19.NombreEscena,
                "La limpieza de la selva enlaza con el animal escondido (HU-19)");
            Assert(escondido.SiguienteEscena == IntegrarNivel02.EscenaRespetar,
                "El animal escondido (HU-19) enlaza con el respeto animal (HU-20)");
            Assert(respetar.SiguienteEscena == IntegrarNivel02.NombreEscenaProtegerArboles,
                "El respeto animal enlaza con la protección del hábitat (HU-21)");
            Assert(arboles.SiguienteEscena == BuildSceneHU23.NombreEscena,
                "La protección del hábitat enlaza con la recompensa final (HU-23)");

            Debug.Log("Integración Nivel 2: cadena de navegación verificada.");
        }

        private static void ProbarContenido()
        {
            Comprobar(BuildSceneHU15.ConfigJaguarBosquePath, BuildSceneHU15.EscenaJaguarBosquePath, 3, true);
            Comprobar(IntegrarNivel02.ConfigCuidarRio, BuildNivel02Escena05.RutaEscena, 4, true);
            Comprobar(BuildSceneHU19.ConfigAnimalEscondidoPath, BuildSceneHU19.EscenaAnimalEscondidoPath, 7, false);
            Comprobar(IntegrarNivel02.ConfigRespetar, BuildNivel02Escena09.RutaEscena, 8, true);
            ComprobarRecompensa();
            ComprobarMecanicasHU14HU18();

            Debug.Log("Integración Nivel 2: contenido, mecánicas HU-14/HU-18 y audio verificados.");
        }

        private static void ComprobarMecanicasHU14HU18()
        {
            ComprobarMecanicaConAudio(
                IntegrarNivel02.ConfigHogarGuacamayo,
                IntegrarNivel02.EscenaHogarGuacamayo,
                typeof(MecanicaHU14UnirHogar),
                new[] { "hu14_sel_guacamayo", "hu14_primero_ave" });
            ComprobarMecanicaConAudio(
                IntegrarNivel02.ConfigBasuraSelva,
                IntegrarNivel02.EscenaBasuraSelva,
                typeof(MecanicaHU18ClasificarBasura),
                new[] { "hu18_err", "hu18_ok_1", "hu18_ok_2" });
        }

        private static void ComprobarMecanicaConAudio(
            string rutaConfiguracion,
            string rutaEscena,
            Type tipoMecanica,
            string[] clavesAudioSeccion)
        {
            RetoSeleccionConfiguracion configuracion = Cargar(rutaConfiguracion);
            Assert(configuracion.AudioLectura != null, rutaConfiguracion + ": tiene audio de lectura");
            Assert(configuracion.AudioPista != null, rutaConfiguracion + ": tiene audio de ayuda");
            Assert(configuracion.AudioFelicitacion != null, rutaConfiguracion + ": tiene audio de felicitación");
            Assert(configuracion.AudioCorrecciones != null && configuracion.AudioCorrecciones.Length == 3
                && configuracion.AudioCorrecciones[1] != null && configuracion.AudioCorrecciones[2] != null,
                rutaConfiguracion + ": cada respuesta incorrecta tiene audio de corrección");

            string carpeta = "Assets/Resources/AudioSecciones/";
            foreach (string clave in clavesAudioSeccion)
            {
                Assert(AssetDatabase.LoadAssetAtPath<AudioClip>(carpeta + clave + ".wav") != null,
                    rutaConfiguracion + ": existe la locución " + clave);
            }

            Scene escena = EditorSceneManager.OpenScene(rutaEscena, OpenSceneMode.Single);
            MonoBehaviour mecanica = escena.GetRootGameObjects()
                .SelectMany(objeto => objeto.GetComponentsInChildren<MonoBehaviour>(true))
                .FirstOrDefault(componente => componente != null && componente.GetType() == tipoMecanica);
            PresenterRetoBase presenter = escena.GetRootGameObjects()
                .SelectMany(objeto => objeto.GetComponentsInChildren<PresenterRetoBase>(true))
                .FirstOrDefault(componente => componente != null);
            Assert(mecanica != null, rutaEscena + ": tiene su mecánica interactiva");
            Assert(presenter != null && presenter.Configuracion == configuracion,
                rutaEscena + ": mecánica y presentador usan la configuración esperada");
            Assert(escena.GetRootGameObjects()
                    .SelectMany(objeto => objeto.GetComponentsInChildren<AudioSource>(true))
                    .Any(fuente => fuente != null),
                rutaEscena + ": tiene una fuente de audio enlazada");
        }

        private static void ComprobarRecompensa()
        {
            Assert(AssetDatabase.LoadAssetAtPath<SceneAsset>(BuildSceneHU23.EscenaRecompensaPath) != null,
                "Existe la escena de recompensa del Nivel 2 (HU-23)");

            Sprite boton = AssetDatabase.LoadAssetAtPath<Sprite>(BuildSceneHU23.BotonRecompensaPath);
            Sprite insignia = AssetDatabase.LoadAssetAtPath<Sprite>(BuildSceneHU23.InsigniaPath);
            Sprite ilustracion = AssetDatabase.LoadAssetAtPath<Sprite>(BuildSceneHU23.IlustracionPath);
            Assert(boton != null, "Existe el botón provisional «¡Recompensa!»");
            Assert(insignia != null, "Existe la insignia del Guardián de los Animales");
            Assert(ilustracion != null, "Existe la ilustración de celebración con los personajes");

            Scene escena = EditorSceneManager.OpenScene(BuildSceneHU23.EscenaRecompensaPath, OpenSceneMode.Single);
            RecompensaNivelPresenter presenter = UnityEngine.Object.FindFirstObjectByType<RecompensaNivelPresenter>();
            BienvenidaNivelView vista = UnityEngine.Object.FindFirstObjectByType<BienvenidaNivelView>();
            Assert(presenter != null, "La escena tiene el presentador de la recompensa");
            Assert(vista != null, "La escena reutiliza la vista accesible de bienvenida");

            SerializedObject datos = new SerializedObject(presenter);
            GameObject panel = datos.FindProperty("_panelRecompensa").objectReferenceValue as GameObject;
            Assert(datos.FindProperty("_vista").objectReferenceValue == vista,
                "El presentador está enlazado con la vista");
            Assert(datos.FindProperty("_botonRecompensa").objectReferenceValue != null,
                "El botón ¡Recompensa! está enlazado con el presentador");
            Assert(datos.FindProperty("_botonContinuar").objectReferenceValue != null,
                "El botón Continuar está enlazado con el presentador");
            Assert(datos.FindProperty("_animacionRecompensa").objectReferenceValue != null,
                "La insignia tiene su animación de entrada");
            Assert(panel != null && !panel.activeSelf,
                "La insignia se entrega solo después de pulsar ¡Recompensa!");

            string[] textos = escena.GetRootGameObjects()
                .SelectMany(objeto => objeto.GetComponentsInChildren<TMP_Text>(true))
                .Select(texto => texto.text)
                .ToArray();
            Assert(textos.Contains(BuildSceneHU23.NombreNivel), "La tarjeta felicita y nombra al Guardián");
            Assert(textos.Contains(BuildSceneHU23.Descripcion), "La tarjeta explica qué necesitan los animales");
            Assert(textos.Contains(BuildSceneHU23.TituloInsignia), "La recompensa anuncia la insignia obtenida");
            Assert(textos.Contains(BuildSceneHU23.TextoInsignia), "La recompensa reconoce al estudiante");

            Image[] imagenes = escena.GetRootGameObjects()
                .SelectMany(objeto => objeto.GetComponentsInChildren<Image>(true))
                .ToArray();
            Assert(imagenes.Any(imagen => imagen.sprite == boton), "El botón usa el arte de recompensa");
            Assert(imagenes.Any(imagen => imagen.sprite == insignia), "La insignia se muestra en la escena");
            Assert(imagenes.Any(imagen => imagen.sprite == ilustracion), "La celebración muestra a los personajes");

            Debug.Log("Integración Nivel 2: recompensa final (HU-23) verificada.");
        }

        private static void Comprobar(string rutaConfiguracion, string rutaEscena, int escena, bool muestraIlustracion)
        {
            RetoSeleccionConfiguracion configuracion = Cargar(rutaConfiguracion);
            int opciones = configuracion.Opciones != null ? configuracion.Opciones.Length : 0;

            Assert(configuracion.Nivel == 2, "La actividad pertenece al Nivel 2: " + rutaConfiguracion);
            Assert(configuracion.NumeroEscena == escena, "La actividad se muestra como escena " + escena);
            Assert(configuracion.TotalEscenas == 10, "El nivel declara 10 escenas");
            Assert(configuracion.TituloNivel.Contains("Nivel 2"), "La cabecera muestra el Nivel 2");
            Assert(configuracion.textoProgreso == escena + " de 10", "El progreso muestra " + escena + " de 10");
            Assert(opciones == RetoSeleccionConfiguracion.CANTIDAD_OPCIONES,
                "La actividad tiene tres tarjetas de respuesta");
            Assert(configuracion.ImagenesOpciones != null && configuracion.ImagenesOpciones.Length == opciones
                && configuracion.ImagenesOpciones.All(imagen => imagen != null),
                "Las tres tarjetas tienen imagen asignada");
            Assert(configuracion.IndiceCorrecto >= 0 && configuracion.IndiceCorrecto < opciones,
                "La respuesta correcta está dentro de las tarjetas");
            Assert(!string.IsNullOrWhiteSpace(configuracion.Pregunta), "La actividad tiene enunciado");
            Assert(!string.IsNullOrWhiteSpace(configuracion.Pista), "La actividad tiene pista");
            Assert(!string.IsNullOrWhiteSpace(configuracion.Felicitacion), "La actividad tiene felicitación");
            Assert(configuracion.ExplicacionesIncorrectas != null
                && configuracion.ExplicacionesIncorrectas.Length == opciones,
                "Cada tarjeta tiene su explicación de error");
            Assert((configuracion.ImagenEscena != null) == muestraIlustracion,
                muestraIlustracion
                    ? "La actividad muestra la ilustración del jaguar en su bosque"
                    : "La actividad no revela la respuesta con una ilustración");
            Assert(configuracion.Fuente == AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PlantillaUIBuilder.FUENTE),
                "La actividad usa la tipografía accesible OpenDyslexic");
            Assert(!string.IsNullOrWhiteSpace(configuracion.VideoSenas)
                && File.Exists(Path.Combine(Application.streamingAssetsPath, "LSEC", configuracion.VideoSenas)),
                "La actividad declara un video de señas disponible");
            Assert(AssetDatabase.LoadAssetAtPath<SceneAsset>(rutaEscena) != null,
                "La escena existe: " + rutaEscena);
        }

        private static RetoSeleccionConfiguracion Cargar(string ruta)
        {
            RetoSeleccionConfiguracion configuracion =
                AssetDatabase.LoadAssetAtPath<RetoSeleccionConfiguracion>(ruta);
            if (configuracion == null)
            {
                throw new InvalidOperationException("No existe la configuración del reto: " + ruta);
            }

            return configuracion;
        }

        private static void Assert(bool condicion, string mensaje)
        {
            if (!condicion)
            {
                throw new Exception("FALLÓ LA INTEGRACIÓN DEL NIVEL 2: " + mensaje);
            }
        }
    }
}
