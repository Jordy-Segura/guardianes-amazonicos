using System.Collections.Generic;
using GuardianesAmazonicos.Presenters;
using GuardianesAmazonicos.Views;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views.Mecanicas
{
    /// <summary>
    /// Interacción de Dilan para Nivel 2 · Escena 2 (HU-14: Hogar del Guacamayo).
    /// Encuadrada en la zona derecha [856..1806] para nunca tapar el personaje guía,
    /// el panel lateral LSEC ni la ilustración superior, con estilo oficial y fuente unificada.
    /// </summary>
    public sealed class MecanicaHU14UnirHogar : MonoBehaviour
    {
        private PresenterRetoBase _presenter;
        private RetoSeleccionView _vista;
        private TMP_FontAsset _fuente;
        private RectTransform _tablero;
        private Button _origen;
        private Image _linea;
        private TMP_Text _banner;
        private bool _resuelto;

        private void Start()
        {
            _presenter = GetComponent<PresenterRetoBase>() ?? FindAnyObjectByType<PresenterRetoBase>();
            _vista = GetComponent<RetoSeleccionView>() ?? FindAnyObjectByType<RetoSeleccionView>();
            if (_presenter == null || _vista == null) return;

            _vista.OcultarTarjetasTradicionales(true);
            _fuente = EstiloInterfazJuego.ResolverFuenteOficial(
                _presenter.Configuracion != null ? _presenter.Configuracion.Fuente : null);

            RectTransform capa = _vista.ObtenerCapaActividad();
            CrearInterfaz(capa);
        }

        private void CrearInterfaz(RectTransform capa)
        {
            _tablero = RoundedRectangleGraphic.CrearPanelConBorde(
                capa,
                "TableroHU14UnirHogar",
                new Vector2(856f, -636f),
                new Vector2(950f, 368f),
                new Color(1f, 0.985f, 0.93f, 0.96f),
                new Color(0.95f, 0.72f, 0.14f, 1f),
                radio: 22f,
                grosorBorde: 5f);

            Transform btnReintentar = capa.Find("BotonIntentarloDeNuevo");
            if (btnReintentar != null) _tablero.SetSiblingIndex(btnReintentar.GetSiblingIndex());

            _banner = CrearTexto(
                _tablero,
                "InstruccionMecanica",
                "Une el Guacamayo con su hogar: toca el Guacamayo y luego el árbol.",
                new Vector2(24f, -14f),
                new Vector2(902f, 54f),
                23f,
                EstiloInterfazJuego.TintaOscura);
            HacerBannerInteractivo(_banner, () =>
            {
                if (_presenter != null && _presenter.Configuracion != null && RetoSeleccionView.ModoLecturaActivo && _vista != null)
                {
                    _vista.ReproducirAudio(_presenter.Configuracion.AudioLectura);
                }
                if (_presenter != null && RetoSeleccionView.ModoSenasActivo)
                {
                    _presenter.NotificarSeccionSenas(null, "Instrucción", _banner != null ? _banner.text : string.Empty);
                }
            });

            Sprite[] sprites = _presenter.Configuracion != null ? _presenter.Configuracion.ImagenesOpciones : null;
            Sprite spArbol = sprites != null && sprites.Length > 0 ? sprites[0] : null;
            Sprite spDistractor = sprites != null && sprites.Length > 1 ? sprites[1] : null;
            Sprite spGuacamayo = _presenter.Configuracion != null ? _presenter.Configuracion.ImagenEscena : null;

            Button ave = CrearTarjeta(_tablero, "Guacamayo", "Guacamayo", spGuacamayo, new Vector2(40f, -84f), new Vector2(290f, 250f));
            Button arbol = CrearTarjeta(_tablero, "ArbolHogar", "Árbol: su hogar", spArbol, new Vector2(620f, -84f), new Vector2(290f, 118f));
            Button distractor = CrearTarjeta(_tablero, "JaulaDistractor", "Jaula", spDistractor, new Vector2(620f, -216f), new Vector2(290f, 118f));

            ave.onClick.AddListener(() => Seleccionar(ave));
            arbol.onClick.AddListener(() =>
            {
                if (_resuelto) return;
                if (_origen == ave) Resolver(ave, arbol);
                else MostrarGuia("Primero toca al Guacamayo de la izquierda.", "hu14_primero_ave", null, "Guía");
            });
            distractor.onClick.AddListener(() =>
            {
                if (_resuelto) return;
                MostrarError("La jaula encierra al guacamayo. Su hogar natural está en los árboles.", "hu14_err_jaula", "error", "Corrección");
            });
        }

        private void Seleccionar(Button boton)
        {
            if (_resuelto) return;
            _origen = boton;
            Transform relleno = boton.transform.Find("Relleno");
            RoundedRectangleGraphic g = relleno != null ? relleno.GetComponent<RoundedRectangleGraphic>() : null;
            if (g != null) g.color = new Color(1f, 0.92f, 0.56f, 1f);
            MostrarGuia("¡Muy bien! Ahora toca el árbol donde vive el Guacamayo.", "hu14_sel_guacamayo", null, "Guacamayo elegido");
        }

        private void Resolver(Button origen, Button destino)
        {
            if (_resuelto) return;
            _resuelto = true;
            DibujarLinea(origen.transform as RectTransform, destino.transform as RectTransform);
            Transform relleno = destino.transform.Find("Relleno");
            RoundedRectangleGraphic g = relleno != null ? relleno.GetComponent<RoundedRectangleGraphic>() : null;
            if (g != null) g.color = new Color(0.84f, 0.98f, 0.80f, 1f);
            if (_banner != null) _banner.text = "¡Muy bien! El Guacamayo vive libre entre las ramas de los árboles.";
            _presenter.ResolverPorMecanica(_presenter.Configuracion != null ? _presenter.Configuracion.IndiceCorrecto : 0);
        }

        private void DibujarLinea(RectTransform a, RectTransform b)
        {
            if (_linea != null) Destroy(_linea.gameObject);
            GameObject go = new GameObject("LineaGuacamayo", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_tablero, false);
            RectTransform r = go.GetComponent<RectTransform>();
            r.anchorMin = new Vector2(0f, 1f);
            r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0.5f, 0.5f);

            Vector2 p1 = new Vector2(a.anchoredPosition.x + a.sizeDelta.x, a.anchoredPosition.y - a.sizeDelta.y * 0.5f);
            Vector2 p2 = new Vector2(b.anchoredPosition.x, b.anchoredPosition.y - b.sizeDelta.y * 0.5f);
            Vector2 d = p2 - p1;
            r.anchoredPosition = (p1 + p2) * 0.5f;
            r.sizeDelta = new Vector2(d.magnitude, 12f);
            r.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);

            _linea = go.GetComponent<Image>();
            _linea.color = new Color(0.18f, 0.76f, 0.28f, 0.96f);
            _linea.raycastTarget = false;
        }

        private Button CrearTarjeta(RectTransform padre, string nombre, string etiqueta, Sprite sprite, Vector2 posTopLeft, Vector2 tam)
        {
            RectTransform r = RoundedRectangleGraphic.CrearPanelConBorde(
                padre,
                nombre,
                posTopLeft,
                tam,
                new Color(1f, 0.992f, 0.955f, 1f),
                new Color(0.95f, 0.72f, 0.14f, 1f),
                radio: 18f,
                grosorBorde: 4f);

            RoundedRectangleGraphic g = r.GetComponent<RoundedRectangleGraphic>();
            if (g != null) g.raycastTarget = true;
            Button b = r.gameObject.AddComponent<Button>();
            b.targetGraphic = g;

            if (sprite != null)
            {
                GameObject imgGo = new GameObject("Foto", typeof(RectTransform), typeof(Image));
                imgGo.transform.SetParent(r, false);
                RectTransform irt = imgGo.transform as RectTransform;
                bool alta = tam.y > 160f;
                irt.anchorMin = alta ? new Vector2(0.08f, 0.24f) : new Vector2(0.05f, 0.12f);
                irt.anchorMax = alta ? new Vector2(0.92f, 0.92f) : new Vector2(0.42f, 0.88f);
                irt.offsetMin = Vector2.zero;
                irt.offsetMax = Vector2.zero;
                Image img = imgGo.GetComponent<Image>();
                img.sprite = sprite;
                img.preserveAspect = true;
                img.raycastTarget = false;

                GameObject txtGo = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
                txtGo.transform.SetParent(r, false);
                RectTransform trt = txtGo.transform as RectTransform;
                trt.anchorMin = alta ? new Vector2(0.06f, 0.04f) : new Vector2(0.44f, 0.10f);
                trt.anchorMax = alta ? new Vector2(0.94f, 0.22f) : new Vector2(0.95f, 0.90f);
                trt.offsetMin = Vector2.zero;
                trt.offsetMax = Vector2.zero;
                TextMeshProUGUI t = txtGo.GetComponent<TextMeshProUGUI>();
                t.font = _fuente;
                t.text = etiqueta;
                t.fontSize = 22f;
                t.fontSizeMin = 15f;
                t.fontSizeMax = 22f;
                t.enableAutoSizing = true;
                t.fontStyle = FontStyles.Bold;
                t.alignment = TextAlignmentOptions.Center;
                t.color = EstiloInterfazJuego.TintaOscura;
                t.raycastTarget = false;
            }
            else
            {
                CrearTexto(r, "Texto", etiqueta, new Vector2(12f, -8f), new Vector2(tam.x - 24f, tam.y - 16f), 24f, EstiloInterfazJuego.TintaOscura);
            }

            return b;
        }

        private void MostrarGuia(string texto, string claveAudio, string sufijoSenas, string seccionSenas)
        {
            if (_banner != null) _banner.text = texto;
            LocutorSeccionesJuego.HablarSeccion(_vista, claveAudio);
            if (_presenter != null && RetoSeleccionView.ModoSenasActivo)
            {
                _presenter.NotificarSeccionSenas(sufijoSenas, seccionSenas, texto);
            }
        }

        private void MostrarError(string texto, string claveAudio, string sufijoSenas, string seccionSenas)
        {
            if (_banner != null) _banner.text = texto;
            if (_vista != null) _vista.MostrarReaccionErrorMecanica(texto, 2.8f);
            AudioClip respaldo = _presenter != null && _presenter.Configuracion != null
                ? _presenter.Configuracion.ObtenerAudioCorreccion(1)
                : null;
            LocutorSeccionesJuego.HablarSiempreSiLectura(_vista, claveAudio, respaldo);
            if (_presenter != null && RetoSeleccionView.ModoSenasActivo)
            {
                _presenter.NotificarSeccionSenas(sufijoSenas, seccionSenas, texto);
            }
        }

        private static void HacerBannerInteractivo(TMP_Text texto, UnityEngine.Events.UnityAction alTocar)
        {
            if (texto == null || alTocar == null) return;
            texto.raycastTarget = true;
            Button btn = texto.gameObject.GetComponent<Button>() ?? texto.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(alTocar);
        }

        private TMP_Text CrearTexto(RectTransform padre, string nombre, string texto, Vector2 posTopLeft, Vector2 tam, float size, Color color)
        {
            GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(padre, false);
            RectTransform r = go.GetComponent<RectTransform>();
            r.anchorMin = new Vector2(0f, 1f);
            r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = posTopLeft;
            r.sizeDelta = tam;
            TMP_Text t = go.GetComponent<TMP_Text>();
            t.font = _fuente;
            t.text = texto;
            t.fontSize = size;
            t.fontSizeMin = 15f;
            t.fontSizeMax = size;
            t.enableAutoSizing = true;
            t.fontStyle = FontStyles.Bold;
            t.alignment = TextAlignmentOptions.Center;
            t.color = color;
            t.raycastTarget = false;
            return t;
        }
    }

    /// <summary>
    /// Interacción de Dilan para Nivel 2 · Escena 6 (HU-18: Clasificar basura).
    /// Encuadrada en la zona derecha [856..1806] con drag & drop corregido (blocksRaycasts=false
    /// al arrastrar + detección por rectángulo) y soporte accesible por toque.
    /// </summary>
    public sealed class MecanicaHU18ClasificarBasura : MonoBehaviour
    {
        private PresenterRetoBase _presenter;
        private RetoSeleccionView _vista;
        private TMP_FontAsset _fuente;
        private RectTransform _tablero;
        private TMP_Text _banner;
        private int _correctas;
        private bool _resuelto;
        private Draggable _seleccionadoToque;
        private readonly List<Draggable> _items = new List<Draggable>();
        private readonly List<DropZone> _zonas = new List<DropZone>();

        private void Start()
        {
            _presenter = GetComponent<PresenterRetoBase>() ?? FindAnyObjectByType<PresenterRetoBase>();
            _vista = GetComponent<RetoSeleccionView>() ?? FindAnyObjectByType<RetoSeleccionView>();
            if (_presenter == null || _vista == null) return;

            _vista.OcultarTarjetasTradicionales(true);
            _fuente = EstiloInterfazJuego.ResolverFuenteOficial(
                _presenter.Configuracion != null ? _presenter.Configuracion.Fuente : null);

            RectTransform capa = _vista.ObtenerCapaActividad();
            _tablero = RoundedRectangleGraphic.CrearPanelConBorde(
                capa,
                "TableroHU18Basura",
                new Vector2(856f, -636f),
                new Vector2(950f, 368f),
                new Color(1f, 0.985f, 0.93f, 0.96f),
                new Color(0.95f, 0.72f, 0.14f, 1f),
                radio: 22f,
                grosorBorde: 5f);

            Transform btnReintentar = capa.Find("BotonIntentarloDeNuevo");
            if (btnReintentar != null) _tablero.SetSiblingIndex(btnReintentar.GetSiblingIndex());

            _banner = CrearTexto(
                _tablero,
                "Arrastra (o toca) cada residuo y llévalo al recipiente correcto.",
                new Vector2(24f, -12f),
                new Vector2(902f, 48f),
                22f,
                EstiloInterfazJuego.TintaOscura);
            if (_banner != null)
            {
                _banner.raycastTarget = true;
                Button btnBanner = _banner.gameObject.AddComponent<Button>();
                btnBanner.transition = Selectable.Transition.None;
                btnBanner.onClick.AddListener(() =>
                {
                    if (_presenter != null && _presenter.Configuracion != null && RetoSeleccionView.ModoLecturaActivo && _vista != null)
                    {
                        _vista.ReproducirAudio(_presenter.Configuracion.AudioLectura);
                    }
                    if (_presenter != null && RetoSeleccionView.ModoSenasActivo)
                    {
                        _presenter.NotificarSeccionSenas(null, "Instrucción", _banner.text);
                    }
                });
            }

            CrearDestino(_tablero, "Orgánico", new Vector2(110f, -222f), 0, new Color(0.20f, 0.62f, 0.28f, 1f));
            CrearDestino(_tablero, "Reciclable", new Vector2(530f, -222f), 1, new Color(0.16f, 0.52f, 0.86f, 1f));

            CrearItem(_tablero, "Botella", "hu18_sel_botella", new Vector2(92f, -78f), 1, new Color(0.76f, 0.91f, 1f, 1f), "Mecanicas/prop_rio_botella");
            CrearItem(_tablero, "Hoja", "hu18_sel_hoja", new Vector2(368f, -78f), 0, new Color(0.80f, 0.96f, 0.78f, 1f), "Mecanicas/prop_rio_hoja");
            CrearItem(_tablero, "Lata", "hu18_sel_lata", new Vector2(644f, -78f), 1, new Color(0.92f, 0.92f, 0.96f, 1f), "Mecanicas/prop_rio_lata");
        }

        private void CrearDestino(RectTransform p, string txt, Vector2 posTopLeft, int tipo, Color color)
        {
            RectTransform r = RoundedRectangleGraphic.CrearPanelConBorde(
                p,
                "Destino_" + txt,
                posTopLeft,
                new Vector2(310f, 122f),
                color,
                new Color(0.08f, 0.28f, 0.14f, 0.85f),
                radio: 18f,
                grosorBorde: 4f);

            RoundedRectangleGraphic g = r.GetComponent<RoundedRectangleGraphic>();
            if (g != null) g.raycastTarget = true;

            CrearTexto(r, txt, new Vector2(16f, -12f), new Vector2(278f, 98f), 28f, Color.white);

            DropZone dz = r.gameObject.AddComponent<DropZone>();
            dz.Tipo = tipo;
            dz.Rect = r;
            _zonas.Add(dz);

            Button btn = r.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() =>
            {
                if (_resuelto || _seleccionadoToque == null) return;
                Draggable item = _seleccionadoToque;
                LimpiarSeleccionToque();
                Soltar(item, tipo);
            });
        }

        private void CrearItem(RectTransform p, string txt, string claveAudio, Vector2 posTopLeft, int tipo, Color color, string rutaSprite)
        {
            RectTransform r = RoundedRectangleGraphic.CrearPanelConBorde(
                p,
                "Residuo_" + txt,
                posTopLeft,
                new Vector2(214f, 114f),
                color,
                new Color(0.92f, 0.70f, 0.16f, 1f),
                radio: 16f,
                grosorBorde: 4f);

            RoundedRectangleGraphic g = r.GetComponent<RoundedRectangleGraphic>();
            if (g != null) g.raycastTarget = true;

            r.gameObject.AddComponent<CanvasGroup>();

            Sprite sp = Resources.Load<Sprite>(rutaSprite);
            if (sp != null)
            {
                GameObject imgGo = new GameObject("Icono", typeof(RectTransform), typeof(Image));
                imgGo.transform.SetParent(r, false);
                RectTransform irt = imgGo.transform as RectTransform;
                irt.anchorMin = new Vector2(0.06f, 0.14f);
                irt.anchorMax = new Vector2(0.42f, 0.86f);
                irt.offsetMin = Vector2.zero;
                irt.offsetMax = Vector2.zero;
                Image img = imgGo.GetComponent<Image>();
                img.sprite = sp;
                img.preserveAspect = true;
                img.raycastTarget = false;

                CrearTexto(r, txt, new Vector2(92f, -14f), new Vector2(114f, 86f), 22f, EstiloInterfazJuego.TintaOscura);
            }
            else
            {
                CrearTexto(r, txt, new Vector2(12f, -14f), new Vector2(190f, 86f), 24f, EstiloInterfazJuego.TintaOscura);
            }

            Draggable d = r.gameObject.AddComponent<Draggable>();
            d.Tipo = tipo;
            d.Nombre = txt;
            d.ClaveAudio = claveAudio;
            d.Owner = this;
            _items.Add(d);
        }

        internal void AnunciarInicioArrastre(Draggable item)
        {
            if (_resuelto || item == null) return;
            LimpiarSeleccionToque();
            string msg = "Arrastra " + item.Nombre + " al recipiente correcto: Orgánico o Reciclable.";
            if (_banner != null) _banner.text = msg;
            LocutorSeccionesJuego.HablarSeccion(_vista, item.ClaveAudio);
            if (_presenter != null && RetoSeleccionView.ModoSenasActivo)
            {
                _presenter.NotificarSeccionSenas(null, "Clasificar " + item.Nombre, msg);
            }
        }

        internal void SeleccionarPorToque(Draggable item)
        {
            if (_resuelto || item == null) return;
            LimpiarSeleccionToque();
            _seleccionadoToque = item;
            item.transform.localScale = Vector3.one * 1.08f;
            string msg = "Elegiste " + item.Nombre + ". Toca el recipiente correcto: Orgánico o Reciclable.";
            if (_banner != null) _banner.text = msg;
            LocutorSeccionesJuego.HablarSeccion(_vista, item.ClaveAudio);
            if (_presenter != null && RetoSeleccionView.ModoSenasActivo)
            {
                _presenter.NotificarSeccionSenas(null, "Residuo elegido", msg);
            }
        }

        private void LimpiarSeleccionToque()
        {
            if (_seleccionadoToque != null)
            {
                _seleccionadoToque.transform.localScale = Vector3.one;
                _seleccionadoToque = null;
            }
        }

        internal DropZone BuscarZonaEnPunto(Vector2 posPantalla, Camera cam)
        {
            for (int i = 0; i < _zonas.Count; i++)
            {
                DropZone z = _zonas[i];
                if (z != null && z.Rect != null && RectTransformUtility.RectangleContainsScreenPoint(z.Rect, posPantalla, cam))
                {
                    return z;
                }
            }
            return null;
        }

        internal void Soltar(Draggable item, int tipo)
        {
            if (_resuelto || item == null) return;
            if (item.Tipo != tipo)
            {
                item.ResetPosition();
                string msg = "Ese residuo va en otro recipiente. Intenta de nuevo.";
                if (_banner != null) _banner.text = msg;
                if (_vista != null) _vista.MostrarReaccionErrorMecanica(msg, 2.6f);
                AudioClip respaldo = _presenter != null && _presenter.Configuracion != null
                    ? _presenter.Configuracion.ObtenerAudioCorreccion(1)
                    : null;
                LocutorSeccionesJuego.HablarSiempreSiLectura(_vista, "hu18_err", respaldo);
                if (_presenter != null && RetoSeleccionView.ModoSenasActivo)
                {
                    _presenter.NotificarSeccionSenas("error", "Intenta de nuevo", msg);
                }
                return;
            }

            item.gameObject.SetActive(false);
            _correctas++;
            if (_correctas >= 3)
            {
                _resuelto = true;
                string ok = "¡Excelente! Clasificaste todos los residuos y dejaste la selva limpia.";
                if (_banner != null) _banner.text = ok;
                _presenter.ResolverPorMecanica(_presenter.Configuracion != null ? _presenter.Configuracion.IndiceCorrecto : 0);
            }
            else
            {
                int faltan = 3 - _correctas;
                string msg = "¡Muy bien! " + (faltan == 1 ? "Solo falta 1 residuo por clasificar." : "Faltan " + faltan + " residuos.");
                if (_banner != null) _banner.text = msg;
                LocutorSeccionesJuego.HablarSeccion(_vista, _correctas == 1 ? "hu18_ok_1" : "hu18_ok_2");
                if (_presenter != null && RetoSeleccionView.ModoSenasActivo)
                {
                    _presenter.NotificarSeccionSenas(null, "Residuos (" + _correctas + "/3)", msg);
                }
            }
        }

        private TMP_Text CrearTexto(RectTransform p, string txt, Vector2 posTopLeft, Vector2 tam, float size, Color color)
        {
            GameObject g = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
            g.transform.SetParent(p, false);
            RectTransform r = g.GetComponent<RectTransform>();
            r.anchorMin = new Vector2(0f, 1f);
            r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = posTopLeft;
            r.sizeDelta = tam;
            TMP_Text t = g.GetComponent<TMP_Text>();
            t.font = _fuente;
            t.text = txt;
            t.fontSize = size;
            t.fontSizeMin = 15f;
            t.fontSizeMax = size;
            t.enableAutoSizing = true;
            t.fontStyle = FontStyles.Bold;
            t.alignment = TextAlignmentOptions.Center;
            t.color = color;
            t.raycastTarget = false;
            return t;
        }

        internal sealed class Draggable : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
        {
            public int Tipo;
            public string Nombre;
            public string ClaveAudio;
            public MecanicaHU18ClasificarBasura Owner;
            private Vector2 _origin;
            private RectTransform _r;
            private CanvasGroup _cg;
            private bool _arrastrando;

            private void Awake()
            {
                _r = transform as RectTransform;
                _origin = _r.anchoredPosition;
                _cg = GetComponent<CanvasGroup>();
            }

            public void OnPointerClick(PointerEventData e)
            {
                if (_arrastrando) return;
                Owner?.SeleccionarPorToque(this);
            }

            public void OnBeginDrag(PointerEventData e)
            {
                _arrastrando = true;
                if (_cg != null)
                {
                    _cg.blocksRaycasts = false;
                    _cg.alpha = 0.88f;
                }
                transform.SetAsLastSibling();
                Owner?.AnunciarInicioArrastre(this);
            }

            public void OnDrag(PointerEventData e)
            {
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_r.parent as RectTransform, e.position, e.pressEventCamera, out Vector2 p))
                {
                    _r.anchoredPosition = p - new Vector2(_r.sizeDelta.x * 0.5f, -_r.sizeDelta.y * 0.5f);
                }
            }

            public void OnEndDrag(PointerEventData e)
            {
                _arrastrando = false;
                if (_cg != null)
                {
                    _cg.blocksRaycasts = true;
                    _cg.alpha = 1f;
                }

                DropZone z = Owner != null ? Owner.BuscarZonaEnPunto(e.position, e.pressEventCamera) : null;
                if (z != null) Owner.Soltar(this, z.Tipo);
                else ResetPosition();
            }

            public void ResetPosition()
            {
                _r.anchoredPosition = _origin;
                transform.localScale = Vector3.one;
            }
        }

        internal sealed class DropZone : MonoBehaviour
        {
            public int Tipo;
            public RectTransform Rect;
        }
    }
}
