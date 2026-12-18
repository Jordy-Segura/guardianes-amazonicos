using System.Collections.Generic;
using GuardianesAmazonicos.Presenters;
using GuardianesAmazonicos.Views;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views.Mecanicas
{
    /// Interacciones específicas de Dilan para las escenas 2 y 6 del Nivel 2.
    /// La mecánica conserva el presenter para que la resolución registre progreso.
    public sealed class MecanicaHU14UnirHogar : MonoBehaviour
    {
        private PresenterRetoBase _presenter;
        private RetoSeleccionView _vista;
        private TMP_FontAsset _fuente;
        private RectTransform _capa;
        private RectTransform _panel;
        private RectTransform _capaLineas;
        private RectTransform _guacamayoRect;
        private RectTransform _encabezado;
        private TMP_Text _textoInstruccion;
        private Sprite[] _spritesHabitat;
        private Button _guacamayo;
        private readonly List<Button> _opciones = new List<Button>();
        private bool _origenSeleccionado;
        private bool _conectando;
        private bool _resuelto;
        private int _ultimoError = -1;

        private void Start() => StartCoroutine(InicializarCuandoLaVistaEsteLista());

        private void OnDestroy()
        {
            if (_vista != null) _vista.OnLecturaSolicitada -= ReproducirAudioEstadoMecanica;
        }

        private System.Collections.IEnumerator InicializarCuandoLaVistaEsteLista()
        {
            for (int intento = 0; intento < 30; intento++)
            {
                _presenter = GetComponent<PresenterRetoBase>() ?? FindAnyObjectByType<PresenterRetoBase>();
                _vista = GetComponent<RetoSeleccionView>() ?? FindAnyObjectByType<RetoSeleccionView>();
                if (_presenter != null && _vista != null && _vista.ObtenerCapaActividad() != null) break;
                yield return null;
            }
            if (_presenter == null || _vista == null || _vista.ObtenerCapaActividad() == null) yield break;
            _vista.OcultarTarjetasTradicionales(true);
            _vista.OnLecturaSolicitada += ReproducirAudioEstadoMecanica;
            _fuente = EstiloInterfazJuego.ResolverFuenteOficial(_presenter.Configuracion.Fuente);
            OcultarIlustracionEscena();
            CargarHabitats();
            _capa = _vista.ObtenerCapaActividad();
            HabilitarInteraccion(_capa);
            CrearInterfaz();
        }

        private void CrearInterfaz()
        {
            TMP_Text pregunta = _vista.ObtenerTextoPregunta();
            if (pregunta != null) pregunta.text = "Ayuda al Guacamayo a llegar a su hogar.";

            _panel = CrearPanel(_capa, new Vector2(1370f, -570f), new Vector2(1060f, 660f));
            _capaLineas = CrearCapaLineas(_panel);
            CrearEncabezado(_capa, "¡Une el Guacamayo con su hogar!", new Vector2(1370f, -300f), new Vector2(920f, 58f));
            _encabezado = _capa.Find("EncabezadoHU14") as RectTransform;
            _textoInstruccion = CrearTextoTopLeft(_capa, "InstruccionHU14", "Toca primero el Guacamayo y luego el lugar donde vive.", new Vector2(1370f, -380f), new Vector2(950f, 52f), 26f);

            _guacamayo = CrearBoton(_capa, "Guacamayo", new Vector2(1370f, -505f), new Vector2(300f, 175f), new Color(1f, .98f, .90f));
            Ilustrar(_guacamayo, SpriteRespuesta(0), new Vector2(.08f, .28f), new Vector2(.92f, .92f));
            _guacamayoRect = _guacamayo.transform as RectTransform;

            string[] nombres = { "1 · Árbol", "2 · Río", "3 · Piedra" };
            float[] posicionesX = { 1010f, 1370f, 1730f };
            for (int i = 0; i < nombres.Length; i++)
            {
                Button opcion = CrearBoton(_capa, nombres[i], new Vector2(posicionesX[i], -755f), new Vector2(300f, 230f), new Color(1f, .98f, .90f));
                Ilustrar(opcion, Habitat(i), new Vector2(.08f, .27f), new Vector2(.92f, .95f));
                _opciones.Add(opcion);
            }
        }

        private void Update()
        {
            if (_resuelto || _conectando || Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;
            Vector2 punto = Mouse.current.position.ReadValue();
            if (_guacamayoRect != null && ContienePunto(_guacamayoRect, punto))
            {
                SeleccionarGuacamayo();
                return;
            }
            for (int i = _opciones.Count - 1; i >= 0; i--)
            {
                Button opcion = _opciones[i];
                if (opcion != null && ContienePunto(opcion.transform as RectTransform, punto))
                {
                    ElegirHogar(i);
                    return;
                }
            }
        }

        private void SeleccionarGuacamayo()
        {
            _origenSeleccionado = true;
            _ultimoError = -1;
            CambiarBorde(_guacamayo, new Color(.10f, .62f, .28f));
            if (_textoInstruccion != null) _textoInstruccion.text = "¡Muy bien! Ahora toca el hogar correcto.";
            _vista.MostrarMensajeMecanicaPersistente("¡Ayuda al Guacamayo! Toca el lugar donde vive.", false);
            if (RetoSeleccionView.ModoLecturaActivo)
                LocutorSeccionesJuego.HablarSiempreSiLectura(_vista, "hu14_sel_guacamayo", _presenter.Configuracion.AudioPista);
        }

        private void ElegirHogar(int indice)
        {
            if (!_origenSeleccionado)
            {
                if (_textoInstruccion != null) _textoInstruccion.text = "Primero toca al Guacamayo para comenzar.";
                _vista.MostrarMensajeMecanicaPersistente("Primero toca al Guacamayo y luego elige su hogar.", false);
                LocutorSeccionesJuego.HablarSeccion(_vista, "hu14_primero_ave");
                return;
            }
            Button destino = _opciones[indice];
            bool correcta = indice == 0;
            _conectando = true;
            _ultimoError = correcta ? -1 : indice;
            CambiarBorde(destino, correcta ? new Color(.10f, .62f, .28f) : new Color(.88f, .24f, .20f));
            StartCoroutine(AnimarConexion(destino, indice, correcta));
        }

        private System.Collections.IEnumerator AnimarConexion(Button destino, int indice, bool correcta)
        {
            RectTransform destinoRect = destino != null ? destino.transform as RectTransform : null;
            if (destinoRect == null || _guacamayoRect == null || _capaLineas == null) yield break;

            // Las tarjetas usan pivote arriba a la izquierda; conectamos sus bordes
            // con el centro vertical real para que el trazo no aparezca desplazado.
            Vector2 inicioGlobal = _guacamayoRect.anchoredPosition + new Vector2(_guacamayoRect.rect.width * .5f, -_guacamayoRect.rect.height);
            Vector2 finGlobal = destinoRect.anchoredPosition + new Vector2(destinoRect.rect.width * .5f, 0f);
            Vector2 origenPanel = _panel.anchoredPosition;
            Vector2 inicio = inicioGlobal - origenPanel;
            Vector2 fin = finGlobal - origenPanel;
            RectTransform linea = CrearLinea(inicio, fin, correcta);
            if (linea == null) yield break;

            float tiempo = 0f;
            while (tiempo < .42f)
            {
                tiempo += Time.unscaledDeltaTime;
                float avance = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tiempo / .42f));
                linea.localScale = new Vector3(avance, 1f, 1f);
                yield return null;
            }
            linea.localScale = Vector3.one;

            if (correcta)
            {
                _resuelto = true;
                _origenSeleccionado = false;
                if (_textoInstruccion != null) _textoInstruccion.text = "¡Lo encontraste! El Guacamayo vive en los árboles.";
                _vista.MostrarMensajeMecanicaPersistente("¡Excelente! El Guacamayo encontró su hogar en las ramas del árbol.", false);
                OcultarInterfazResuelta();
                yield return new WaitForSecondsRealtime(.45f);
                _presenter.ResolverPorMecanica(0);
                yield break;
            }

            string mensaje = indice == 1
                ? "El Guacamayo no vive en el río. ¡Prueba otra vez!"
                : "El Guacamayo no vive debajo de una piedra. ¡Prueba otra vez!";
            if (_textoInstruccion != null) _textoInstruccion.text = "Esa no es su casa. Puedes intentarlo de nuevo.";
            _vista.MostrarMensajeMecanicaPersistente(mensaje, true);
            if (RetoSeleccionView.ModoLecturaActivo)
            {
                AudioClip correccion = _presenter.Configuracion.ObtenerAudioCorreccion(_ultimoError);
                if (correccion != null) _vista.ReproducirAudio(correccion);
            }
            yield return new WaitForSecondsRealtime(.75f);
            if (linea != null) Destroy(linea.gameObject);
            CambiarBorde(destino, new Color(.91f, .62f, .08f));
            _conectando = false;
        }

        private void OcultarInterfazResuelta()
        {
            if (_panel != null) _panel.gameObject.SetActive(false);
            if (_encabezado != null) _encabezado.gameObject.SetActive(false);
            if (_textoInstruccion != null) _textoInstruccion.gameObject.SetActive(false);
            if (_guacamayo != null) _guacamayo.gameObject.SetActive(false);
            for (int i = 0; i < _opciones.Count; i++)
                if (_opciones[i] != null) _opciones[i].gameObject.SetActive(false);
        }

        private static void CambiarBorde(Button boton, Color color)
        {
            if (boton == null) return;
            RoundedRectangleGraphic borde = boton.GetComponent<RoundedRectangleGraphic>();
            if (borde != null) borde.color = color;
        }

        private RectTransform CrearLinea(Vector2 inicio, Vector2 fin, bool correcta)
        {
            Vector2 delta = fin - inicio;
            GameObject lineaGo = new GameObject("ConexionGuacamayoHogar", typeof(RectTransform), typeof(Image));
            lineaGo.transform.SetParent(_capaLineas, false);
            RectTransform linea = lineaGo.GetComponent<RectTransform>();
            linea.anchorMin = linea.anchorMax = new Vector2(0f, 1f);
            linea.pivot = new Vector2(.5f, .5f);
            linea.anchoredPosition = (inicio + fin) * .5f;
            linea.sizeDelta = new Vector2(delta.magnitude, 17f);
            linea.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            linea.localScale = new Vector3(0f, 1f, 1f);
            Image borde = lineaGo.GetComponent<Image>();
            borde.color = new Color(.98f, .66f, .08f, .96f);
            borde.raycastTarget = false;

            GameObject centroGo = new GameObject("Trazo", typeof(RectTransform), typeof(Image));
            centroGo.transform.SetParent(linea, false);
            RectTransform centro = centroGo.GetComponent<RectTransform>();
            centro.anchorMin = Vector2.zero; centro.anchorMax = Vector2.one; centro.offsetMin = new Vector2(5f, 5f); centro.offsetMax = new Vector2(-5f, -5f);
            Image trazo = centroGo.GetComponent<Image>();
            trazo.color = correcta ? new Color(.10f, .64f, .30f, 1f) : new Color(.91f, .20f, .20f, 1f);
            trazo.raycastTarget = false;
            return linea;
        }

        private void ReproducirAudioEstadoMecanica()
        {
            if (!RetoSeleccionView.ModoLecturaActivo || _presenter == null || _vista == null) return;
            AudioClip clip = _ultimoError >= 0
                ? _presenter.Configuracion.ObtenerAudioCorreccion(_ultimoError)
                : _origenSeleccionado
                    ? LocutorSeccionesJuego.CargarClip("hu14_sel_guacamayo") ?? _presenter.Configuracion.AudioPista
                    : _resuelto
                        ? _presenter.Configuracion.AudioFelicitacion
                        : _presenter.Configuracion.AudioLectura;
            if (clip != null) _vista.ReproducirAudio(clip);
        }

        private void OcultarIlustracionEscena()
        {
            RectTransform marco = _vista.ObtenerMarcoContenedor();
            RectTransform mascara = _vista.ObtenerMascaraEscena();
            RectTransform imagen = _vista.ObtenerMarcoEscena();
            if (marco != null) marco.gameObject.SetActive(false);
            if (mascara != null && mascara != marco) mascara.gameObject.SetActive(false);
            if (imagen != null && imagen != marco && imagen != mascara) imagen.gameObject.SetActive(false);
        }

        private void CargarHabitats()
        {
            Texture2D hoja = Resources.Load<Texture2D>("Mecanicas/hu14_habitats_spritesheet");
            if (hoja != null && hoja.width >= 3)
            {
                int ancho = hoja.width / 3;
                float margen = Mathf.Min(34f, ancho * .06f);
                _spritesHabitat = new Sprite[3];
                for (int i = 0; i < _spritesHabitat.Length; i++)
                    _spritesHabitat[i] = Sprite.Create(hoja, new Rect(i * ancho + margen, margen, ancho - margen * 2f, hoja.height - margen * 2f), new Vector2(.5f, .5f), 100f);
            }
            else
            {
                _spritesHabitat = new[]
                {
                    CargarHabitat("Mecanicas/habitat_arbol"),
                    CargarHabitat("Mecanicas/habitat_rio"),
                    CargarHabitat("Mecanicas/habitat_piedra")
                };
            }
        }

        private static Sprite CargarHabitat(string ruta)
        {
            Texture2D textura = Resources.Load<Texture2D>(ruta);
            return textura == null ? null : Sprite.Create(textura, new Rect(0f, 0f, textura.width, textura.height), new Vector2(.5f, .5f), 100f);
        }

        private Sprite Habitat(int indice) => _spritesHabitat != null && indice >= 0 && indice < _spritesHabitat.Length ? _spritesHabitat[indice] : null;

        private static bool ContienePunto(RectTransform rect, Vector2 punto)
        {
            Canvas canvas = rect != null ? rect.GetComponentInParent<Canvas>() : null;
            Canvas raiz = canvas != null ? canvas.rootCanvas : null;
            Camera camara = raiz != null && raiz.renderMode != RenderMode.ScreenSpaceOverlay ? raiz.worldCamera : null;
            return rect != null && RectTransformUtility.RectangleContainsScreenPoint(rect, punto, camara);
        }

        private RectTransform CrearPanel(RectTransform capa, Vector2 centro, Vector2 tamano)
        {
            RectTransform panel = RoundedRectangleGraphic.CrearPanelConBorde(capa, "PanelHU14", new Vector2(centro.x - tamano.x / 2f, centro.y + tamano.y / 2f), tamano, new Color(1f, .985f, .92f, .96f), new Color(.95f, .72f, .14f), 26f, 6f);
            panel.SetAsLastSibling();
            return panel;
        }

        private RectTransform CrearCapaLineas(RectTransform panel)
        {
            var go = new GameObject("CapaConexionesHU14", typeof(RectTransform));
            go.transform.SetParent(panel, false);
            RectTransform capa = go.GetComponent<RectTransform>();
            capa.anchorMin = new Vector2(0f, 1f); capa.anchorMax = new Vector2(0f, 1f); capa.pivot = new Vector2(0f, 1f);
            capa.anchoredPosition = Vector2.zero; capa.sizeDelta = panel.sizeDelta;
            return capa;
        }

        private void CrearEncabezado(RectTransform padre, string texto, Vector2 centro, Vector2 tamano)
        {
            RectTransform rt = RoundedRectangleGraphic.CrearPanelConBorde(padre, "EncabezadoHU14", new Vector2(centro.x - tamano.x / 2f, centro.y + tamano.y / 2f), tamano, new Color(.12f, .50f, .24f), new Color(.07f, .34f, .16f), 24f, 4f);
            TMP_Text t = CrearTexto(rt, "Titulo", texto, Vector2.zero, tamano - new Vector2(24f, 8f), 28f);
            t.font = _fuente; t.fontStyle = FontStyles.Bold; t.color = Color.white;
        }

        private Sprite SpriteRespuesta(int idx)
        {
            var tarjetas = _vista.ObtenerTarjetas();
            return tarjetas != null && idx >= 0 && idx < tarjetas.Length && tarjetas[idx] != null && tarjetas[idx].ilustracion != null
                ? tarjetas[idx].ilustracion.sprite
                : null;
        }

        private void Ilustrar(Button boton, Sprite sprite, Vector2 anclaMin, Vector2 anclaMax)
        {
            if (sprite == null) return;
            var go = new GameObject("Ilustracion", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(boton.transform, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anclaMin; rect.anchorMax = anclaMax; rect.offsetMin = rect.offsetMax = Vector2.zero;
            Image imagen = go.GetComponent<Image>(); imagen.sprite = sprite; imagen.preserveAspect = true; imagen.raycastTarget = false;
            TMP_Text etiqueta = boton.GetComponentInChildren<TMP_Text>(true);
            if (etiqueta != null)
            {
                RectTransform rt = etiqueta.rectTransform;
                rt.anchorMin = new Vector2(.04f, .02f); rt.anchorMax = new Vector2(.96f, .24f); rt.offsetMin = rt.offsetMax = Vector2.zero;
                etiqueta.enableAutoSizing = true; etiqueta.fontSizeMin = 19f; etiqueta.fontSizeMax = 25f;
            }
        }

        private Button CrearBoton(RectTransform padre, string texto, Vector2 posicion, Vector2 tamano, Color fondo)
        {
            RectTransform rect = RoundedRectangleGraphic.CrearPanelConBorde(padre, texto, new Vector2(posicion.x - tamano.x / 2f, posicion.y + tamano.y / 2f), tamano, fondo, new Color(.91f, .62f, .08f), 24f, 5f);
            GameObject go = rect.gameObject;
            Button boton = go.AddComponent<Button>();
            boton.targetGraphic = go.transform.Find("Relleno").GetComponent<RoundedRectangleGraphic>();
            boton.transition = Selectable.Transition.None; boton.targetGraphic.raycastTarget = false; boton.interactable = false;
            var grupo = go.AddComponent<CanvasGroup>(); grupo.ignoreParentGroups = true; grupo.interactable = true; grupo.blocksRaycasts = true;
            Canvas canvas = go.AddComponent<Canvas>(); canvas.overrideSorting = true; canvas.sortingOrder = 100;
            go.AddComponent<GraphicRaycaster>();
            TMP_Text etiqueta = CrearTexto(rect, "Texto", texto, Vector2.zero, tamano - new Vector2(18f, 18f), 25f);
            etiqueta.font = _fuente; etiqueta.fontStyle = FontStyles.Bold; etiqueta.enableAutoSizing = true; etiqueta.fontSizeMin = 19f; etiqueta.fontSizeMax = 26f;
            etiqueta.raycastTarget = false;
            return boton;
        }

        private static void HabilitarInteraccion(RectTransform capa)
        {
            CanvasGroup[] grupos = capa.GetComponentsInParent<CanvasGroup>(true);
            for (int i = 0; i < grupos.Length; i++)
            {
                grupos[i].interactable = true;
                grupos[i].blocksRaycasts = true;
            }
        }

        private TMP_Text CrearTexto(RectTransform padre, string nombre, string texto, Vector2 posicion, Vector2 tamano, float size)
        {
            GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI)); go.transform.SetParent(padre, false);
            RectTransform rect = go.GetComponent<RectTransform>(); rect.anchoredPosition = posicion; rect.sizeDelta = tamano;
            TMP_Text textoUI = go.GetComponent<TMP_Text>(); textoUI.text = texto; textoUI.font = _fuente; textoUI.fontSize = size;
            textoUI.alignment = TextAlignmentOptions.Center; textoUI.color = new Color(.05f, .15f, .12f); textoUI.raycastTarget = false;
            return textoUI;
        }

        private TMP_Text CrearTextoTopLeft(RectTransform padre, string nombre, string texto, Vector2 posicion, Vector2 tamano, float size)
        {
            TMP_Text textoUI = CrearTexto(padre, nombre, texto, posicion, tamano, size);
            RectTransform rect = textoUI.rectTransform; rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f); rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = posicion;
            textoUI.enableAutoSizing = true; textoUI.fontSizeMin = 19f; textoUI.fontSizeMax = size; textoUI.fontStyle = FontStyles.Bold;
            return textoUI;
        }

        private void MostrarAviso(string mensaje, bool error)
        {
            if (_vista != null) _vista.MostrarMensajeMecanicaPersistente(mensaje, error);
        }
    }

    public sealed class MecanicaHU18ClasificarBasura : MonoBehaviour
    {
        private PresenterRetoBase _presenter;
        private RetoSeleccionView _vista;
        private int _correctas;
        private readonly List<Draggable> _items = new List<Draggable>();
        private readonly List<DropZone> _zonas = new List<DropZone>();
        private Draggable _seleccionada;
        private TMP_FontAsset _fuente;
        private Sprite _spriteBotella;
        private Sprite _spriteLata;
        private Sprite _spriteOrganico;
        private Sprite _escenaSucia;
        private Sprite _escenaLimpia;
        private Sprite _escenaEspera;
        private Sprite _escenaMasBasura;
        private Sprite _escenaLimpieza;
        private Sprite _spriteBasureroCuerpo;
        private Sprite _spriteBasureroTapa;
        private Sprite[] _spritesResiduoLimpieza;
        private Image _imagenEscena;
        private RectTransform _tablero;
        private RectTransform _capa;
        private RectTransform _basurero;
        private RectTransform _tapaBasurero;
        private Quaternion _rotacionTapaCerrada;
        private Vector2 _posicionTapaCerrada;
        private TMP_Text _textoLimpieza;
        private readonly List<ResiduoEscena> _residuosEscena = new List<ResiduoEscena>();
        private readonly List<ActionTarget> _acciones = new List<ActionTarget>();
        private bool _modoLimpieza;
        private int _indiceConsecuencia = -1;
        private bool _arrastreManual;
        private bool _arrastreMovio;
        private Vector2 _inicioArrastre;
        private Draggable _arrastreItem;

        private sealed class ActionTarget
        {
            public RectTransform Rect;
            public UnityEngine.Events.UnityAction Action;
            public Draggable Item;
            public DropZone Zona;
        }

        private sealed class ResiduoEscena
        {
            public RectTransform Rect;
            public Image Imagen;
            public bool Recogido;
        }

        private void Update()
        {
            if (Mouse.current == null) return;
            Vector2 punto = Mouse.current.position.ReadValue();
            if (!_modoLimpieza)
            {
                if (!Mouse.current.leftButton.wasPressedThisFrame) return;
                for (int i = _acciones.Count - 1; i >= 0; i--)
                {
                    ActionTarget objetivo = _acciones[i];
                    if (objetivo.Rect != null && ContienePunto(objetivo.Rect, punto))
                    {
                        objetivo.Action?.Invoke();
                        return;
                    }
                }
                return;
            }

            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                for (int i = _residuosEscena.Count - 1; i >= 0; i--)
                {
                    ResiduoEscena residuo = _residuosEscena[i];
                    if (residuo == null || residuo.Recogido || residuo.Rect == null || !ContienePunto(residuo.Rect, punto)) continue;
                    residuo.Recogido = true;
                    StartCoroutine(AnimarResiduoAlBasurero(residuo));
                    return;
                }
                ActionTarget detectado = DetectarTargetUI(punto);
                if (detectado != null)
                {
                    if (detectado.Zona != null && _seleccionada != null)
                    {
                        Draggable elegido = _seleccionada;
                        _seleccionada = null;
                        Soltar(elegido, detectado.Zona.Tipo);
                        return;
                    }
                    if (detectado.Item != null)
                    {
                        PrepararArrastre(detectado.Item, punto);
                        return;
                    }
                }
                for (int i = _acciones.Count - 1; i >= 0; i--)
                {
                    ActionTarget objetivo = _acciones[i];
                    if (objetivo.Rect == null || !ContienePunto(objetivo.Rect, punto)) continue;
                    if (objetivo.Zona != null && _seleccionada != null)
                    {
                        Draggable elegido = _seleccionada;
                        _seleccionada = null;
                        Soltar(elegido, objetivo.Zona.Tipo);
                        return;
                    }
                    if (objetivo.Item != null)
                    {
                        PrepararArrastre(objetivo.Item, punto);
                        return;
                    }
                }
            }
            if (_arrastreManual && _arrastreItem != null && Mouse.current.leftButton.isPressed &&
                Vector2.Distance(_inicioArrastre, punto) > 12f)
            {
                _arrastreMovio = true;
                MoverItemConPuntero(_arrastreItem, punto);
            }
            if (_arrastreManual && Mouse.current.leftButton.wasReleasedThisFrame)
            {
                _arrastreManual = false;
                Draggable item = _arrastreItem;
                _arrastreItem = null;
                if (_arrastreMovio)
                {
                    DropZone zona = ZonaBajoPuntero(punto);
                    if (zona != null) Soltar(item, zona.Tipo);
                    else if (item != null) item.ResetPosition();
                    _seleccionada = null;
                }
            }
        }

        private ActionTarget DetectarTargetUI(Vector2 punto)
        {
            EventSystem sistema = EventSystem.current;
            if (sistema == null) return null;
            var datos = new PointerEventData(sistema) { position = punto };
            var resultados = new List<RaycastResult>();
            sistema.RaycastAll(datos, resultados);
            for (int i = 0; i < resultados.Count; i++)
            {
                DropZone zona = resultados[i].gameObject.GetComponentInParent<DropZone>();
                if (zona != null) return new ActionTarget { Zona = zona, Rect = zona.Rectangulo };
                Draggable item = resultados[i].gameObject.GetComponentInParent<Draggable>();
                if (item != null && !item.Bloqueado) return new ActionTarget { Item = item, Rect = item.transform as RectTransform };
            }
            return null;
        }

        private void PrepararArrastre(Draggable item, Vector2 punto)
        {
            Seleccionar(item);
            _arrastreItem = item;
            _arrastreManual = true;
            _arrastreMovio = false;
            _inicioArrastre = punto;
        }

        private Draggable BuscarItemBajoPuntero(Vector2 punto)
        {
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                Draggable item = _items[i];
                if (item != null && !item.Bloqueado && item.gameObject.activeInHierarchy &&
                    ContienePunto(item.transform as RectTransform, punto)) return item;
            }
            return null;
        }

        private static bool ContienePunto(RectTransform rect, Vector2 punto)
        {
            Canvas canvas = rect != null ? rect.GetComponentInParent<Canvas>() : null;
            Canvas raiz = canvas != null ? canvas.rootCanvas : null;
            Camera camara = raiz != null && raiz.renderMode != RenderMode.ScreenSpaceOverlay ? raiz.worldCamera : null;
            return rect != null && RectTransformUtility.RectangleContainsScreenPoint(rect, punto, camara);
        }

        private DropZone ZonaBajoPuntero(Vector2 punto)
        {
            for (int i = _acciones.Count - 1; i >= 0; i--)
                if (_acciones[i].Zona != null && _acciones[i].Rect != null && ContienePunto(_acciones[i].Rect, punto)) return _acciones[i].Zona;
            return null;
        }

        private static void MoverItemConPuntero(Draggable item, Vector2 punto)
        {
            RectTransform rect = item.transform as RectTransform;
            RectTransform padre = rect.parent as RectTransform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(padre, punto, null, out Vector2 local))
            {
                Vector2 referencia = padre.rect.min + Vector2.Scale(padre.rect.size, rect.anchorMin);
                rect.anchoredPosition = local - referencia;
            }
        }

        private void Start() => StartCoroutine(InicializarCuandoLaVistaEsteLista());

        private System.Collections.IEnumerator InicializarCuandoLaVistaEsteLista()
        {
            for (int intento = 0; intento < 30; intento++)
            {
                _presenter = GetComponent<PresenterRetoBase>() ?? FindAnyObjectByType<PresenterRetoBase>();
                _vista = GetComponent<RetoSeleccionView>() ?? FindAnyObjectByType<RetoSeleccionView>();
                if (_presenter != null && _vista != null && _vista.ObtenerCapaActividad() != null) break;
                yield return null;
            }
            if (_presenter == null || _vista == null || _vista.ObtenerCapaActividad() == null) yield break;
            _vista.OcultarTarjetasTradicionales(true);
            _vista.OnLecturaSolicitada += ReproducirAudioEstadoMecanica;
            _fuente = EstiloInterfazJuego.ResolverFuenteOficial(_presenter.Configuracion.Fuente);
            RectTransform capa = _vista.ObtenerCapaActividad();
            _capa = capa;
            HabilitarInteraccion(capa);
            CargarEscenasEstado();
            _imagenEscena = _vista.ObtenerMarcoEscena() != null ? _vista.ObtenerMarcoEscena().GetComponent<Image>() : null;
            if (_imagenEscena != null && _escenaSucia != null) _imagenEscena.sprite = _escenaSucia;
            TMP_Text pregunta = _vista.ObtenerTextoPregunta();
            if (pregunta != null) pregunta.text = "¿Qué hacemos para cuidar el hogar de los animales?";
            Sprite[] basura = CargarSpritesResiduos();
            _spriteBotella = basura[0]; _spriteLata = basura[1];
            _spriteOrganico = basura[2];
            MostrarOpcionesAccion(capa);
        }

        private void OnDestroy()
        {
            if (_vista != null) _vista.OnLecturaSolicitada -= ReproducirAudioEstadoMecanica;
        }

        private void ReproducirAudioEstadoMecanica()
        {
            if (!RetoSeleccionView.ModoLecturaActivo || _presenter == null || _presenter.Configuracion == null || _vista == null) return;
            AudioClip clip = _modoLimpieza
                ? _correctas > 0 && _correctas < _residuosEscena.Count
                    ? LocutorSeccionesJuego.CargarClip((_residuosEscena.Count - _correctas) == 1 ? "hu18_ok_2" : "hu18_ok_1")
                    : _correctas >= _residuosEscena.Count && _correctas > 0
                        ? _presenter.Configuracion.AudioFelicitacion
                        : PronunciacionRecogerBasura()
                : _indiceConsecuencia >= 0
                    ? _presenter.Configuracion.ObtenerAudioCorreccion(_indiceConsecuencia)
                    : _presenter.Configuracion.AudioLectura;
            if (clip != null) _vista.ReproducirAudio(clip);
        }

        private AudioClip PronunciacionRecogerBasura()
        {
            AudioClip[] opciones = _presenter != null && _presenter.Configuracion != null
                ? _presenter.Configuracion.pronunciaciones
                : null;
            return opciones != null && opciones.Length > 0 && opciones[0] != null
                ? opciones[0]
                : _presenter != null && _presenter.Configuracion != null
                    ? _presenter.Configuracion.AudioPista
                    : null;
        }

        private Sprite CrearSpriteEscena(string ruta)
        {
            Texture2D textura = Resources.Load<Texture2D>(ruta);
            if (textura == null) return null;
            // Se recorta el marco pintado en la ilustración para conservar el
            // marco dorado propio de la plantilla del juego.
            float borde = 20f;
            return Sprite.Create(textura, new Rect(borde,borde,textura.width-borde*2,textura.height-borde*2), new Vector2(.5f,.5f), 100f);
        }

        private void CargarEscenasEstado()
        {
            _escenaSucia = CrearSpriteEscena("Mecanicas/hu18_habitat_sucio");
            _escenaLimpia = CrearSpriteEscena("Mecanicas/hu18_habitat_limpio");
            _escenaEspera = CrearSpriteEscena("Mecanicas/hu18_habitat_espera");
            _escenaLimpieza = CrearSpriteEscenaCompleta("Mecanicas/hu18_habitat_limpieza_base");
            _escenaMasBasura = CrearSpriteEscena("Mecanicas/hu18_habitat_mas_basura");
            _spriteBasureroCuerpo = CargarSpritePNG("Mecanicas/hu18_basurero_cuerpo");
            _spriteBasureroTapa = CargarSpritePNG("Mecanicas/hu18_basurero_tapa");
        }

        private static Sprite CrearSpriteEscenaCompleta(string ruta)
        {
            Texture2D textura = Resources.Load<Texture2D>(ruta);
            return textura == null ? null : Sprite.Create(textura, new Rect(0f,0f,textura.width,textura.height), new Vector2(.5f,.5f), 100f);
        }

        private static void HabilitarInteraccion(RectTransform capa)
        {
            CanvasGroup[] grupos = capa.GetComponentsInParent<CanvasGroup>(true);
            for (int i = 0; i < grupos.Length; i++)
            {
                grupos[i].interactable = true;
                grupos[i].blocksRaycasts = true;
            }
        }

        private void MostrarOpcionesAccion(RectTransform capa)
        {
            _modoLimpieza = false;
            _indiceConsecuencia = -1;
            LimpiarTablero();
            _tablero = CrearPanel(capa,new Vector2(1360,-835),new Vector2(1080,430));
            CrearEncabezado(_tablero,"¡Cuidemos el hogar de la selva!",new Vector2(540,-58),new Vector2(980,58));
            TextoTopLeft(_tablero,"La basura puede enfermar a los animales. ¡Mantengamos limpio su hogar!",new Vector2(540,-126),new Vector2(990,48),25);
            CrearBotonAccion(_tablero,"Recoger la basura",new Vector2(185,-282),new Color(.87f,.97f,.79f),_spriteBotella,()=>ComenzarLimpieza(capa));
            CrearBotonAccion(_tablero,"Tirar más basura",new Vector2(540,-282),new Color(1f,.88f,.78f),_spriteLata,()=>MostrarConsecuencia(false));
            CrearBotonAccion(_tablero,"Dejarla en el suelo",new Vector2(895,-282),new Color(1f,.96f,.78f),_spriteBotella,()=>MostrarConsecuencia(true));
        }

        private void MostrarConsecuencia(bool dejarIgual)
        {
            _indiceConsecuencia = dejarIgual ? 1 : 2;
            if (_imagenEscena != null)
            {
                Sprite estado = dejarIgual ? _escenaSucia : _escenaMasBasura;
                if (estado != null) _imagenEscena.sprite = estado;
            }
            string mensaje = dejarIgual
                ? "La basura sigue en el hogar de los animales. ¿Probamos a recogerla?"
                : "¡Uy! Ahora hay más basura y los animales están tristes. Podemos ayudarles a limpiar.";
            _vista.MostrarMensajeMecanicaPersistente(mensaje, true);
            if (RetoSeleccionView.ModoLecturaActivo && _presenter != null && _presenter.Configuracion != null)
            {
                AudioClip correccion = _presenter.Configuracion.ObtenerAudioCorreccion(dejarIgual ? 1 : 2);
                if (correccion != null) _vista.ReproducirAudio(correccion);
            }
        }

        private void ComenzarLimpieza(RectTransform capa)
        {
            _correctas = 0;
            _modoLimpieza = true;
            _indiceConsecuencia = -1;
            _items.Clear(); _zonas.Clear(); _seleccionada = null;
            _residuosEscena.Clear();
            AjustarIlustracionLimpieza();
            if (_imagenEscena != null) _imagenEscena.sprite = _escenaLimpieza != null ? _escenaLimpieza : _escenaEspera;
            LimpiarTablero();
            _tablero = CrearPanel(capa,new Vector2(1360,-847.5f),new Vector2(1080,405));
            CrearEncabezado(_tablero,"¡Ayuda a los animales!",new Vector2(540,-58),new Vector2(980,58));
            _textoLimpieza = TextoTopLeft(_tablero,"¡Buena elección! Toca cada residuo del escenario para llevarlo al basurero.",new Vector2(540,-124),new Vector2(980,58),23);
            _textoLimpieza.color = new Color(.05f,.15f,.12f);
            CrearBasureroEscena(_tablero);
            CrearResiduosDirectosEnEscena();
            _textoLimpieza.text = "¡Buena elección! Toca cada residuo y llévalo al basurero.";
            _vista.MostrarMensajeMecanicaPersistente("¡Buena elección! Vamos a limpiar el hogar de los animales.", false);
            if (RetoSeleccionView.ModoLecturaActivo) _vista.ReproducirAudio(PronunciacionRecogerBasura());
        }

        private void CrearResiduosDirectosEnEscena()
        {
            RectTransform escena = _vista.ObtenerMarcoEscena();
            if (escena == null) return;
            CrearResiduoEnEscena(escena, "Cáscara de plátano", ResiduoLimpieza(0, _spriteOrganico), new Vector2(.40f,.22f), new Vector2(.19f,.34f), -8f);
            CrearResiduoEnEscena(escena, "Lata", ResiduoLimpieza(1, _spriteLata), new Vector2(.59f,.20f), new Vector2(.16f,.36f), 6f);
            CrearResiduoEnEscena(escena, "Botella", ResiduoLimpieza(2, _spriteBotella), new Vector2(.77f,.22f), new Vector2(.17f,.38f), -8f);
            CrearResiduoEnEscena(escena, "Botella del río", ResiduoLimpieza(3, _spriteBotella), new Vector2(.83f,.58f), new Vector2(.22f,.22f), 72f);
        }

        private void AjustarIlustracionLimpieza()
        {
            RectTransform imagen = _vista.ObtenerMarcoEscena();
            if (imagen == null || imagen.parent == null) return;
            RectTransform mascara = imagen.parent as RectTransform;
            Transform actividad = mascara != null ? mascara.parent : null;
            RectTransform marcoExterior = actividad != null ? actividad.Find("MarcoImagen") as RectTransform : null;
            if (mascara == null || marcoExterior == null) return;

            // HU-18 keeps the frame and image as siblings inside Actividad.
            // Resolve the frame from that hierarchy to avoid resizing a fallback mask.
            Vector2 posicion = new Vector2(820f,-80f);
            Vector2 tamano = new Vector2(1080f,565f);
            ConfigurarRectTopLeft(marcoExterior, posicion, tamano);
            ConfigurarRectTopLeft(mascara, posicion + new Vector2(20f,-18f), tamano - new Vector2(40f,36f));
            imagen.anchorMin = Vector2.zero;
            imagen.anchorMax = Vector2.one;
            imagen.pivot = new Vector2(.5f,.5f);
            imagen.offsetMin = imagen.offsetMax = Vector2.zero;
            marcoExterior.SetAsLastSibling();
        }

        private static void ConfigurarRectTopLeft(RectTransform rect, Vector2 posicion, Vector2 tamano)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f,1f);
            rect.pivot = new Vector2(0f,1f);
            rect.anchoredPosition = posicion;
            rect.sizeDelta = tamano;
        }

        private void CrearResiduoEnEscena(RectTransform padre, string nombre, Sprite sprite, Vector2 ancla, Vector2 proporcion, float giro)
        {
            if (sprite == null) return;
            var go = new GameObject("ResiduoEscena_" + nombre, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(padre, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = ancla;
            rect.pivot = new Vector2(.5f,.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.Scale(padre.rect.size, proporcion);
            rect.localRotation = Quaternion.Euler(0f,0f,giro);
            Image img = go.GetComponent<Image>(); img.sprite = sprite; img.preserveAspect = true; img.raycastTarget = true;
            _residuosEscena.Add(new ResiduoEscena { Rect = rect, Imagen = img });
        }

        private void CrearBasureroEscena(RectTransform padre)
        {
            var binGo = new GameObject("BasureroDestino", typeof(RectTransform));
            binGo.transform.SetParent(padre, false);
            RectTransform baseBin = binGo.GetComponent<RectTransform>();
            ConfigurarRectTopLeft(baseBin, new Vector2(415f,-145f), new Vector2(250f,250f));
            _basurero = baseBin;
            var cuerpoGo = new GameObject("CuerpoBasurero",typeof(RectTransform),typeof(Image)); cuerpoGo.transform.SetParent(baseBin,false);
            var cuerpoRect = cuerpoGo.GetComponent<RectTransform>(); cuerpoRect.anchorMin=new Vector2(.06f,.08f); cuerpoRect.anchorMax=new Vector2(.94f,.82f); cuerpoRect.offsetMin=cuerpoRect.offsetMax=Vector2.zero;
            var cuerpoImage=cuerpoGo.GetComponent<Image>(); cuerpoImage.sprite=_spriteBasureroCuerpo; cuerpoImage.preserveAspect=true; cuerpoImage.raycastTarget=false;
            _tapaBasurero = new GameObject("TapaBasurero",typeof(RectTransform),typeof(Image)).GetComponent<RectTransform>();
            _tapaBasurero.SetParent(baseBin,false); _tapaBasurero.anchorMin=new Vector2(.02f,.68f); _tapaBasurero.anchorMax=new Vector2(.98f,1.06f); _tapaBasurero.offsetMin=_tapaBasurero.offsetMax=Vector2.zero; _tapaBasurero.pivot=new Vector2(.5f,.96f);
            var tapaImage = _tapaBasurero.GetComponent<Image>(); tapaImage.sprite=_spriteBasureroTapa; tapaImage.preserveAspect=true; tapaImage.raycastTarget=false;
            _rotacionTapaCerrada = _tapaBasurero.localRotation;
            _posicionTapaCerrada = _tapaBasurero.anchoredPosition;
        }

        private void LimpiarTablero()
        {
            if (_tablero != null) Destroy(_tablero.gameObject);
            _tablero = null;
            _items.Clear(); _zonas.Clear(); _seleccionada = null;
            _acciones.Clear();
        }

        private void CrearBotonAccion(RectTransform padre,string texto,Vector2 posicion,Color fondo,Sprite icono,UnityEngine.Events.UnityAction accion)
        {
            const float ancho=300f,alto=132f;
            RectTransform r=RoundedRectangleGraphic.CrearPanelConBorde(padre,"Accion_"+texto,new Vector2(posicion.x-ancho/2f,posicion.y+alto/2f),new Vector2(ancho,alto),fondo,new Color(.91f,.62f,.08f),28f,6f);
            var fill=r.Find("Relleno").GetComponent<RoundedRectangleGraphic>();
            fill.raycastTarget=true;
            Button boton=r.gameObject.AddComponent<Button>();boton.targetGraphic=fill;boton.transition=Selectable.Transition.None;boton.onClick.AddListener(accion);
            boton.interactable=false;
            _acciones.Add(new ActionTarget { Rect=r, Action=accion });
            CanvasGroup grupo=boton.gameObject.AddComponent<CanvasGroup>();grupo.ignoreParentGroups=true;grupo.interactable=true;grupo.blocksRaycasts=true;
            Canvas canvas=boton.gameObject.AddComponent<Canvas>();canvas.overrideSorting=true;canvas.sortingOrder=100;boton.gameObject.AddComponent<GraphicRaycaster>();
            GameObject imgGo=new GameObject("IconoAccion",typeof(RectTransform),typeof(Image));imgGo.transform.SetParent(r,false);
            RectTransform ir=imgGo.GetComponent<RectTransform>();ir.anchorMin=new Vector2(.04f,.12f);ir.anchorMax=new Vector2(.39f,.88f);ir.offsetMin=ir.offsetMax=Vector2.zero;
            Image img=imgGo.GetComponent<Image>();img.sprite=icono;img.preserveAspect=true;img.raycastTarget=false;
            TMP_Text label=Texto(r,texto,new Vector2(58,0),new Vector2(176,alto-14),24);label.fontStyle=FontStyles.Bold;label.enableAutoSizing=true;label.fontSizeMin=19;label.fontSizeMax=25;
            boton.transform.SetAsLastSibling();
        }

        private Sprite[] CargarSpritesResiduos()
        {
            Texture2D hoja = Resources.Load<Texture2D>("Mecanicas/hu18_residuos_limpieza");
            if (hoja != null && hoja.width >= 2 && hoja.height >= 2)
            {
                int mitadX = hoja.width / 2;
                int mitadY = hoja.height / 2;
                _spritesResiduoLimpieza = new[]
                {
                    CrearSpriteSinMargen(hoja, new Rect(0, mitadY, mitadX, hoja.height - mitadY)),
                    CrearSpriteSinMargen(hoja, new Rect(mitadX, mitadY, hoja.width - mitadX, hoja.height - mitadY)),
                    CrearSpriteSinMargen(hoja, new Rect(0, 0, mitadX, mitadY)),
                    CrearSpriteSinMargen(hoja, new Rect(mitadX, 0, hoja.width - mitadX, mitadY))
                };
                _spriteOrganico = _spritesResiduoLimpieza[0];
                _spriteLata = _spritesResiduoLimpieza[1];
                _spriteBotella = _spritesResiduoLimpieza[2];
            }
            else
            {
                _spritesResiduoLimpieza = null;
                _spriteBotella = CargarSpritePNG("Mecanicas/hu18_residuo_botella");
                _spriteLata = CargarSpritePNG("Mecanicas/hu18_residuo_lata");
                _spriteOrganico = CargarSpritePNG("Mecanicas/hu18_residuo_organico");
            }
            return new[] { _spriteBotella, _spriteLata, _spriteOrganico };
        }

        private Sprite ResiduoLimpieza(int indice, Sprite respaldo)
        {
            return _spritesResiduoLimpieza != null && indice >= 0 && indice < _spritesResiduoLimpieza.Length
                ? _spritesResiduoLimpieza[indice]
                : respaldo;
        }

        private static Sprite CrearSpriteSinMargen(Texture2D textura, Rect region)
        {
            int x0 = Mathf.Clamp(Mathf.FloorToInt(region.xMin), 0, textura.width - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(region.yMin), 0, textura.height - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(region.xMax), x0 + 1, textura.width);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(region.yMax), y0 + 1, textura.height);
            Color32[] pixeles = textura.GetPixels32();
            int minX = x1, minY = y1, maxX = x0 - 1, maxY = y0 - 1;
            for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                if (pixeles[y * textura.width + x].a <= 24) continue;
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }
            Rect recorte = maxX >= minX && maxY >= minY
                ? new Rect(minX, minY, maxX - minX + 1, maxY - minY + 1)
                : new Rect(x0, y0, x1 - x0, y1 - y0);
            return Sprite.Create(textura, recorte, new Vector2(.5f,.5f), 100f);
        }

        private static Sprite CargarSpritePNG(string ruta)
        {
            Texture2D textura = Resources.Load<Texture2D>(ruta);
            return textura == null ? null : Sprite.Create(textura, new Rect(0f,0f,textura.width,textura.height), new Vector2(.5f,.5f), 100f);
        }

        private System.Collections.IEnumerator AnimarResiduoAlBasurero(ResiduoEscena residuo)
        {
            if (residuo == null || residuo.Rect == null || _basurero == null) yield break;
            Vector3 posicionInicial = residuo.Rect.position;
            GameObject vueloGo = new GameObject("ResiduoEnCaminoAlBasurero", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            vueloGo.transform.SetParent(_capa, false);
            RectTransform vuelo = vueloGo.GetComponent<RectTransform>();
            vuelo.anchorMin = vuelo.anchorMax = new Vector2(.5f,.5f); vuelo.pivot = new Vector2(.5f,.5f);
            vuelo.sizeDelta = residuo.Rect.rect.size * .8f;
            vuelo.position = posicionInicial;
            Image imagen = vueloGo.GetComponent<Image>(); imagen.sprite = residuo.Imagen.sprite; imagen.preserveAspect = true; imagen.raycastTarget = false;
            CanvasGroup alpha = vueloGo.GetComponent<CanvasGroup>();
            residuo.Imagen.enabled = false;
            yield return StartCoroutine(AnimarTapaBasurero(true,.32f));
            yield return new WaitForSecondsRealtime(.18f);
            Vector3 destino = _basurero.position + Vector3.up * 22f;
            float tiempo = 0f;
            while (tiempo < .65f && vueloGo != null)
            {
                tiempo += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(tiempo/.65f);
                vuelo.position = Vector3.Lerp(posicionInicial,destino,t);
                vuelo.localScale = Vector3.one * Mathf.Lerp(1f,.22f,t);
                alpha.alpha = 1f-t;
                yield return null;
            }
            if (vueloGo != null) Destroy(vueloGo);
            yield return new WaitForSecondsRealtime(.14f);
            yield return StartCoroutine(AnimarTapaBasurero(false,.30f));
            if (residuo.Rect != null) Destroy(residuo.Rect.gameObject);
            _correctas++;
            string msgLimpieza = _correctas < _residuosEscena.Count
                ? "¡Muy bien! Ya recogiste " + _correctas + " de " + _residuosEscena.Count + " residuos."
                : "¡Excelente! El hogar quedó limpio. ¡Mira qué felices están los animales!";
            if (_textoLimpieza != null) _textoLimpieza.text = msgLimpieza;
            if (_correctas < _residuosEscena.Count)
            {
                string claveOk = (_residuosEscena.Count - _correctas) == 1 ? "hu18_ok_2" : "hu18_ok_1";
                LocutorSeccionesJuego.HablarSeccion(_vista, claveOk);
                if (_presenter != null && RetoSeleccionView.ModoSenasActivo)
                {
                    _presenter.NotificarSeccionSenas(null, "Limpieza (" + _correctas + "/" + _residuosEscena.Count + ")", msgLimpieza);
                }
            }
            if (_correctas >= _residuosEscena.Count)
            {
                if (_imagenEscena != null && _escenaLimpia != null) _imagenEscena.sprite = _escenaLimpia;
                if (_tablero != null) _tablero.gameObject.SetActive(false);
                _presenter.ResolverPorMecanica(0);
            }
        }

        private System.Collections.IEnumerator AnimarTapaBasurero(bool abrir,float duracion)
        {
            if (_tapaBasurero == null) yield break;
            Quaternion rotacionInicial = _tapaBasurero.localRotation;
            Vector2 posicionInicial = _tapaBasurero.anchoredPosition;
            // El pivote queda sobre las bisagras del borde superior; al girar en
            // pantalla, el frente de la tapa se levanta hacia un costado de forma visible.
            Quaternion rotacionFinal = abrir ? _rotacionTapaCerrada * Quaternion.Euler(0f,0f,48f) : _rotacionTapaCerrada;
            Vector2 posicionFinal = abrir ? _posicionTapaCerrada + new Vector2(0f,8f) : _posicionTapaCerrada;
            float tiempo = 0f;
            while (tiempo < duracion)
            {
                tiempo += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(tiempo/duracion);
                float suave = t*t*(3f-2f*t);
                _tapaBasurero.localRotation = Quaternion.Slerp(rotacionInicial,rotacionFinal,suave);
                _tapaBasurero.anchoredPosition = Vector2.Lerp(posicionInicial,posicionFinal,suave);
                yield return null;
            }
            _tapaBasurero.localRotation = rotacionFinal;
            _tapaBasurero.anchoredPosition = posicionFinal;
        }

        private void CrearEncabezado(RectTransform padre, string texto, Vector2 centro, Vector2 tamano)
        {
            RectTransform rt=RoundedRectangleGraphic.CrearPanelConBorde(padre,"EncabezadoHU18",new Vector2(centro.x-tamano.x/2f,centro.y+tamano.y/2f),tamano,new Color(.12f,.50f,.24f),new Color(.07f,.34f,.16f),24f,4f);
            TMP_Text t=Texto(rt,texto,Vector2.zero,tamano-new Vector2(24,8),28); t.font=_fuente; t.fontStyle=FontStyles.Bold; t.color=Color.white;
        }

        private void CrearDestino(RectTransform p, string txt, Vector2 pos, Color color, Sprite icono, Vector2 tamano)
        {
            float ancho=tamano.x,alto=tamano.y;
            RectTransform r=RoundedRectangleGraphic.CrearPanelConBorde(p,"Destino_"+txt,new Vector2(pos.x-ancho/2f,pos.y+alto/2f),new Vector2(ancho,alto),color,new Color(.91f,.62f,.08f),28f,6f);
            GameObject go=r.gameObject;
            var fill=go.transform.Find("Relleno").GetComponent<RoundedRectangleGraphic>(); fill.raycastTarget=true;
            AgregarImagenYTexto(r, icono, txt, true);
            int tipo = 1;
            DropZone zona = go.AddComponent<DropZone>();
            zona.Tipo = tipo;
            zona.Owner = this;
            zona.Rectangulo = r;
            _zonas.Add(zona);
            _acciones.Add(new ActionTarget { Rect = r, Zona = zona });
            CanvasGroup zonaGrupo = go.AddComponent<CanvasGroup>();
            zonaGrupo.ignoreParentGroups = true;
            zonaGrupo.interactable = true;
            zonaGrupo.blocksRaycasts = true;
            Button boton = go.AddComponent<Button>();
            boton.targetGraphic = fill;
            boton.transition = Selectable.Transition.None;
            boton.interactable = true;
            boton.onClick.AddListener(() =>
            {
                if (_seleccionada == null) return;
                Draggable item = _seleccionada;
                _seleccionada = null;
                Soltar(item, tipo);
            });
            Canvas zonaCanvas = go.AddComponent<Canvas>();
            zonaCanvas.overrideSorting = true;
            zonaCanvas.sortingOrder = 110;
            go.AddComponent<GraphicRaycaster>();
        }

        private RectTransform CrearPanel(RectTransform capa,Vector2 pos,Vector2 tam){var panel=RoundedRectangleGraphic.CrearPanelConBorde(capa,"PanelHU18",new Vector2(pos.x-tam.x/2f,pos.y+tam.y/2f),tam,new Color(1f,.985f,.92f,.97f),new Color(.95f,.72f,.14f),26f,6f);return panel;}

        private void CrearItem(RectTransform p, string txt, Vector2 pos, int tipo, Color color, Sprite icono,Vector2 tamano)
        {
            float ancho=tamano.x,alto=tamano.y;
            RectTransform r=RoundedRectangleGraphic.CrearPanelConBorde(p,"Residuo_"+txt,new Vector2(pos.x-ancho/2f,pos.y+alto/2f),new Vector2(ancho,alto),color,new Color(.91f,.62f,.08f),24f,5f);
            GameObject go=r.gameObject; go.AddComponent<CanvasGroup>();
            var fill=go.transform.Find("Relleno").GetComponent<RoundedRectangleGraphic>(); fill.raycastTarget=true;
            AgregarImagenYTexto(r, icono, txt, false);
            Draggable d=go.AddComponent<Draggable>(); d.Tipo=tipo; d.Owner=this; _items.Add(d);
            _acciones.Add(new ActionTarget { Rect=r, Item=d });
            Button boton = go.AddComponent<Button>();
            boton.targetGraphic = fill;
            boton.transition = Selectable.Transition.None;
            boton.interactable = true;
            boton.onClick.AddListener(() => Seleccionar(d));
            Canvas itemCanvas = go.AddComponent<Canvas>();
            itemCanvas.overrideSorting = true;
            itemCanvas.sortingOrder = 110;
            go.AddComponent<GraphicRaycaster>();
        }

        private void AgregarImagenYTexto(RectTransform padre, Sprite icono, string etiqueta, bool destino)
        {
            GameObject iconGo=new GameObject("Ilustracion",typeof(RectTransform),typeof(Image)); iconGo.transform.SetParent(padre,false);
            RectTransform ir=iconGo.GetComponent<RectTransform>(); ir.anchorMin=new Vector2(.18f,.37f); ir.anchorMax=new Vector2(.82f,.94f); ir.offsetMin=ir.offsetMax=Vector2.zero;
            Image img=iconGo.GetComponent<Image>(); img.sprite=icono; img.preserveAspect=true; img.raycastTarget=false;
            GameObject labelGo=new GameObject("Etiqueta",typeof(RectTransform),typeof(TextMeshProUGUI)); labelGo.transform.SetParent(padre,false);
            RectTransform lr=labelGo.GetComponent<RectTransform>(); lr.anchorMin=new Vector2(.04f,.04f); lr.anchorMax=new Vector2(.96f,destino?.36f:.34f); lr.offsetMin=lr.offsetMax=Vector2.zero;
            TMP_Text label=labelGo.GetComponent<TMP_Text>(); label.text=etiqueta; label.font=_fuente; label.fontSize=destino?26:23; label.fontStyle=FontStyles.Bold; label.enableAutoSizing=true; label.fontSizeMin=18; label.fontSizeMax=destino?27:24; label.alignment=TextAlignmentOptions.Center; label.color=new Color(.05f,.15f,.12f); label.raycastTarget=false;
        }

        private void Soltar(Draggable item, int tipo)
        {
            if (item == null || item.Bloqueado) return;
            if (item.Tipo != tipo)
            {
                item.ResetPosition();
                item.transform.localScale = Vector3.one;
                _seleccionada = null;
                string errMsg = "Ese residuo va en otro recipiente. Intenta de nuevo.";
                _vista.MostrarReaccionErrorMecanica(errMsg, 2.2f);
                LocutorSeccionesJuego.HablarSeccion(_vista, "hu18_err");
                if (_presenter != null && RetoSeleccionView.ModoSenasActivo)
                {
                    _presenter.NotificarSeccionSenas("error", "Intenta de nuevo", errMsg);
                }
                return;
            }
            item.Bloqueado = true;
            item.gameObject.SetActive(false); _correctas++;
            if (_correctas >= 1)
            {
                if (_imagenEscena != null && _escenaLimpia != null) _imagenEscena.sprite = _escenaLimpia;
                _vista.MostrarReaccionErrorMecanica("¡Excelente! El hogar quedó limpio y los animales están felices.",3f);
                _presenter.ResolverPorMecanica(0);
            }
        }

        private DropZone BuscarZonaBajoPuntero(Vector2 posicion, Camera camara)
        {
            for (int i = 0; i < _zonas.Count; i++)
            {
                DropZone zona = _zonas[i];
                if (zona != null && zona.Rectangulo != null && ContienePunto(zona.Rectangulo, posicion))
                    return zona;
            }
            return null;
        }

        private void Seleccionar(Draggable item)
        {
            if (item == null || item.Bloqueado) return;
            if (_seleccionada != null && _seleccionada != item) _seleccionada.transform.localScale = Vector3.one;
            _seleccionada = item;
            item.transform.localScale = Vector3.one * 1.08f;
        }

        private TMP_Text Texto(RectTransform p,string txt,Vector2 pos,Vector2 tam,float size){GameObject g=new GameObject("Texto",typeof(RectTransform),typeof(TextMeshProUGUI));g.transform.SetParent(p,false);var r=g.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=tam;var t=g.GetComponent<TMP_Text>();t.text=txt;t.font=_fuente;t.fontSize=size;t.alignment=TextAlignmentOptions.Center;t.color=new Color(.05f,.15f,.12f);t.raycastTarget=false;return t;}

        private TMP_Text TextoTopLeft(RectTransform p,string txt,Vector2 pos,Vector2 tam,float size){TMP_Text t=Texto(p,txt,pos,tam,size);var r=t.rectTransform;r.anchorMin=r.anchorMax=new Vector2(0f,1f);r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=pos;t.fontSizeMin=18;t.fontSizeMax=size;t.enableAutoSizing=true;t.fontStyle=FontStyles.Bold;return t;}

        private sealed class Draggable : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
        {
            public int Tipo;
            public bool Bloqueado;
            public MecanicaHU18ClasificarBasura Owner;
            private Vector2 _origin;
            private RectTransform _r;
            private RectTransform _parent;
            private CanvasGroup _canvasGroup;
            public bool DropProcesado;

            private void Awake()
            {
                _r = transform as RectTransform;
                _parent = _r.parent as RectTransform;
                _canvasGroup = GetComponent<CanvasGroup>();
                _origin = _r.anchoredPosition;
            }

            public void OnBeginDrag(PointerEventData e)
            {
                if (Bloqueado) return;
                DropProcesado = false;
                if (Owner._seleccionada == this) Owner._seleccionada = null;
                if (_canvasGroup != null) _canvasGroup.blocksRaycasts = false;
            }

            public void OnPointerClick(PointerEventData e) => Owner.Seleccionar(this);

            public void OnDrag(PointerEventData e)
            {
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_parent, e.position, e.pressEventCamera, out Vector2 local)) return;
                Vector2 anchorReference = _parent.rect.min + Vector2.Scale(_parent.rect.size, _r.anchorMin);
                _r.anchoredPosition = local - anchorReference;
            }

            public void OnEndDrag(PointerEventData e)
            {
                GameObject hit = e.pointerCurrentRaycast.gameObject;
                DropZone zone = hit != null ? hit.GetComponentInParent<DropZone>() : null;
                if (zone == null) zone = Owner.BuscarZonaBajoPuntero(e.position, e.pressEventCamera);
                if (_canvasGroup != null) _canvasGroup.blocksRaycasts = true;
                if (zone != null)
                {
                    if (!DropProcesado) Owner.Soltar(this, zone.Tipo);
                }
                else ResetPosition();
            }

            public void ResetPosition() => _r.anchoredPosition = _origin;
        }
        private sealed class DropZone : MonoBehaviour, IDropHandler
        {
            public int Tipo;
            public MecanicaHU18ClasificarBasura Owner;
            public RectTransform Rectangulo;

            public void OnDrop(PointerEventData e)
            {
                Draggable item = e.pointerDrag != null ? e.pointerDrag.GetComponent<Draggable>() : null;
                if (item != null)
                {
                    item.DropProcesado = true;
                    Owner.Soltar(item, Tipo);
                }
            }
        }
    }
}
