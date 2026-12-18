using System.Collections;
using GuardianesAmazonicos.Presenters;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views.Mecanicas
{
    /// <summary>
    /// Juego de «Clasificación Ecológica (¿Cuida o Daña?) + Reforestación en Vivo»
    /// para Nivel 2 · Escena 10 (HU-21: Proteger el hábitat sembrando árboles).
    /// Claro 16:9 exacto sin huecos, botones limpios sin glifos faltantes, placas sin hojas
    /// sobre el texto, y lectura + lengua de señas sincronizadas para cada una de las 4 cartas.
    /// </summary>
    public sealed class MecanicaReforestacionInteractiva : MecanicaRetoBase
    {
        private struct CartaEcologica
        {
            public string titulo;
            public Sprite sprite;
            public bool cuidaLaSelva;
            public string claveAudioCarta;
            public string claveAudioError;
            public string sufijoSenas;
            public string explicacionError;
        }

        private static readonly Vector2[] POSICIONES_ARBOL =
        {
            new Vector2(0.24f, 0.14f),
            new Vector2(0.42f, 0.10f),
            new Vector2(0.60f, 0.11f),
            new Vector2(0.76f, 0.15f)
        };

        private static readonly float[] ESCALAS_ARBOL = { 0.78f, 0.94f, 0.90f, 0.80f };

        private ProtegerHabitatArbolesPresenter _presenterArboles;
        private RectTransform _tablero;
        private CartaEcologica[] _cartas;
        private RectTransform[] _arbolesCrecidos;
        private int _indiceCarta;
        private bool _transicionando;
        private bool _completado;

        private RectTransform _cartaRect;
        private Image _cartaImagen;
        private TMP_Text _cartaTitulo;
        private Vector2 _origenCarta;

        private Button _botonDana;
        private Button _botonCuida;
        private TMP_Text _textoContador;
        private TMP_Text _bannerTexto;
        private Image[] _estrellasArboles;

        protected override void ConstruirMecanica()
        {
            _presenterArboles = Presenter as ProtegerHabitatArbolesPresenter;

            // 1. Marcador superior limpio
            ConstruirContador(new Vector2(858f, -130f), new Vector2(944f, 52f));

            // 2. Marco, máscara redondeada (ImagenPrincipal) y fotografía (EscenaPregunta) en 16:9 exacto
            RedimensionarMarcoYEscena(new Vector2(928f, -190f), new Vector2(804f, 452f), marcoBloqueaRaycast: false);
            _tablero = ObtenerTableroEscena();

            Sprite[] sprites = Configuracion.ImagenesOpciones;
            Sprite spSembrar = sprites != null && sprites.Length > 0 ? sprites[0] : null;
            Sprite spTalar = sprites != null && sprites.Length > 1 ? sprites[1] : null;
            Sprite spDesechos = sprites != null && sprites.Length > 2 ? sprites[2] : null;
            Sprite spBrote = CargarProp("prop_brote_semilla");

            _cartas = new[]
            {
                new CartaEcologica
                {
                    titulo = "Sembrar nuevos árboles",
                    sprite = spSembrar != null ? spSembrar : spBrote,
                    cuidaLaSelva = true,
                    claveAudioCarta = "s210_carta_1",
                    claveAudioError = "s210_err_1",
                    sufijoSenas = "carta1",
                    explicacionError = "Sembrar árboles SÍ cuida la selva: crea refugio y alimento para los animales."
                },
                new CartaEcologica
                {
                    titulo = "Talar los árboles del bosque",
                    sprite = spTalar,
                    cuidaLaSelva = false,
                    claveAudioCarta = "s210_carta_2",
                    claveAudioError = "s210_err_2",
                    sufijoSenas = "carta2",
                    explicacionError = "Talar árboles DAÑA la selva porque deja sin hogar a los monos y aves."
                },
                new CartaEcologica
                {
                    titulo = "Arrojar desechos al río",
                    sprite = spDesechos,
                    cuidaLaSelva = false,
                    claveAudioCarta = "s210_carta_3",
                    claveAudioError = "s210_err_3",
                    sufijoSenas = "carta3",
                    explicacionError = "Arrojar basura al río DAÑA la selva y contamina el agua de los animales."
                },
                new CartaEcologica
                {
                    titulo = "Cuidar los brotes jóvenes",
                    sprite = spBrote != null ? spBrote : spSembrar,
                    cuidaLaSelva = true,
                    claveAudioCarta = "s210_carta_4",
                    claveAudioError = "s210_err_4",
                    sufijoSenas = "carta4",
                    explicacionError = "Cuidar los brotes jóvenes SÍ ayuda a que crezca un bosque sano."
                }
            };
            _arbolesCrecidos = new RectTransform[_cartas.Length];

            // 3. Banner intermedio limpio (tocarlo lee y traduce en LSEC la carta actual)
            _bannerTexto = CrearBannerInstruccion(
                ContenedorMecanica,
                new Vector2(858f, -650f),
                new Vector2(944f, 48f),
                "Desliza la carta o toca un botón: ¿esta acción DAÑA o CUIDA la selva?");
            _bannerTexto.fontSizeMax = 21f;
            if (_bannerTexto != null && _bannerTexto.transform.parent != null)
            {
                GameObject bannerObj = _bannerTexto.transform.parent.gameObject;
                RoundedRectangleGraphic g = bannerObj.GetComponent<RoundedRectangleGraphic>();
                if (g != null) g.raycastTarget = true;
                Button btnBanner = bannerObj.GetComponent<Button>() ?? bannerObj.AddComponent<Button>();
                btnBanner.transition = Selectable.Transition.None;
                btnBanner.onClick.AddListener(LeerCartaActual);
            }

            // 4. Botones rojo y verde sin símbolos no soportados (adiós cuadritos □)
            _botonDana = EstiloInterfazJuego.CrearBotonPildora(
                ContenedorMecanica,
                "BotonDanaSelva",
                "DAÑA\nLA SELVA",
                new Vector2(864f, -778f),
                new Vector2(268f, 144f),
                EstiloInterfazJuego.VarianteBoton.Rojo,
                Fuente,
                28f);
            _botonDana.onClick.AddListener(() => EvaluarDecision(false));

            _botonCuida = EstiloInterfazJuego.CrearBotonPildora(
                ContenedorMecanica,
                "BotonCuidaSelva",
                "CUIDA\nLA SELVA",
                new Vector2(1528f, -778f),
                new Vector2(268f, 144f),
                EstiloInterfazJuego.VarianteBoton.Verde,
                Fuente,
                28f);
            _botonCuida.onClick.AddListener(() => EvaluarDecision(true));

            // 5. Carta deslizable central
            ConstruirCartaCentral(new Vector2(1330f, -848f));
            MostrarCartaActual(anunciarConVoz: false);
            ActualizarContador();
        }

        private void ConstruirContador(Vector2 posTopLeft, Vector2 tamano)
        {
            RectTransform rt = CrearPanelLimpio(ContenedorMecanica, "ContadorReforestaVF", posTopLeft, tamano);

            GameObject tGo = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
            tGo.transform.SetParent(rt, false);
            ConfigurarTopLeft(tGo.transform as RectTransform, new Vector2(28f, -6f), new Vector2(600f, tamano.y - 12f));
            _textoContador = tGo.GetComponent<TextMeshProUGUI>();
            _textoContador.font = Fuente;
            _textoContador.fontSize = 24f;
            _textoContador.fontStyle = FontStyles.Bold;
            _textoContador.alignment = TextAlignmentOptions.MidlineLeft;
            _textoContador.color = VerdeSelva;
            _textoContador.raycastTarget = false;

            Sprite estrella = EfectosAmbienteSelva.ObtenerSpriteEstrella();
            _estrellasArboles = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                GameObject eGo = new GameObject("EstrellaBosque_" + i, typeof(RectTransform), typeof(Image));
                eGo.transform.SetParent(rt, false);
                ConfigurarCentroTopLeft(eGo.transform as RectTransform, new Vector2(704f + i * 54f, -tamano.y * 0.5f), new Vector2(38f, 38f));
                Image img = eGo.GetComponent<Image>();
                img.sprite = estrella;
                img.preserveAspect = true;
                img.raycastTarget = false;
                _estrellasArboles[i] = img;
            }
        }

        private void ConstruirCartaCentral(Vector2 centroTopLeft)
        {
            GameObject go = new GameObject("CartaClasificacion", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(ContenedorMecanica, false);
            _cartaRect = ConfigurarCentroTopLeft(go.transform as RectTransform, centroTopLeft, new Vector2(334f, 274f));
            _origenCarta = _cartaRect.anchoredPosition;

            Image bg = go.GetComponent<Image>();
            bg.sprite = Resources.Load<Sprite>("UI/Sprites/TarjetaRespuesta");
            bg.type = bg.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            bg.color = Color.white;
            bg.raycastTarget = true;

            GameObject imgGo = new GameObject("FotoAccion", typeof(RectTransform), typeof(Image));
            imgGo.transform.SetParent(_cartaRect, false);
            RectTransform irt = imgGo.transform as RectTransform;
            irt.anchorMin = new Vector2(0.08f, 0.25f);
            irt.anchorMax = new Vector2(0.92f, 0.92f);
            irt.offsetMin = Vector2.zero;
            irt.offsetMax = Vector2.zero;
            _cartaImagen = imgGo.GetComponent<Image>();
            _cartaImagen.preserveAspect = true;
            _cartaImagen.raycastTarget = false;

            GameObject txtGo = new GameObject("TituloAccion", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(_cartaRect, false);
            RectTransform trt = txtGo.transform as RectTransform;
            trt.anchorMin = new Vector2(0.06f, 0.05f);
            trt.anchorMax = new Vector2(0.94f, 0.24f);
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            _cartaTitulo = txtGo.GetComponent<TextMeshProUGUI>();
            _cartaTitulo.font = Fuente;
            _cartaTitulo.fontSize = 22f;
            _cartaTitulo.fontSizeMin = 15f;
            _cartaTitulo.fontSizeMax = 22f;
            _cartaTitulo.enableAutoSizing = true;
            _cartaTitulo.fontStyle = FontStyles.Bold;
            _cartaTitulo.alignment = TextAlignmentOptions.Center;
            _cartaTitulo.color = TintaOscura;
            _cartaTitulo.raycastTarget = false;

            DeslizadorCarta deslizador = go.AddComponent<DeslizadorCarta>();
            deslizador.Inicializar(_cartaRect, _origenCarta, () => !_transicionando && !_completado, EvaluarDecision, LeerCartaActual);
        }

        private void LeerCartaActual()
        {
            if (_cartas == null || _indiceCarta >= _cartas.Length) return;
            CartaEcologica c = _cartas[_indiceCarta];
            HablarYTraducirSeccion(c.claveAudioCarta, c.sufijoSenas, "Carta " + (_indiceCarta + 1) + "/4", c.titulo + ": ¿cuida o daña la selva?");
        }

        private void MostrarCartaActual(bool anunciarConVoz)
        {
            if (_cartas == null || _indiceCarta >= _cartas.Length || _cartaRect == null) return;
            CartaEcologica c = _cartas[_indiceCarta];
            _cartaRect.anchoredPosition = _origenCarta;
            _cartaRect.localEulerAngles = Vector3.zero;
            _cartaRect.localScale = Vector3.one;
            if (_cartaImagen != null) _cartaImagen.sprite = c.sprite;
            if (_cartaTitulo != null) _cartaTitulo.text = c.titulo;

            if (anunciarConVoz)
            {
                LeerCartaActual();
            }
        }

        private void Update()
        {
            if (_arbolesCrecidos == null || PanelConfiguracionAccesibilidad.MovimientoReducidoActivo) return;
            float t = Time.unscaledTime;
            for (int i = 0; i < _arbolesCrecidos.Length; i++)
            {
                RectTransform a = _arbolesCrecidos[i];
                if (a == null || a.localScale.x < 0.65f) continue;
                a.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 2.4f + i * 1.2f) * 1.8f);
            }
        }

        private void EvaluarDecision(bool eligioCuida)
        {
            if (_transicionando || _completado || _cartas == null || _indiceCarta >= _cartas.Length) return;

            CartaEcologica actual = _cartas[_indiceCarta];
            if (eligioCuida == actual.cuidaLaSelva)
            {
                _transicionando = true;
                StartCoroutine(AnimarAciertoYCrecerArbol(eligioCuida, _indiceCarta));
                return;
            }

            StartCoroutine(SacudirCarta());
            if (_bannerTexto != null) _bannerTexto.text = actual.explicacionError;
            string sufErr = "err" + (_indiceCarta + 1);
            ReaccionarErrorSuave(actual.explicacionError, actual.claveAudioError, sufErr, "Vuelve a pensar");
        }

        private IEnumerator AnimarAciertoYCrecerArbol(bool haciaDerecha, int idxArbol)
        {
            Vector2 inicio = _cartaRect.anchoredPosition;
            Vector2 destino = _origenCarta + new Vector2(haciaDerecha ? 240f : -240f, 16f);
            float dur = PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.12f : 0.26f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                _cartaRect.anchoredPosition = Vector2.Lerp(inicio, destino, u);
                _cartaRect.localScale = Vector3.one * Mathf.Lerp(1f, 0.38f, u);
                _cartaRect.localEulerAngles = new Vector3(0f, 0f, (haciaDerecha ? -14f : 14f) * u);
                yield return null;
            }

            StartCoroutine(HacerBrotarArbol(idxArbol));
            _indiceCarta++;
            ActualizarContador();

            if (_indiceCarta >= _cartas.Length)
            {
                _completado = true;
                _cartaRect.gameObject.SetActive(false);
                if (_botonCuida != null) _botonCuida.interactable = false;
                if (_botonDana != null) _botonDana.interactable = false;
                if (_bannerTexto != null) _bannerTexto.text = "¡Bosque lleno de vida! Clasificaste todas las acciones y crecieron 4 árboles";

                if (_presenterArboles != null) _presenterArboles.MarcarArbolesSembradosEnVivo(true);
                yield return new WaitForSecondsRealtime(PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.25f : 0.90f);
                if (Efectos != null && _tablero != null) Efectos.LanzarDestellos(_tablero, Vector2.zero, new Color(1f, 0.90f, 0.25f, 1f), 18);
                yield return new WaitForSecondsRealtime(0.4f);
                CompletarReto(Configuracion.IndiceCorrecto);
                yield break;
            }

            if (_bannerTexto != null) _bannerTexto.text = "¡Muy bien! Creció un árbol nuevo. Ahora clasifica la siguiente acción:";
            MostrarCartaActual(anunciarConVoz: true);
            _transicionando = false;
        }

        private IEnumerator HacerBrotarArbol(int idx)
        {
            Sprite spriteArbol = _presenterArboles != null ? _presenterArboles.SpriteArbolCreciente : null;
            if (spriteArbol == null || _tablero == null || idx < 0 || idx >= POSICIONES_ARBOL.Length) yield break;

            GameObject go = new GameObject("ArbolBosque_" + idx, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_tablero, false);
            RectTransform rt = go.transform as RectTransform;
            rt.anchorMin = POSICIONES_ARBOL[idx];
            rt.anchorMax = POSICIONES_ARBOL[idx];
            rt.pivot = new Vector2(0.5f, 0.08f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(236f, 256f);
            rt.localScale = Vector3.zero;

            Image img = go.GetComponent<Image>();
            img.sprite = spriteArbol;
            img.preserveAspect = true;
            img.raycastTarget = false;
            _arbolesCrecidos[idx] = rt;

            if (Efectos != null) Efectos.LanzarDestellos(rt, new Vector2(0f, 90f), VerdeBrillo, 12);

            float escFinal = ESCALAS_ARBOL[idx];
            if (PanelConfiguracionAccesibilidad.MovimientoReducidoActivo)
            {
                rt.localScale = Vector3.one * escFinal;
                yield break;
            }

            const float dur = 0.60f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                float inv = u - 1f;
                float easeBack = 1f + 2.70158f * inv * inv * inv + 1.70158f * inv * inv;
                rt.localScale = Vector3.one * (easeBack * escFinal);
                yield return null;
            }
            rt.localScale = Vector3.one * escFinal;
        }

        private IEnumerator SacudirCarta()
        {
            if (_cartaRect == null || PanelConfiguracionAccesibilidad.MovimientoReducidoActivo)
            {
                if (_cartaRect != null) _cartaRect.anchoredPosition = _origenCarta;
                yield break;
            }

            float t = 0f;
            while (t < 0.25f)
            {
                t += Time.unscaledDeltaTime;
                float dx = Mathf.Sin(t * 45f) * 14f * (1f - t / 0.25f);
                _cartaRect.anchoredPosition = _origenCarta + new Vector2(dx, 0f);
                yield return null;
            }
            _cartaRect.anchoredPosition = _origenCarta;
            _cartaRect.localEulerAngles = Vector3.zero;
        }

        private void ActualizarContador()
        {
            if (_textoContador != null) _textoContador.text = "Árboles creciendo en la selva: " + _indiceCarta + " / 4";
            if (_estrellasArboles != null)
            {
                for (int i = 0; i < _estrellasArboles.Length; i++)
                {
                    if (_estrellasArboles[i] == null) continue;
                    bool ganada = i < _indiceCarta;
                    _estrellasArboles[i].color = ganada ? Color.white : new Color(0.75f, 0.75f, 0.72f, 0.38f);
                    _estrellasArboles[i].transform.localScale = ganada ? Vector3.one * 1.12f : Vector3.one * 0.88f;
                }
            }
        }

        private sealed class DeslizadorCarta : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
        {
            private RectTransform _rect;
            private Vector2 _origen;
            private System.Func<bool> _permitido;
            private System.Action<bool> _alDecidir;
            private System.Action _alTocar;
            private float _inicioX;
            private bool _arrastro;

            public void Inicializar(RectTransform rect, Vector2 origen, System.Func<bool> permitido, System.Action<bool> alDecidir, System.Action alTocar)
            {
                _rect = rect;
                _origen = origen;
                _permitido = permitido;
                _alDecidir = alDecidir;
                _alTocar = alTocar;
            }

            public void OnPointerClick(PointerEventData e)
            {
                if (_arrastro) return;
                _alTocar?.Invoke();
            }

            public void OnBeginDrag(PointerEventData e)
            {
                if (_permitido == null || !_permitido()) return;
                _arrastro = true;
                _inicioX = e.position.x;
            }

            public void OnDrag(PointerEventData e)
            {
                if (_rect == null || _permitido == null || !_permitido()) return;
                float dx = Mathf.Clamp((e.position.x - _inicioX) * 1.15f, -230f, 230f);
                _rect.anchoredPosition = _origen + new Vector2(dx, 0f);
                _rect.localEulerAngles = new Vector3(0f, 0f, -dx * 0.05f);
            }

            public void OnEndDrag(PointerEventData e)
            {
                if (_rect == null || _permitido == null || !_permitido()) { _arrastro = false; return; }
                float dx = _rect.anchoredPosition.x - _origen.x;
                _arrastro = false;
                if (dx >= 85f) _alDecidir?.Invoke(true);
                else if (dx <= -85f) _alDecidir?.Invoke(false);
                else
                {
                    _rect.anchoredPosition = _origen;
                    _rect.localEulerAngles = Vector3.zero;
                }
            }
        }
    }
}
