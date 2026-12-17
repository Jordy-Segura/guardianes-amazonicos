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
        protected RetoSeleccionView Vista { get; private set; }
        protected RetoSeleccionConfiguracion Configuracion => Presenter != null ? Presenter.Configuracion : null;
        protected RectTransform CapaActividad { get; private set; }
        protected RectTransform ContenedorMecanica { get; private set; }
        protected EfectosAmbienteSelva Efectos { get; private set; }
        protected TMP_FontAsset Fuente { get; private set; }

        private bool _inicializada;

        protected virtual bool OcultarTarjetasBase => true;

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

        // ----- Helpers reutilizables de UI con el estilo del juego -----

        protected static Sprite CargarProp(string nombreSinExtension)
        {
            return Resources.Load<Sprite>("Mecanicas/" + nombreSinExtension);
        }

        /// <summary>
        /// Redimensiona de forma sincronizada el marco dorado exterior (MarcoImagen) y su
        /// ilustración interior (ImagenPrincipal). Desactiva preserveAspect en la foto cuando
        /// el marco respeta la relación 16:9 para eliminar por completo los huecos vacíos.
        /// </summary>
        protected void RedimensionarMarcoYEscena(Vector2 posMarcoTopLeft, Vector2 tamMarco, bool marcoBloqueaRaycast = false)
        {
            RectTransform marco = Vista.ObtenerMarcoContenedor();
            RectTransform imagen = Vista.ObtenerMarcoEscena();
            if (marco != null)
            {
                ConfigurarTopLeft(marco, posMarcoTopLeft, tamMarco);
                Image imgMarco = marco.GetComponent<Image>();
                if (imgMarco != null) imgMarco.raycastTarget = marcoBloqueaRaycast;
            }

            if (imagen != null && imagen != marco && marco != null && imagen.parent == marco.parent)
            {
                ConfigurarTopLeft(
                    imagen,
                    posMarcoTopLeft + new Vector2(21f, -18f),
                    new Vector2(Mathf.Max(120f, tamMarco.x - 42f), Mathf.Max(80f, tamMarco.y - 36f)));
                Image imgEscena = imagen.GetComponent<Image>();
                if (imgEscena != null)
                {
                    imgEscena.preserveAspect = false;
                    imgEscena.raycastTarget = !marcoBloqueaRaycast;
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
        /// Crea un panel limpio con el borde dorado oficial del juego (sin hojas laterales
        /// que tapen el texto) para marcadores, listas de misiones y tableros.
        /// </summary>
        protected RectTransform CrearPanelLimpio(RectTransform padre, string nombre, Vector2 posTopLeft, Vector2 tamano, Color? colorFondo = null)
        {
            GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(padre, false);
            RectTransform rt = ConfigurarTopLeft(go.transform as RectTransform, posTopLeft, tamano);

            Image bg = go.GetComponent<Image>();
            Sprite spriteLimpio = Resources.Load<Sprite>("UI/Sprites/TarjetaRespuesta");
            bg.sprite = spriteLimpio;
            bg.type = spriteLimpio != null ? Image.Type.Sliced : Image.Type.Simple;
            bg.color = colorFondo ?? CremaPanel;
            bg.raycastTarget = false;
            return rt;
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

            if (!string.IsNullOrWhiteSpace(claveAudioAlTocar))
            {
                Image bg = rt.GetComponent<Image>();
                if (bg != null) bg.raycastTarget = true;
                Button btn = rt.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                string clave = claveAudioAlTocar;
                btn.onClick.AddListener(() => LocutorSeccionesJuego.HablarSeccion(Vista, clave));
            }

            GameObject txtGo = new GameObject("TextoInstruccion", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(rt, false);
            RectTransform trt = txtGo.transform as RectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(26f, 8f);
            trt.offsetMax = new Vector2(-26f, -8f);

            TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
            tmp.font = Fuente;
            tmp.text = texto;
            tmp.fontSize = 24f;
            tmp.fontSizeMin = 16f;
            tmp.fontSizeMax = 24f;
            tmp.enableAutoSizing = true;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = colorTexto ?? TintaOscura;
            tmp.raycastTarget = false;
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
