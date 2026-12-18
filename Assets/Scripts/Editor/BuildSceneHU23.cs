using GuardianesAmazonicos.Presenters;
using GuardianesAmazonicos.Views;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Editor
{
    /// <summary>
    /// Genera la escena de cierre del Nivel 2 «¡Guardián de los animales!» (HU-23):
    /// felicitación con todos los personajes, botón «¡Recompensa!» y entrega de la
    /// insignia. Reutiliza la plantilla de bienvenida para conservar la cabecera
    /// accesible y la ventana de lengua de señas.
    /// </summary>
    public static class BuildSceneHU23
    {
        public const string NombreEscena = "Escena10_HU23_RecompensaAnimales";
        public const string EscenaRecompensaPath =
            "Assets/Scenes/Niveles/Nivel02/" + NombreEscena + ".unity";

        public const string BotonRecompensaPath = "Assets/Art/UI/Recompensa/BotonRecompensa.png";
        public const string InsigniaPath = "Assets/Art/UI/Recompensa/InsigniaGuardianAnimales.png";
        public const string IlustracionPath = "Assets/Art/Escenas/recompensa_nivel_02.png";

        public const string EtiquetaNivel = "Nivel 2";
        public const string NombreNivel = "\u00A1Guardi\u00E1n de los animales!";
        public const string Saludo = "\u00A1Lo lograste!";
        public const string Descripcion =
            "Los animales necesitan agua, alimento y un lugar seguro. \u00A1Ya sabes c\u00F3mo cuidarlos!";
        public const string TituloInsignia = "\u00A1Insignia obtenida!";
        public const string TextoInsignia = "Eres un verdadero Guardi\u00E1n de los Animales.";

        private const string FondoNivel2 = "Assets/Art/Backgrounds/Niveles/N2_Cuido_los_animales.png";
        private const string ExploradorCelebrando = "Assets/Art/Characters/ExploradorCelebrando.png";

        [MenuItem("Guardianes/Sahid/Generar Cierre (HU-23 Recompensa del Nivel 2)")]
        public static void Generar()
        {
            BuildAssignedScenes.PrepararRecursos();
            PlantillaUIBuilder.ImportarComoSprite(BotonRecompensaPath);
            PlantillaUIBuilder.ImportarComoSprite(InsigniaPath);
            PlantillaUIBuilder.ImportarComoSprite(IlustracionPath);

            Scene escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PlantillaUIBuilder.CrearCamaraYEventos();
            Canvas canvas = PlantillaUIBuilder.CrearCanvas("CanvasRecompensa");

            RectTransform capaBase = PlantillaUIBuilder.Capa("CapaBase", canvas.transform);
            CanvasGroup grupoBase = capaBase.gameObject.AddComponent<CanvasGroup>();
            Sprite[] fotogramas = BuildAssignedScenes.CargarFotogramasExplorador();
            PlantillaUIBuilder.Bienvenida bienvenida = PlantillaUIBuilder.ConstruirBienvenida(capaBase,
                new PlantillaUIBuilder.DatosBienvenida
                {
                    etiquetaNivel = EtiquetaNivel,
                    nombreNivel = NombreNivel,
                    saludo = Saludo,
                    descripcion = Descripcion,
                    fondo = PlantillaUIBuilder.S(FondoNivel2),
                    imagen = PlantillaUIBuilder.S(IlustracionPath),
                    personaje = BuildAssignedScenes.FotogramaSaludo(fotogramas, PlantillaUIBuilder.S(ExploradorCelebrando)),
                    fotogramas = fotogramas,
                    boton = PlantillaUIBuilder.S(BotonRecompensaPath),
                    nombreBoton = "BotonRecompensa"
                });

            PlantillaUIBuilder.Cabecera cabecera = PlantillaUIBuilder.ConstruirCabecera(capaBase,
                IntegrarNivel02.TituloNivel, 10, 10, false);
            PlantillaUIBuilder.PanelSenas senas = PlantillaUIBuilder.ConstruirPanelSenas(canvas.transform);

            GameObject controlador = new GameObject("ControladorRecompensa");
            AudioSource audio = controlador.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.loop = false;
            audio.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Voice/Lectura/lectura_02_12_recompensa.wav");

            BienvenidaNivelView vista = controlador.AddComponent<BienvenidaNivelView>();
            SetReference(vista, "_textoProgreso", cabecera.progreso);
            SetReference(vista, "_textoEstadoSenas", senas.estado);
            SetReference(vista, "_botonComenzar", bienvenida.comenzar);
            SetReference(vista, "_botonAudio", cabecera.lectura);
            SetReference(vista, "_botonSenas", cabecera.senas);
            SetReference(vista, "_botonCerrarSenas", senas.cerrar);
            SetReference(vista, "_botonReproducirSenas", senas.reproducir);
            SetReference(vista, "_botonRegresar", cabecera.regresar);
            SetReference(vista, "_botonAvanzar", cabecera.avanzar);
            SetReference(vista, "_botonInicio", cabecera.inicio);
            SetReference(vista, "_botonConfiguracion", cabecera.configuracion);
            SetReference(vista, "_fuenteAudio", audio);
            SetReference(vista, "_reproductorSenas", senas.reproductor);
            SetReference(vista, "_pantallaVideo", senas.pantalla);
            SetReference(vista, "_panelSenas", senas.raiz);
            SetReference(vista, "_capaBase", grupoBase);
            SetReference(vista, "_animacionPersonaje", bienvenida.animacion);

            RectTransform panel = PlantillaUIBuilder.Capa("PanelRecompensa", canvas.transform);
            PlantillaUIBuilder.Bloqueador("Oscurecer", panel, null, new Color(0.03f, 0.11f, 0.07f, 0.74f));
            RectRedondeado("SombraInsignia", panel, 640f, -196f, 668f, 640f, 52f,
                new Color(0f, 0f, 0f, 0.22f));
            RectTransform tarjeta = RectRedondeado("TarjetaInsignia", panel, 626f, -210f, 668f, 640f,
                52f, new Color(0.96f, 0.72f, 0.12f, 1f));
            RectRedondeado("InteriorTarjeta", tarjeta, 10f, -10f, 648f, 620f, 46f,
                new Color(1f, 0.98f, 0.88f, 1f));
            PlantillaUIBuilder.Imagen("Insignia", tarjeta, PlantillaUIBuilder.S(InsigniaPath),
                214f, -40f, 240f, 240f, true);
            PlantillaUIBuilder.Texto("TituloInsignia", tarjeta, TituloInsignia, 20f, -300f, 628f, 64f, 46f,
                PlantillaUIBuilder.VERDE_OSCURO);
            PlantillaUIBuilder.Texto("TextoInsignia", tarjeta, TextoInsignia, 50f, -372f, 568f, 90f, 30f,
                PlantillaUIBuilder.TINTA);
            Button botonContinuar = PlantillaUIBuilder.Boton(
                PlantillaUIBuilder.ImagenVisible("Continuar", tarjeta, PlantillaUIBuilder.S(PlantillaUIBuilder.SPRITE_SIGUIENTE),
                    4, 4, 710, 203, 119f, -495f, 430f),
                "BotonContinuar");
            AnimacionEntradaUI animacionInsignia = tarjeta.gameObject.AddComponent<AnimacionEntradaUI>();
            panel.gameObject.SetActive(false);

            RecompensaNivelPresenter presenter = controlador.AddComponent<RecompensaNivelPresenter>();
            SetReference(presenter, "_vista", vista);
            SetReference(presenter, "_panelRecompensa", panel.gameObject);
            SetReference(presenter, "_botonRecompensa", bienvenida.comenzar);
            SetReference(presenter, "_botonContinuar", botonContinuar);
            SetReference(presenter, "_animacionRecompensa", animacionInsignia);

            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena, EscenaRecompensaPath);
            IntegrarNivel02.RegistrarEscena(EscenaRecompensaPath);
            AssetDatabase.SaveAssets();
            Debug.Log("HU-23: recompensa del Nivel 2 generada en " + EscenaRecompensaPath);
        }

        private static RectTransform RectRedondeado(string nombre, Transform padre, float x, float y,
            float ancho, float alto, float radio, Color color)
        {
            RectTransform rect = PlantillaUIBuilder.Rect(nombre, padre, x, y, ancho, alto);
            rect.gameObject.AddComponent<CanvasRenderer>();
            RoundedRectangleGraphic forma = rect.gameObject.AddComponent<RoundedRectangleGraphic>();
            forma.color = color;
            forma.raycastTarget = false;
            SerializedObject datos = new SerializedObject(forma);
            datos.FindProperty("_radioEsquina").floatValue = radio;
            datos.ApplyModifiedPropertiesWithoutUndo();
            return rect;
        }

        private static void SetReference(Object destino, string propiedad, Object valor)
        {
            SerializedObject serializado = new SerializedObject(destino);
            SerializedProperty campo = serializado.FindProperty(propiedad);
            if (campo == null)
            {
                throw new System.InvalidOperationException(
                    "No existe la propiedad " + propiedad + " en " + destino.GetType().Name);
            }

            campo.objectReferenceValue = valor;
            serializado.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(destino);
        }
    }
}
