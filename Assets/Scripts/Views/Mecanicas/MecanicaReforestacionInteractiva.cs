using System.Collections;
using GuardianesAmazonicos.Presenters;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views.Mecanicas
{
    /// <summary>
    /// Juego de «Clasificación Ecológica (¿Cuida ✅ o Daña ❌?) + Reforestación en Vivo»
    /// para Nivel 2 · Escena 10 (HU-21: Proteger el hábitat sembrando árboles).
    /// En lugar de selección múltiple, aparecen 4 cartas una por una; el estudiante decide
    /// deslizando la carta (izquierda = Daña ❌, derecha = Cuida ✅) o tocando el botón
    /// correspondiente. ¡Cada clasificación correcta hace brotar y crecer un árbol real
    /// en el claro de la selva frente a sus ojos!
    /// </summary>
    public sealed class MecanicaReforestacionInteractiva : MecanicaRetoBase
    {
        private struct CartaEcologica
        {
            public string titulo;
            public Sprite sprite;
            public bool cuidaLaSelva;
            public int indiceAudioRelacionado;
            public string explicacionError;
        }

        private static readonly Vector2[] POSICIONES_ARBOL =
        {
            new Vector2(0.22f, 0.14f),
            new Vector2(0.41f, 0.10f),
            new Vector2(0.60f, 0.11f),
            new Vector2(0.78f, 0.15f)
        };

        private static readonly float[] ESCALAS_ARBOL = { 0.80f, 0.96f, 0.92f, 0.82f };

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

            // 1. Marcador superior de árboles sembrados (0/4)
            ConstruirContador(new Vector2(856f, -132f), new Vector2(952f, 52f));

            // 2. Escena superior del claro de tierra fértil donde brotarán los 4 árboles reales
            RedimensionarMarcoYEscena(new Vector2(856f, -192f), new Vector2(952f, 386f), marcoBloqueaRaycast: false);
            _tablero = Vista.ObtenerMarcoEscena();
            if (_tablero == null) _tablero = Vista.ObtenerMarcoContenedor();

            // 3. Preparar mazo de 4 cartas ecológicas (Cuida vs. Daña) usando las ilustraciones del juego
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
                    indiceAudioRelacionado = 0,
                    explicacionError = "Sembrar árboles SÍ cuida la selva: crea refugio y alimento para los animales."
                },
                new CartaEcologica
                {
                    titulo = "Talar los árboles del bosque",
                    sprite = spTalar,
                    cuidaLaSelva = false,
                    indiceAudioRelacionado = 1,
                    explicacionError = "Talar árboles DAÑA la selva porque deja sin hogar a los monos y aves."
                },
                new CartaEcologica
                {
                    titulo = "Arrojar desechos al río",
                    sprite = spDesechos,
                    cuidaLaSelva = false,
                    indiceAudioRelacionado = 2,
                    explicacionError = "Arrojar basura al río DAÑA la selva y contamina el agua de los animales."
                },
                new CartaEcologica
                {
                    titulo = "Cuidar los brotes jóvenes",
                    sprite = spBrote != null ? spBrote : spSembrar,
                    cuidaLaSelva = true,
                    indiceAudioRelacionado = 0,
                    explicacionError = "Cuidar los brotes SÍ ayuda a que crezca un bosque fuerte y sano."
                }
            };
            _arbolesCrecidos = new RectTransform[_cartas.Length];

            // 4. Banner de consigna
            _bannerTexto = CrearBannerInstruccion(
                ContenedorMecanica,
                new Vector2(856f, -590f),
                new Vector2(952f, 52f),
                "Desliza la carta o elige: ¿esta acción DAÑA o CUIDA la selva?");
            _bannerTexto.fontSizeMax = 22f;

            // 5. Botón izquierdo: ❌ DAÑA LA SELVA
            _botonDana = EstiloInterfazJuego.CrearBotonPildora(
                ContenedorMecanica,
                "BotonDanaSelva",
                "✗ DAÑA\nLA SELVA",
                new Vector2(862f, -738f),
                new Vector2(268f, 146f),
                EstiloInterfazJuego.VarianteBoton.Rojo,
                Fuente,
                28f);
            _botonDana.onClick.AddListener(() => EvaluarDecision(false));

            // 6. Botón derecho: ✅ CUIDA LA SELVA
            _botonCuida = EstiloInterfazJuego.CrearBotonPildora(
                ContenedorMecanica,
                "BotonCuidaSelva",
                "✓ CUIDA\nLA SELVA",
                new Vector2(1534f, -738f),
                new Vector2(268f, 146f),
                EstiloInterfazJuego.VarianteBoton.Verde,
                Fuente,
                28f);
            _botonCuida.onClick.AddListener(() => EvaluarDecision(true));

            // 7. Carta deslizable central (entre los dos botones)
            ConstruirCartaCentral(new Vector2(1332f, -812f));
            MostrarCartaActual();
            ActualizarContador();
        }

        private void ConstruirContador(Vector2 posTopLeft, Vector2 tamano)
        {
            GameObject go = new GameObject("ContadorReforestaVF", typeof(RectTransform), typeof(Image), typeof(Outline));
            go.transform.SetParent(ContenedorMecanica, false);
            RectTransform rt = ConfigurarTopLeft(go.transform as RectTransform, posTopLeft, tamano);

            Image bg = go.GetComponent<Image>();
            bg.sprite = Resources.Load<Sprite>("UI/Sprites/PlacaTituloNivel");
            bg.type = bg.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            bg.color = CremaPanel;
            bg.raycastTarget = false;

            Outline o = go.GetComponent<Outline>();
            o.effectColor = BordeDorado;
            o.effectDistance = new Vector2(2.5f, -2.5f);

            GameObject tGo = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
            tGo.transform.SetParent(rt, false);
            ConfigurarTopLeft(tGo.transform as RectTransform, new Vector2(26f, -4f), new Vector2(600f, tamano.y - 8f));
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
                ConfigurarCentroTopLeft(eGo.transform as RectTransform, new Vector2(704f + i * 56f, -tamano.y * 0.5f), new Vector2(40f, 40f));
                Image img = eGo.GetComponent<Image>();
                img.sprite = estrella;
                img.preserveAspect = true;
                img.raycastTarget = false;
                _estrellasArboles[i] = img;
            }
        }

        private void ConstruirCartaCentral(Vector2 centroTopLeft)
        {
            GameObject go = new GameObject("CartaClasificacion", typeof(RectTransform), typeof(Image), typeof(Outline));
            go.transform.SetParent(ContenedorMecanica, false);
            _cartaRect = ConfigurarCentroTopLeft(go.transform as RectTransform, centroTopLeft, new Vector2(342f, 304f));
            _origenCarta = _cartaRect.anchoredPosition;

            Image bg = go.GetComponent<Image>();
            bg.sprite = Resources.Load<Sprite>("UI/Sprites/TarjetaRespuesta");
            bg.type = bg.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            bg.color = Color.white;
            bg.raycastTarget = true;

            Outline o = go.GetComponent<Outline>();
            o.effectColor = BordeDorado;
            o.effectDistance = new Vector2(3f, -3f);

            GameObject imgGo = new GameObject("FotoAccion", typeof(RectTransform), typeof(Image));
            imgGo.transform.SetParent(_cartaRect, false);
            RectTransform irt = imgGo.transform as RectTransform;
            irt.anchorMin = new Vector2(0.08f, 0.24f);
            irt.anchorMax = new Vector2(0.92f, 0.92f);
            irt.offsetMin = Vector2.zero;
            irt.offsetMax = Vector2.zero;
            _cartaImagen = imgGo.GetComponent<Image>();
            _cartaImagen.preserveAspect = true;
            _cartaImagen.raycastTarget = false;

            GameObject txtGo = new GameObject("TituloAccion", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(_cartaRect, false);
            RectTransform trt = txtGo.transform as RectTransform;
            trt.anchorMin = new Vector2(0.06f, 0.04f);
            trt.anchorMax = new Vector2(0.94f, 0.23f);
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            _cartaTitulo = txtGo.GetComponent<TextMeshProUGUI>();
            _cartaTitulo.font = Fuente;
            _cartaTitulo.fontSize = 23f;
            _cartaTitulo.fontSizeMin = 15f;
            _cartaTitulo.fontSizeMax = 23f;
            _cartaTitulo.enableAutoSizing = true;
            _cartaTitulo.fontStyle = FontStyles.Bold;
            _cartaTitulo.alignment = TextAlignmentOptions.Center;
            _cartaTitulo.color = TintaOscura;
            _cartaTitulo.raycastTarget = false;

            // Deslizar izquierda (Daña) o derecha (Cuida) como juego de clasificación táctil
            DeslizadorCarta deslizador = go.AddComponent<DeslizadorCarta>();
            deslizador.Inicializar(_cartaRect, _origenCarta, () => !_transicionando && !_completado, EvaluarDecision);
        }

        private void MostrarCartaActual()
        {
            if (_cartas == null || _indiceCarta >= _cartas.Length || _cartaRect == null) return;
            CartaEcologica c = _cartas[_indiceCarta];
            _cartaRect.anchoredPosition = _origenCarta;
            _cartaRect.localEulerAngles = Vector3.zero;
            _cartaRect.localScale = Vector3.one;
            if (_cartaImagen != null) _cartaImagen.sprite = c.sprite;
            if (_cartaTitulo != null) _cartaTitulo.text = c.titulo;
        }

        private void Update()
        {
            if (_arbolesCrecidos == null || PanelConfiguracionAccesibilidad.MovimientoReducidoActivo) return;
            float t = Time.unscaledTime;
            for (int i = 0; i < _arbolesCrecidos.Length; i++)
            {
                RectTransform a = _arbolesCrecidos[i];
                if (a == null || a.localScale.x < 0.65f) continue;
                a.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 2.5f + i * 1.2f) * 2.1f);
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

            // Clasificación incorrecta: sacudir carta y explicar con voz amable
            StartCoroutine(SacudirCarta());
            if (_bannerTexto != null) _bannerTexto.text = actual.explicacionError;
            ReportarError(actual.indiceAudioRelacionado, actual.explicacionError);
        }

        private IEnumerator AnimarAciertoYCrecerArbol(bool haciaDerecha, int idxArbol)
        {
            // Volar la carta hacia el botón verde o rojo
            Vector2 inicio = _cartaRect.anchoredPosition;
            Vector2 destino = _origenCarta + new Vector2(haciaDerecha ? 260f : -260f, 20f);
            float dur = PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.12f : 0.28f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                _cartaRect.anchoredPosition = Vector2.Lerp(inicio, destino, u);
                _cartaRect.localScale = Vector3.one * Mathf.Lerp(1f, 0.35f, u);
                _cartaRect.localEulerAngles = new Vector3(0f, 0f, (haciaDerecha ? -18f : 18f) * u);
                yield return null;
            }

            // ¡Hacer brotar un árbol amazónico real en el claro!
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
                yield return new WaitForSecondsRealtime(PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.25f : 0.95f);
                if (Efectos != null && _tablero != null) Efectos.LanzarDestellos(_tablero, Vector2.zero, new Color(1f, 0.90f, 0.25f, 1f), 20);
                yield return new WaitForSecondsRealtime(0.4f);
                CompletarReto(Configuracion.IndiceCorrecto);
                yield break;
            }

            if (_bannerTexto != null) _bannerTexto.text = "¡Muy bien! Creció un árbol nuevo. Ahora clasifica la siguiente acción:";
            MostrarCartaActual();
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
            rt.sizeDelta = new Vector2(246f, 268f);
            rt.localScale = Vector3.zero;

            Image img = go.GetComponent<Image>();
            img.sprite = spriteArbol;
            img.preserveAspect = true;
            img.raycastTarget = false;
            _arbolesCrecidos[idx] = rt;

            if (Efectos != null) Efectos.LanzarDestellos(rt, new Vector2(0f, 95f), VerdeBrillo, 12);

            float escFinal = ESCALAS_ARBOL[idx];
            if (PanelConfiguracionAccesibilidad.MovimientoReducidoActivo)
            {
                rt.localScale = Vector3.one * escFinal;
                yield break;
            }

            const float dur = 0.62f;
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
            while (t < 0.28f)
            {
                t += Time.unscaledDeltaTime;
                float dx = Mathf.Sin(t * 46f) * 16f * (1f - t / 0.28f);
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

        private sealed class DeslizadorCarta : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
        {
            private RectTransform _rect;
            private Vector2 _origen;
            private System.Func<bool> _permitido;
            private System.Action<bool> _alDecidir;
            private float _inicioX;

            public void Inicializar(RectTransform rect, Vector2 origen, System.Func<bool> permitido, System.Action<bool> alDecidir)
            {
                _rect = rect;
                _origen = origen;
                _permitido = permitido;
                _alDecidir = alDecidir;
            }

            public void OnBeginDrag(PointerEventData eventData)
            {
                if (_permitido == null || !_permitido()) return;
                _inicioX = eventData.position.x;
            }

            public void OnDrag(PointerEventData eventData)
            {
                if (_rect == null || _permitido == null || !_permitido()) return;
                float dx = Mathf.Clamp((eventData.position.x - _inicioX) * 1.15f, -240f, 240f);
                _rect.anchoredPosition = _origen + new Vector2(dx, 0f);
                _rect.localEulerAngles = new Vector3(0f, 0f, -dx * 0.055f);
            }

            public void OnEndDrag(PointerEventData eventData)
            {
                if (_rect == null || _permitido == null || !_permitido()) return;
                float dx = _rect.anchoredPosition.x - _origen.x;
                if (dx >= 90f)
                {
                    _alDecidir?.Invoke(true);
                }
                else if (dx <= -90f)
                {
                    _alDecidir?.Invoke(false);
                }
                else
                {
                    _rect.anchoredPosition = _origen;
                    _rect.localEulerAngles = Vector3.zero;
                }
            }
        }
    }
}
