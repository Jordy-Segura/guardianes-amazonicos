using System.Collections;
using GuardianesAmazonicos.Models;
using GuardianesAmazonicos.Presenters;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views.Mecanicas
{
    /// <summary>
    /// Clase base reutilizable para las mecánicas interactivas creativas de los Niveles 1 y 2.
    /// Se integra de forma transparente con <see cref="RetoSeleccionView"/> y <see cref="PresenterRetoBase"/>,
    /// conservando intacta toda la accesibilidad (lectura en voz alta, LSEC, pistas, navegación,
    /// progreso, configuración y salida) mientras reemplaza la selección pasiva repetitiva por
    /// interacciones táctiles variadas.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public abstract class MecanicaRetoBase : MonoBehaviour
    {
        protected static readonly Color CremaPanel = new Color(1f, 0.985f, 0.92f, 0.96f);
        protected static readonly Color BordeDorado = new Color(0.95f, 0.72f, 0.14f, 1f);
        protected static readonly Color VerdeSelva = new Color(0.15f, 0.56f, 0.24f, 1f);
        protected static readonly Color VerdeBrillo = new Color(0.32f, 0.85f, 0.36f, 1f);
        protected static readonly Color TintaOscura = EstiloInterfazJuego.TintaOscura;

        protected PresenterRetoBase Presenter { get; private set; }
        protected RetoSeleccionView Vista { get; set; }
        protected RetoSeleccionConfiguracion Configuracion => Presenter != null ? Presenter.Configuracion : null;
        protected RectTransform CapaActividad { get; private set; }
        protected RectTransform ContenedorMecanica { get; set; }
        protected EfectosAmbienteSelva Efectos { get; private set; }
        protected TMP_FontAsset Fuente { get; set; }

        private bool _inicializada;

        protected virtual bool OcultarTarjetasBase => true;

        /// <summary>
        /// Permite a una mecánica reutilizar una jerarquía ya guardada en la escena (por ejemplo,
        /// la vista previa de edición) en lugar de crear una nueva capa en tiempo de ejecución.
        /// </summary>
        protected virtual RectTransform ObtenerContenedorMecanicaGuardado() => null;

        protected virtual void Start()
        {
            InicializarMecanica();
            if (!_inicializada)
            {
                StartCoroutine(InicializarAlFinalDelPrimerFrame());
            }
        }

        private IEnumerator InicializarAlFinalDelPrimerFrame()
        {
            yield return null;
            InicializarMecanica();
        }

        private void InicializarMecanica()
        {
            if (_inicializada) return;
            Presenter = GetComponent<PresenterRetoBase>();
            if (Presenter == null) Presenter = FindAnyObjectByType<PresenterRetoBase>();
            Vista = GetComponent<RetoSeleccionView>();
            if (Vista == null) Vista = FindAnyObjectByType<RetoSeleccionView>();
            if (Presenter == null || Vista == null || Configuracion == null) return;

            _inicializada = true;
            CapaActividad = Vista.ObtenerCapaActividad();
            Fuente = EstiloInterfazJuego.ResolverFuenteOficial(Configuracion.Fuente);
            Efectos = EfectosAmbienteSelva.Adjuntar(Vista.ObtenerCapaBase(), 12);

            if (OcultarTarjetasBase)
            {
                Vista.OcultarTarjetasTradicionales(true);
            }

            RectTransform contenedorGuardado = ObtenerContenedorMecanicaGuardado();
            if (contenedorGuardado != null)
            {
                ContenedorMecanica = contenedorGuardado;
                // Colocar la capa de mecánica justo antes del botón «Intentarlo de nuevo» para nunca taparlo
                Transform btnReintentar = CapaActividad.Find("BotonIntentarloDeNuevo");
                if (btnReintentar != null)
                {
                    contenedorGuardado.SetSiblingIndex(btnReintentar.GetSiblingIndex());
                }
            }
            else
            {
                GameObject contGo = new GameObject("CapaMecanica_" + GetType().Name, typeof(RectTransform));
                contGo.transform.SetParent(CapaActividad, false);
                // Colocar la capa de mecánica justo antes del botón «Intentarlo de nuevo» para nunca taparlo
                Transform btnReintentar = CapaActividad.Find("BotonIntentarloDeNuevo");
                if (btnReintentar != null)
                {
                    contGo.transform.SetSiblingIndex(btnReintentar.GetSiblingIndex());
                }
                ContenedorMecanica = contGo.transform as RectTransform;
                ContenedorMecanica.anchorMin = Vector2.zero;
                ContenedorMecanica.anchorMax = Vector2.one;
                ContenedorMecanica.offsetMin = Vector2.zero;
                ContenedorMecanica.offsetMax = Vector2.zero;
            }

            Presenter.OnReintentoMecanica += ManejarReintento;
            Presenter.OnRondaCambiada += AlCambiarRonda;
            Presenter.OnMecanicaActivada += AlActivarTrasBienvenida;

            ConstruirMecanica();
        }

        protected virtual void OnDestroy()
        {
            if (Presenter != null)
            {
                Presenter.OnReintentoMecanica -= ManejarReintento;
                Presenter.OnRondaCambiada -= AlCambiarRonda;
                Presenter.OnMecanicaActivada -= AlActivarTrasBienvenida;
            }
        }

        private void ManejarReintento()
        {
            if (OcultarTarjetasBase && Vista != null)
            {
                Vista.OcultarTarjetasTradicionales(true);
            }
            AlReintentar();
        }

        protected abstract void ConstruirMecanica();
        protected virtual void AlReintentar() { }
        protected virtual void AlCambiarRonda(int indiceRonda) { }
        protected virtual void AlActivarTrasBienvenida() { }

        protected void CompletarReto(int indiceCorrecto = -1)
        {
            if (Presenter == null || Presenter.EstaResuelto) return;
            Presenter.ResolverPorMecanica(indiceCorrecto);
        }

        protected void ReportarError(int indiceError, string explicacionCustom = null)
        {
            if (Presenter == null || Presenter.EstaResuelto) return;
            Presenter.ReportarErrorPorMecanica(indiceError, explicacionCustom);
            if (OcultarTarjetasBase && Vista != null)
            {
                Vista.OcultarTarjetasTradicionales(true);
            }
        }

        /// <summary>
        /// Lee en voz alta la sección actual (si Lectura está activa) y sincroniza el panel
        /// lateral izquierdo de lengua de señas (si Señas está activo) con el video y subtítulo.
        /// </summary>
        protected void HablarYTraducirSeccion(string claveAudio, string sufijoVideoSenas, string nombreSeccion, string textoSeccion)
        {
            if (!string.IsNullOrWhiteSpace(claveAudio))
            {
                LocutorSeccionesJuego.HablarSeccion(Vista, claveAudio);
            }

            if (Presenter != null && RetoSeleccionView.ModoSenasActivo)
            {
                Presenter.NotificarSeccionSenas(sufijoVideoSenas, nombreSeccion, textoSeccion);
            }
        }

        /// <summary>
        /// Muestra una reacción amable del personaje guía (cara preocupada + globo de corrección),
        /// narra la explicación en voz alta y actualiza el video LSEC con la seña específica del error.
        /// </summary>
        protected void ReaccionarErrorSuave(string explicacion, string claveAudio, string sufijoVideoSenas, string nombreSeccion = "Intenta de nuevo")
        {
            if (Vista != null)
            {
                Vista.MostrarReaccionErrorMecanica(explicacion, 3.2f);
            }
            HablarYTraducirSeccion(claveAudio, sufijoVideoSenas, nombreSeccion, explicacion);
        }

        // ----- Helpers reutilizables de UI con el estilo del juego -----

        protected static Sprite CargarProp(string nombreSinExtension)
        {
            return Resources.Load<Sprite>("Mecanicas/" + nombreSinExtension);
        }

        /// <summary>
        /// Devuelve el contenedor con Mask y esquinas redondeadas (ImagenPrincipal) donde deben
        /// colocarse los elementos interactivos sobre la escena para que jamás se salgan del marco.
        /// </summary>
        protected RectTransform ObtenerTableroEscena()
        {
            RectTransform mascara = Vista != null ? Vista.ObtenerMascaraEscena() : null;
            if (mascara != null) return mascara;
            return Vista != null ? Vista.ObtenerMarcoEscena() : null;
        }

        /// <summary>
        /// Redimensiona de forma sincronizada el marco dorado (MarcoImagen), la máscara redondeada
        /// (ImagenPrincipal) y la fotografía hija (EscenaPregunta) para que la imagen llene
        /// exactamente el 100% del interior del marco dorado sin huecos ni recortes desfasados.
        /// </summary>
        protected void RedimensionarMarcoYEscena(Vector2 posMarcoTopLeft, Vector2 tamMarco, bool marcoBloqueaRaycast = false)
        {
            RectTransform marco = Vista.ObtenerMarcoContenedor();
            RectTransform mascara = Vista.ObtenerMascaraEscena();
            RectTransform foto = Vista.ObtenerMarcoEscena();

            if (marco != null)
            {
                ConfigurarTopLeft(marco, posMarcoTopLeft, tamMarco);
                Image imgMarco = marco.GetComponent<Image>();
                if (imgMarco != null) imgMarco.raycastTarget = marcoBloqueaRaycast;
            }

            Vector2 posInterior = posMarcoTopLeft + new Vector2(21f, -18f);
            Vector2 tamInterior = new Vector2(Mathf.Max(120f, tamMarco.x - 42f), Mathf.Max(80f, tamMarco.y - 36f));

            if (mascara != null && mascara != marco)
            {
                ConfigurarTopLeft(mascara, posInterior, tamInterior);
            }

            if (foto != null && foto != marco)
            {
                if (mascara != null && foto.parent == mascara)
                {
                    // Estirar EscenaPregunta al 100% de la máscara ImagenPrincipal
                    foto.anchorMin = Vector2.zero;
                    foto.anchorMax = Vector2.one;
                    foto.pivot = new Vector2(0.5f, 0.5f);
                    foto.offsetMin = Vector2.zero;
                    foto.offsetMax = Vector2.zero;
                }
                else
                {
                    ConfigurarTopLeft(foto, posInterior, tamInterior);
                }

                Image imgFoto = foto.GetComponent<Image>();
                if (imgFoto != null)
                {
                    imgFoto.preserveAspect = false;
                    imgFoto.raycastTarget = !marcoBloqueaRaycast;
                }
            }
        }

        protected static RectTransform ConfigurarTopLeft(RectTransform rect, Vector2 pos, Vector2 tamano)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = tamano;
            return rect;
        }

        protected static RectTransform ConfigurarCentroTopLeft(RectTransform rect, Vector2 centroPos, Vector2 tamano)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = centroPos;
            rect.sizeDelta = tamano;
            return rect;
        }

        /// <summary>
        /// Crea un panel vectorial con esquinas redondeadas y borde dorado uniforme (sin sprites
        /// estirados ni hojas tapando texto) para marcadores, banners, listas y tableros.
        /// </summary>
        protected RectTransform CrearPanelLimpio(RectTransform padre, string nombre, Vector2 posTopLeft, Vector2 tamano, Color? colorFondo = null)
        {
            float radio = Mathf.Min(22f, tamano.y * 0.38f);
            return RoundedRectangleGraphic.CrearPanelConBorde(
                padre,
                nombre,
                posTopLeft,
                tamano,
                colorFondo ?? CremaPanel,
                BordeDorado,
                radio,
                grosorBorde: 5f);
        }

        protected TMP_Text CrearBannerInstruccion(
            RectTransform padre,
            Vector2 posTopLeft,
            Vector2 tamano,
            string texto,
            Color? colorFondo = null,
            Color? colorTexto = null,
            string claveAudioAlTocar = null)
        {
            RectTransform rt = CrearPanelLimpio(padre, "BannerInstruccion", posTopLeft, tamano, colorFondo ?? CremaPanel);

            GameObject txtGo = new GameObject("TextoInstruccion", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(rt, false);
            RectTransform trt = txtGo.transform as RectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(24f, 8f);
            trt.offsetMax = new Vector2(-24f, -8f);

            TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
            tmp.font = Fuente;
            tmp.text = texto;
            tmp.fontSize = 23f;
            tmp.fontSizeMin = 15f;
            tmp.fontSizeMax = 23f;
            tmp.enableAutoSizing = true;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = colorTexto ?? TintaOscura;
            tmp.raycastTarget = false;

            if (!string.IsNullOrWhiteSpace(claveAudioAlTocar))
            {
                RoundedRectangleGraphic g = rt.GetComponent<RoundedRectangleGraphic>();
                if (g != null) g.raycastTarget = true;
                Button btn = rt.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                string clave = claveAudioAlTocar;
                btn.onClick.AddListener(() => HablarYTraducirSeccion(clave, null, "Instrucción", tmp.text));
            }

            return tmp;
        }

        protected GameObject CrearTarjetaInteractiva(
            RectTransform padre,
            string nombre,
            Vector2 centroTopLeft,
            Vector2 tamano,
            Sprite ilustracion,
            string etiquetaOpcional,
            out Image haloSeleccion)
        {
            GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(padre, false);
            ConfigurarCentroTopLeft(go.transform as RectTransform, centroTopLeft, tamano);

            Image fondo = go.GetComponent<Image>();
            Sprite spriteTarjeta = Resources.Load<Sprite>("UI/Sprites/TarjetaRespuesta");
            fondo.sprite = spriteTarjeta;
            fondo.color = Color.white;
            fondo.type = spriteTarjeta != null ? Image.Type.Sliced : Image.Type.Simple;
            fondo.raycastTarget = true;

            // Halo dorado al seleccionar por toque
            GameObject haloGo = new GameObject("HaloSeleccion", typeof(RectTransform), typeof(Image));
            haloGo.transform.SetParent(go.transform, false);
            RectTransform hrt = haloGo.transform as RectTransform;
            hrt.anchorMin = Vector2.zero;
            hrt.anchorMax = Vector2.one;
            hrt.offsetMin = new Vector2(-10f, -10f);
            hrt.offsetMax = new Vector2(10f, 10f);
            haloSeleccion = haloGo.GetComponent<Image>();
            haloSeleccion.sprite = Resources.Load<Sprite>("UI/Sprites/BrilloSeleccion");
            haloSeleccion.color = new Color(1f, 0.90f, 0.25f, 0.92f);
            haloSeleccion.raycastTarget = false;
            haloGo.SetActive(false);

            bool tieneEtiqueta = !string.IsNullOrWhiteSpace(etiquetaOpcional);
            GameObject imgGo = new GameObject("Ilustracion", typeof(RectTransform), typeof(Image));
            imgGo.transform.SetParent(go.transform, false);
            RectTransform irt = imgGo.transform as RectTransform;
            irt.anchorMin = new Vector2(0.08f, tieneEtiqueta ? 0.24f : 0.08f);
            irt.anchorMax = new Vector2(0.92f, 0.92f);
            irt.offsetMin = Vector2.zero;
            irt.offsetMax = Vector2.zero;

            Image img = imgGo.GetComponent<Image>();
            img.sprite = ilustracion;
            img.preserveAspect = true;
            img.raycastTarget = false;

            if (tieneEtiqueta)
            {
                GameObject lblGo = new GameObject("Etiqueta", typeof(RectTransform), typeof(TextMeshProUGUI));
                lblGo.transform.SetParent(go.transform, false);
                RectTransform lrt = lblGo.transform as RectTransform;
                lrt.anchorMin = new Vector2(0.06f, 0.04f);
                lrt.anchorMax = new Vector2(0.94f, 0.23f);
                lrt.offsetMin = Vector2.zero;
                lrt.offsetMax = Vector2.zero;

                TextMeshProUGUI tmp = lblGo.GetComponent<TextMeshProUGUI>();
                tmp.font = Fuente;
                tmp.text = etiquetaOpcional;
                tmp.fontSize = 21f;
                tmp.fontSizeMin = 14f;
                tmp.fontSizeMax = 21f;
                tmp.enableAutoSizing = true;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = TintaOscura;
                tmp.raycastTarget = false;
            }

            return go;
        }
    }
}
