using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace GuardianesAmazonicos.Views.Mecanicas
{
    /// <summary>
    /// Minijuego Arcade creativo para Nivel 1 · Escena 9 (HU-09: Identificar el plátano).
    /// En vez de selección pasiva, frutos amazónicos caen suavemente desde la copa de los
    /// árboles y el estudiante mueve su canasta amazónica (con ratón, dedo, teclas ←/→
    /// o tocando directamente los plátanos) para atrapar 4 plátanos y evitar cacao y heliconia.
    /// </summary>
    public sealed class MecanicaCosechaCanasta : MecanicaRetoBase
    {
        private const int META_PLATANOS = 4;
        private const float INTERVALO_CAIDA = 1.28f;

        private sealed class FrutoCayendo
        {
            public RectTransform rect;
            public int indiceOpcion;
            public bool esPlatano;
            public float velocidadY;
            public float rotacionVel;
            public bool consumido;
        }

        private RectTransform _arena;
        private RectTransform _canastaRect;
        private TMP_Text _textoContador;
        private TMP_Text _bannerTexto;
        private Image[] _estrellasMeta;
        private readonly List<FrutoCayendo> _frutos = new List<FrutoCayendo>();
        private Sprite[] _spritesOpciones;
        private int _indicePlatano;
        private int _atrapados;
        private float _temporizadorSpawn;
        private float _canastaXObjetivo;
        private bool _completado;
        private bool _pausado;

        protected override void ConstruirMecanica()
        {
            _spritesOpciones = Configuracion.ImagenesOpciones;
            _indicePlatano = Configuracion.IndiceCorrecto;
            if (_spritesOpciones == null || _spritesOpciones.Length < 3) return;

            // 1. Marcador superior de cosecha con 4 estrellas
            ConstruirMarcadorCosecha(new Vector2(842f, -134f), new Vector2(996f, 54f));

            // 2. Arena grande de cosecha usando el paisaje amazónico
            RedimensionarMarcoYEscena(new Vector2(842f, -196f), new Vector2(996f, 670f), marcoBloqueaRaycast: false);
            _arena = Vista.ObtenerMarcoEscena();
            if (_arena == null) _arena = Vista.ObtenerMarcoContenedor();
            if (_arena == null) return;

            // Recortar frutos dentro de la arena
            if (_arena.GetComponent<RectMask2D>() == null) _arena.gameObject.AddComponent<RectMask2D>();

            // Detector de puntero para mover la canasta suavemente con ratón o dedo
            ControladorCanastaPuntero ctrl = _arena.gameObject.AddComponent<ControladorCanastaPuntero>();
            ctrl.Inicializar(_arena, xLocal => _canastaXObjetivo = xLocal);

            // 3. Canasta amazónica móvil en la base de la arena
            GameObject canastaGo = new GameObject("CanastaMovil", typeof(RectTransform), typeof(Image));
            canastaGo.transform.SetParent(_arena, false);
            _canastaRect = canastaGo.transform as RectTransform;
            _canastaRect.anchorMin = new Vector2(0.5f, 0f);
            _canastaRect.anchorMax = new Vector2(0.5f, 0f);
            _canastaRect.pivot = new Vector2(0.5f, 0.15f);
            _canastaRect.anchoredPosition = new Vector2(0f, 24f);
            _canastaRect.sizeDelta = new Vector2(188f, 166f);

            Image imgCanasta = canastaGo.GetComponent<Image>();
            imgCanasta.sprite = CargarProp("prop_canasta_amazonica");
            imgCanasta.preserveAspect = true;
            imgCanasta.raycastTarget = false;

            // 4. Banner de control debajo de la arena
            _bannerTexto = CrearBannerInstruccion(
                ContenedorMecanica,
                new Vector2(842f, -884f),
                new Vector2(996f, 74f),
                "Mueve la canasta (o toca los plátanos que caen) para atrapar 4 PLÁTANOS");

            _temporizadorSpawn = 0.35f;
            ActualizarMarcador();
        }

        private void ConstruirMarcadorCosecha(Vector2 posTopLeft, Vector2 tamano)
        {
            GameObject go = new GameObject("MarcadorCosecha", typeof(RectTransform), typeof(Image), typeof(Outline));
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
            ConfigurarTopLeft(tGo.transform as RectTransform, new Vector2(28f, -4f), new Vector2(560f, tamano.y - 8f));
            _textoContador = tGo.GetComponent<TextMeshProUGUI>();
            _textoContador.font = Fuente;
            _textoContador.fontSize = 25f;
            _textoContador.fontStyle = FontStyles.Bold;
            _textoContador.alignment = TextAlignmentOptions.MidlineLeft;
            _textoContador.color = VerdeSelva;
            _textoContador.raycastTarget = false;

            Sprite estrella = EfectosAmbienteSelva.ObtenerSpriteEstrella();
            _estrellasMeta = new Image[META_PLATANOS];
            for (int i = 0; i < META_PLATANOS; i++)
            {
                GameObject eGo = new GameObject("EstrellaPlatano_" + i, typeof(RectTransform), typeof(Image));
                eGo.transform.SetParent(rt, false);
                ConfigurarCentroTopLeft(eGo.transform as RectTransform, new Vector2(746f + i * 56f, -tamano.y * 0.5f), new Vector2(42f, 42f));
                Image img = eGo.GetComponent<Image>();
                img.sprite = estrella;
                img.preserveAspect = true;
                img.raycastTarget = false;
                _estrellasMeta[i] = img;
            }
        }

        private void Update()
        {
            if (_arena == null || _canastaRect == null || _completado) return;

            // Pausar automáticamente si hay un modal abierto (Pista, Señas, Configuración)
            _pausado = Vista.PistaVisible || Vista.SenasVisibles || Vista.ConfiguracionVisible || Vista.EstadoCorrectoVisible;
            if (_pausado) return;

            float dt = Time.unscaledDeltaTime;
            float limiteX = Mathf.Max(140f, (_arena.rect.width * 0.5f) - 96f);

            // Soporte de teclado compatible con Unity 6 Input System (flechas o A/D)
            float ejeTeclado = LeerEjeHorizontalTeclado();
            if (Mathf.Abs(ejeTeclado) > 0.01f)
            {
                _canastaXObjetivo += ejeTeclado * 620f * dt;
            }

            _canastaXObjetivo = Mathf.Clamp(_canastaXObjetivo, -limiteX, limiteX);
            Vector2 posCanasta = _canastaRect.anchoredPosition;
            posCanasta.x = Mathf.Lerp(posCanasta.x, _canastaXObjetivo, Mathf.Clamp01(dt * 14f));
            _canastaRect.anchoredPosition = posCanasta;

            // Generar nuevos frutos suavemente
            _temporizadorSpawn -= dt;
            if (_temporizadorSpawn <= 0f && _frutos.Count < 6)
            {
                GenerarFruto(limiteX);
                _temporizadorSpawn = PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? INTERVALO_CAIDA * 1.45f : INTERVALO_CAIDA;
            }

            // Actualizar caída y colisión con la canasta
            float alturaArena = Mathf.Max(320f, _arena.rect.height);
            float yCanasta = 95f; // desde el borde inferior de la arena

            for (int i = _frutos.Count - 1; i >= 0; i--)
            {
                FrutoCayendo f = _frutos[i];
                if (f.consumido || f.rect == null)
                {
                    _frutos.RemoveAt(i);
                    continue;
                }

                Vector2 p = f.rect.anchoredPosition;
                float multVel = PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.62f : 1f;
                p.y -= f.velocidadY * multVel * dt;
                f.rect.anchoredPosition = p;
                if (!PanelConfiguracionAccesibilidad.MovimientoReducidoActivo)
                {
                    f.rect.Rotate(0f, 0f, f.rotacionVel * dt);
                }

                // Coordenada Y desde abajo
                float yDesdeAbajo = alturaArena + p.y;
                if (yDesdeAbajo <= yCanasta + 58f && yDesdeAbajo >= yCanasta - 48f &&
                    Mathf.Abs(p.x - posCanasta.x) <= 104f)
                {
                    ProcesarCaptura(f);
                    _frutos.RemoveAt(i);
                    continue;
                }

                if (yDesdeAbajo < -70f)
                {
                    Destroy(f.rect.gameObject);
                    _frutos.RemoveAt(i);
                }
            }
        }

        private void GenerarFruto(float limiteX)
        {
            // 58% plátanos, 21% cacao, 21% heliconia para que el juego sea ágil y divertido
            int opcion;
            float r = Random.value;
            if (r < 0.58f)
            {
                opcion = _indicePlatano;
            }
            else
            {
                int otro1 = (_indicePlatano + 1) % _spritesOpciones.Length;
                int otro2 = (_indicePlatano + 2) % _spritesOpciones.Length;
                opcion = r < 0.79f ? otro1 : otro2;
            }

            GameObject go = new GameObject("FrutoCayendo_" + opcion, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(_arena, false);
            // Colocar detrás de la canasta
            if (_canastaRect != null) go.transform.SetSiblingIndex(_canastaRect.GetSiblingIndex());

            RectTransform rt = go.transform as RectTransform;
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(Random.Range(-limiteX + 20f, limiteX - 20f), 46f);
            rt.sizeDelta = new Vector2(118f, 118f);

            Image img = go.GetComponent<Image>();
            img.sprite = _spritesOpciones[opcion];
            img.preserveAspect = true;
            img.raycastTarget = true;

            FrutoCayendo fruto = new FrutoCayendo
            {
                rect = rt,
                indiceOpcion = opcion,
                esPlatano = opcion == _indicePlatano,
                velocidadY = Random.Range(145f, 205f),
                rotacionVel = Random.Range(-35f, 35f)
            };

            // Modo accesible: también se puede tocar directamente un fruto que cae para meterlo en la canasta
            Button btn = go.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() =>
            {
                if (_completado || fruto.consumido) return;
                _canastaXObjetivo = fruto.rect.anchoredPosition.x;
                ProcesarCaptura(fruto);
            });

            _frutos.Add(fruto);
        }

        private void ProcesarCaptura(FrutoCayendo fruto)
        {
            if (fruto.consumido) return;
            fruto.consumido = true;
            if (fruto.rect != null) Destroy(fruto.rect.gameObject);

            if (fruto.esPlatano)
            {
                _atrapados++;
                ActualizarMarcador();
                StartCoroutine(AnimarReboteCanasta(true));
                if (Efectos != null && _canastaRect != null)
                {
                    Efectos.LanzarDestellos(_canastaRect, new Vector2(0f, 65f), new Color(1f, 0.90f, 0.25f, 1f), 12);
                }

                if (_atrapados >= META_PLATANOS)
                {
                    _completado = true;
                    LimpiarFrutosRestantes();
                    if (_bannerTexto != null) _bannerTexto.text = "¡Cosecha completa! Atrapaste los 4 plátanos amazónicos";
                    StartCoroutine(FinalizarCosecha());
                }
                else
                {
                    int faltan = META_PLATANOS - _atrapados;
                    if (_bannerTexto != null)
                    {
                        _bannerTexto.text = faltan == 1
                            ? "¡Buenísimo! Solo falta 1 plátano amarillo"
                            : "¡Súper! Atrapaste un plátano. Faltan " + faltan;
                    }
                }
                return;
            }

            // Atrapó cacao o heliconia: aviso amable instantáneo sin quitar progreso (RNF-05)
            StartCoroutine(AnimarReboteCanasta(false));
            string nombre = Configuracion.Opciones != null && fruto.indiceOpcion < Configuracion.Opciones.Length
                ? Configuracion.Opciones[fruto.indiceOpcion]
                : "esa planta";
            if (_bannerTexto != null)
            {
                _bannerTexto.text = "¡Uy, eso es " + nombre + "! Esquívala y atrapa solo el plátano amarillo y curvo";
            }
            Presenter.ReproducirPronunciacionOpcion(fruto.indiceOpcion);
        }

        private void ActualizarMarcador()
        {
            if (_textoContador != null)
            {
                _textoContador.text = "Plátanos atrapados: " + _atrapados + " / " + META_PLATANOS;
            }

            if (_estrellasMeta != null)
            {
                for (int i = 0; i < _estrellasMeta.Length; i++)
                {
                    if (_estrellasMeta[i] == null) continue;
                    bool ganada = i < _atrapados;
                    _estrellasMeta[i].color = ganada ? Color.white : new Color(0.75f, 0.75f, 0.72f, 0.38f);
                    _estrellasMeta[i].transform.localScale = ganada ? Vector3.one * 1.12f : Vector3.one * 0.88f;
                }
            }
        }

        private IEnumerator AnimarReboteCanasta(bool acierto)
        {
            if (_canastaRect == null || PanelConfiguracionAccesibilidad.MovimientoReducidoActivo) yield break;
            float t = 0f;
            while (t < 0.24f)
            {
                t += Time.unscaledDeltaTime;
                float u = t / 0.24f;
                if (acierto)
                {
                    float s = 1f + Mathf.Sin(u * Mathf.PI) * 0.16f;
                    _canastaRect.localScale = new Vector3(s, 1f + Mathf.Sin(u * Mathf.PI) * 0.10f, 1f);
                }
                else
                {
                    _canastaRect.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(u * Mathf.PI * 3f) * 9f);
                }
                yield return null;
            }
            _canastaRect.localScale = Vector3.one;
            _canastaRect.localEulerAngles = Vector3.zero;
        }

        private void LimpiarFrutosRestantes()
        {
            for (int i = 0; i < _frutos.Count; i++)
            {
                if (_frutos[i].rect != null) Destroy(_frutos[i].rect.gameObject);
            }
            _frutos.Clear();
        }

        private IEnumerator FinalizarCosecha()
        {
            if (Efectos != null && _arena != null)
            {
                Efectos.LanzarDestellos(_arena, Vector2.zero, new Color(1f, 0.90f, 0.25f, 1f), 18);
            }
            yield return new WaitForSecondsRealtime(PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.2f : 0.75f);
            CompletarReto(_indicePlatano);
        }

        private static float LeerEjeHorizontalTeclado()
        {
            float eje = 0f;
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) eje -= 1f;
                if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) eje += 1f;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) eje -= 1f;
            if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) eje += 1f;
#endif
            return eje;
        }

        private sealed class ControladorCanastaPuntero : MonoBehaviour, IPointerMoveHandler, IPointerDownHandler
        {
            private RectTransform _arena;
            private System.Action<float> _alMoverX;

            public void Inicializar(RectTransform arena, System.Action<float> alMoverX)
            {
                _arena = arena;
                _alMoverX = alMoverX;
            }

            public void OnPointerMove(PointerEventData eventData) => Reportar(eventData);
            public void OnPointerDown(PointerEventData eventData) => Reportar(eventData);

            private void Reportar(PointerEventData eventData)
            {
                if (_arena == null || _alMoverX == null) return;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_arena, eventData.position, eventData.enterEventCamera, out Vector2 local))
                {
                    _alMoverX(local.x);
                }
            }
        }
    }
}
