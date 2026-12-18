using System;
using System.Collections.Generic;
using System.Linq;
using GuardianesAmazonicos.Models;
using UnityEditor;
using UnityEngine;

namespace GuardianesAmazonicos.Editor
{
    /// <summary>
    /// Integra el contenido construido del Nivel 2: registra las escenas nuevas,
    /// respeta el orden de la propuesta del nivel y enlaza los botones Siguiente.
    /// No reconstruye escenas ni toca el Nivel 1.
    /// </summary>
    public static class IntegrarNivel02
    {
        public const string TituloNivel = "Nivel 2 \u2022 Cuido los animales";
        public const string ConfigMonoCurioso = "Assets/Scripts/Models/NivelesData/ProtegerHabitatMono.asset";
        public const string EscenaMonoCurioso = "Assets/Scenes/Niveles/Nivel02/Escena01_ProtegerHabitatMono.unity";
        public const string ConfigHogarGuacamayo = "Assets/Scripts/Models/NivelesData/RetoHU14HogarGuacamayo.asset";
        public const string NombreEscenaHogarGuacamayo = "Escena02_HU14_HogarGuacamayo";
        public const string EscenaHogarGuacamayo = "Assets/Scenes/Niveles/Nivel02/" + NombreEscenaHogarGuacamayo + ".unity";
        public const string ConfigCuidarRio = "Assets/Scripts/Models/NivelesData/CuidarRioTortugaSabia.asset";
        public const string EscenaCuidarRio = "Escena04_CuidarRioTortugaSabia";
        public const string ConfigNecesidadesVitales = "Assets/Scripts/Models/NivelesData/NecesidadesVitales.asset";
        public const string NombreEscenaNecesidadesVitales = "Escena05_HU17_NecesidadesVitales";
        public const string EscenaNecesidadesVitales = "Assets/Scenes/Niveles/Nivel02/" + NombreEscenaNecesidadesVitales + ".unity";
        public const string ConfigBasuraSelva = "Assets/Scripts/Models/NivelesData/RetoHU18BasuraSelva.asset";
        public const string NombreEscenaBasuraSelva = "Escena06_HU18_BasuraSelva";
        public const string EscenaBasuraSelva = "Assets/Scenes/Niveles/Nivel02/" + NombreEscenaBasuraSelva + ".unity";
        public const string ConfigProtegerArboles = "Assets/Scripts/Models/NivelesData/ProtegerHabitatArboles.asset";
        public const string NombreEscenaProtegerArboles = "Escena09_HU21_ProtegerHabitatArboles";
        public const string EscenaProtegerArboles = "Assets/Scenes/Niveles/Nivel02/" + NombreEscenaProtegerArboles + ".unity";
        public const string ConfigRespetar = "Assets/Scripts/Models/NivelesData/RespetarAnimalesSilvestres.asset";
        public const string EscenaRespetar = "Escena08_RespetarAnimalesSilvestres";

        /// <summary>Escenas construidas del Nivel 2, en el orden de la propuesta.</summary>
        public static readonly string[] OrdenEscenas =
        {
            EscenaMonoCurioso,
            EscenaHogarGuacamayo,
            BuildSceneHU15.EscenaJaguarBosquePath,
            BuildNivel02Escena05.RutaEscena,
            EscenaNecesidadesVitales,
            EscenaBasuraSelva,
            BuildSceneHU19.EscenaAnimalEscondidoPath,
            BuildNivel02Escena09.RutaEscena,
            EscenaProtegerArboles,
            BuildSceneHU23.EscenaRecompensaPath
        };

        [MenuItem("Guardianes/Sahid/Integrar Nivel 2 (orden y enlaces)")]
        public static void Integrar()
        {
            AplicarOrdenDeEscenas();
            AplicarEnlacesSiguiente();

            AssetDatabase.SaveAssets();
            Debug.Log("IntegrarNivel02: orden de escenas y enlaces Siguiente aplicados.");
        }

        /// <summary>Punto de entrada para Unity en modo batch: -executeMethod.</summary>
        public static void GenerarNivel02PorLote()
        {
            try
            {
                BuildSceneHU15.Generar();
                BuildSceneHU19.Generar();
                BuildSceneHU23.Generar();
                Integrar();
                PruebasIntegracionNivel2.EjecutarPruebas();
                EditorApplication.Exit(0);
            }
            catch (Exception excepcion)
            {
                Debug.LogError("IntegrarNivel02: falló la generación del Nivel 2. " + excepcion);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Añade una escena a Build Profiles sin reordenar las demás.</summary>
        public static void RegistrarEscena(string ruta)
        {
            List<EditorBuildSettingsScene> escenas = EditorBuildSettings.scenes.ToList();
            if (escenas.Any(escena => escena.path == ruta)) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ruta) == null) return;

            escenas.Add(new EditorBuildSettingsScene(ruta, true));
            EditorBuildSettings.scenes = escenas.ToArray();
        }

        /// <summary>
        /// Coloca las escenas construidas del Nivel 2 al final de Build Profiles, en el
        /// orden de la propuesta, conservando las escenas de otros niveles y su estado.
        /// </summary>
        public static void AplicarOrdenDeEscenas()
        {
            List<EditorBuildSettingsScene> actuales = EditorBuildSettings.scenes.ToList();
            bool cambio = false;

            foreach (string ruta in OrdenEscenas)
            {
                if (actuales.Any(escena => escena.path == ruta)) continue;
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ruta) == null)
                {
                    Debug.LogWarning("IntegrarNivel02: no existe la escena " + ruta + ".");
                    continue;
                }

                actuales.Add(new EditorBuildSettingsScene(ruta, true));
                cambio = true;
            }

            HashSet<string> nivel2 = new HashSet<string>(OrdenEscenas);
            List<EditorBuildSettingsScene> resto =
                actuales.Where(escena => !nivel2.Contains(escena.path)).ToList();
            List<EditorBuildSettingsScene> escenasNivel2 = OrdenEscenas
                .Select(ruta => actuales.FirstOrDefault(escena => escena.path == ruta))
                .Where(escena => escena != null)
                .ToList();

            foreach (EditorBuildSettingsScene escena in escenasNivel2)
            {
                if (escena.enabled) continue;
                escena.enabled = true;
                cambio = true;
            }

            List<EditorBuildSettingsScene> ordenadas = resto.Concat(escenasNivel2).ToList();
            if (!cambio && actuales.SequenceEqual(ordenadas)) return;

            EditorBuildSettings.scenes = ordenadas.ToArray();
            Debug.Log("IntegrarNivel02: Build Profiles reordenado (" + ordenadas.Count + " escenas).");
        }

        /// <summary>Encadena las actividades construidas del Nivel 2 y su cierre.</summary>
        public static void AplicarEnlacesSiguiente()
        {
            Configurar(ConfigMonoCurioso, 1, NombreEscenaHogarGuacamayo);
            Configurar(ConfigHogarGuacamayo, 2, BuildSceneHU15.NombreEscena);
            Configurar(BuildSceneHU15.ConfigJaguarBosquePath, 3, EscenaCuidarRio);
            Configurar(ConfigCuidarRio, 4, NombreEscenaNecesidadesVitales);
            Configurar(ConfigNecesidadesVitales, 5, NombreEscenaBasuraSelva);
            Configurar(ConfigBasuraSelva, 6, BuildSceneHU19.NombreEscena);
            Configurar(BuildSceneHU19.ConfigAnimalEscondidoPath, 7, EscenaRespetar);
            Configurar(ConfigRespetar, 8, NombreEscenaProtegerArboles);
            Configurar(ConfigProtegerArboles, 9, BuildSceneHU23.NombreEscena);
        }

        private static void Configurar(string ruta, int escena, string siguiente)
        {
            RetoSeleccionConfiguracion configuracion =
                AssetDatabase.LoadAssetAtPath<RetoSeleccionConfiguracion>(ruta);
            if (configuracion == null)
            {
                throw new InvalidOperationException("No existe la configuración del reto: " + ruta);
            }

            configuracion.Nivel = 2;
            configuracion.NumeroEscena = escena;
            configuracion.TotalEscenas = 10;
            configuracion.TituloNivel = TituloNivel;
            configuracion.textoProgreso = escena + " de 10";
            configuracion.SiguienteEscena = siguiente;
            EditorUtility.SetDirty(configuracion);
        }
    }
}
