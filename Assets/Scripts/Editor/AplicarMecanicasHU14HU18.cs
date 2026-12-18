using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GuardianesAmazonicos.Editor
{
    public static class AplicarMecanicasHU14HU18
    {
        [MenuItem("Guardianes/Aplicar mecánicas HU-14 y HU-18")]
        public static void Aplicar()
        {
            Aplicar("Assets/Scenes/Niveles/Nivel02/Escena02_HU14_HogarGuacamayo.unity", typeof(GuardianesAmazonicos.Views.Mecanicas.MecanicaHU14UnirHogar));
            Aplicar("Assets/Scenes/Niveles/Nivel02/Escena06_HU18_BasuraSelva.unity", typeof(GuardianesAmazonicos.Views.Mecanicas.MecanicaHU18ClasificarBasura));
            AssetDatabase.SaveAssets();
            Debug.Log("HU-14 y HU-18: mecánicas interactivas aplicadas.");
        }

        private static void Aplicar(string ruta, System.Type tipo)
        {
            var escena = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
            var root = escena.GetRootGameObjects();
            Component componente = null;
            foreach (var go in root)
            {
                componente = go.GetComponent(tipo);
                if (componente == null && go.GetComponent<GuardianesAmazonicos.Presenters.PresenterRetoBase>() != null)
                    componente = go.AddComponent(tipo);
                if (componente != null) break;
            }
            if (componente == null) Debug.LogError("No se encontró PresenterRetoBase en " + ruta);
            else EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
        }
    }
}
