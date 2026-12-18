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
    /// Minijuego Arcade para Nivel 1 · Escena 9 (HU-09: Identificar el plátano).
    /// El paisaje amazónico llena el 100% del marco en proporción 16:9; la canasta se mueve
    /// sobre el pasto verde en la base (con ratón, dedo, teclado ←/→ o tocando los plátanos)
    /// para atrapar 4 plátanos amarillos que caen desde las copas de los árboles.
    /// </summary>
    public sealed class MecanicaCosechaCanasta : MecanicaRetoBase
    {
        private const int META_PLATANOS = 4;
        private const float INTERVALO_CAIDA = 1.32f;

        private sealed class FrutoCayendo
        {
            public RectTransform rect;
            public int indiceOpcion;
            public bool esPlatano;
            public float velocidadY;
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

        protected override void ConstruirMecanica()
        {
            _spritesOpciones = Configuracion.ImagenesOpciones;
            _indicePlatano = Configuracion.IndiceCorrecto;
            if (_spritesOpciones == null || _spritesOpciones.Length < 3) return;

            // 1. Marcador superior limpio (sin hojas tapando el texto)
            ConstruirMarcadorCosecha(new Vector2(848f, -134f), new Vector2(972f, 56f));

            // 2. Arena 16:9 exacta (MarcoImagen + ImagenPrincipal + EscenaPregunta sincronizados)
            RedimensionarMarcoYEscena(new Vector2(848f, -200f), new Vector2(972f, 554f), marcoBloqueaRaycast: false);
            _arena = ObtenerTableroEscena();
            if (_arena == null) return;

            ControladorCanastaPuntero ctrl = _arena.gameObject.AddComponent<ControladorCanastaPuntero>();
            ctrl.Inicializar(_arena, xLocal => _canastaXObjetivo = xLocal);

            // 3. Canasta amazónica apoyada justo sobre el pasto verde del paisaje
            GameObject canastaGo = new GameObject("CanastaMovil", typeof(RectTransform), typeof(Image));
            canastaGo.transform.SetParent(_arena, false);
            _canastaRect = canastaGo.transform as RectTransform;
            _canastaRect.anchorMin = new Vector2(0.5f, 0f);
            _canastaRect.anchorMax = new Vector2(0.5f, 0f);
            _canastaRect.pivot = new Vector2(0.5f, 0.10f);
            _canastaRect.anchoredPosition = new Vector2(0f, 12f);
            _canastaRect.sizeDelta = new Vector2(158f, 142f);

            Image imgCanasta = canastaGo.GetComponent<Image>();
            imgCanasta.sprite = CargarProp("prop_canasta_amazonica");
            imgCanasta.preserveAspect = true;
            imgCanasta.raycastTarget = false;

            // 4. Banner inferior limpio y bien visible
            _bannerTexto = CrearBannerInstruccion(
                ContenedorMecanica,
                new Vector2(848f, -772f),
                new Vector2(972f, 78f),
                "Mueve la canasta (o toca los plátanos que caen) para atrapar 4 PLÁTANOS",
                claveAudioAlTocar: "s09_instruccion");

            _temporizadorSpawn = 0.45f;
            ActualizarMarcador();
        }

        private void ConstruirMarcadorCosecha(Vector2 posTopLeft, Vector2 tamano)
        {
            RectTransform rt = CrearPanelLimpio(ContenedorMecanica, "MarcadorCosecha", posTopLeft, tamano);

            GameObject tGo = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
            tGo.transform.SetParent(rt, false);
            ConfigurarTopLeft(tGo.transform as RectTransform, new Vector2(30f, -6f), new Vector2(560f, tamano.y - 12f));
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
                ConfigurarCentroTopLeft(eGo.transform as RectTransform, new Vector2(740f + i * 54f, -tamano.y * 0.5f), new Vector2(40f, 40f));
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

            bool pausado = Vista.PistaVisible || Vista.ConfiguracionVisible || Vista.EstadoCorrectoVisible;
            if (pausado) return;

            float dt = Time.unscaledDeltaTime;
            float limiteX = Mathf.Max(140f, (_arena.rect.width * 0.5f) - 86f);

            float ejeTeclado = LeerEjeHorizontalTeclado();
            if (Mathf.Abs(ejeTeclado) > 0.01f)
            {
                _canastaXObjetivo += ejeTeclado * 600f * dt;
            }

            _canastaXObjetivo = Mathf.Clamp(_canastaXObjetivo, -limiteX, limiteX);
            Vector2 posCanasta = _canastaRect.anchoredPosition;
            posCanasta.x = Mathf.Lerp(posCanasta.x, _canastaXObjetivo, Mathf.Clamp01(dt * 14f));
            _canastaRect.anchoredPosition = posCanasta;

            _temporizadorSpawn -= dt;
            if (_temporizadorSpawn <= 0f && _frutos.Count < 5)
            {
                GenerarFruto(limiteX);
                _temporizadorSpawn = PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? INTERVALO_CAIDA * 1.45f : INTERVALO_CAIDA;
            }

            float alturaArena = Mathf.Max(300f, _arena.rect.height);
            float yCanasta = 78f;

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

                float yDesdeAbajo = alturaArena + p.y;
                if (yDesdeAbajo <= yCanasta + 54f && yDesdeAbajo >= yCanasta - 40f &&
                    Mathf.Abs(p.x - posCanasta.x) <= 92f)
                {
                    ProcesarCaptura(f);
                    if (_completado) return;
                    if (i < _frutos.Count) _frutos.RemoveAt(i);
                    continue;
                }

                if (yDesdeAbajo < -60f)
                {
                    Destroy(f.rect.gameObject);
                    _frutos.RemoveAt(i);
                }
            }
        }

        private void GenerarFruto(float limiteX)
        {
            int opcion;
            float r = Random.value;
            if (r < 0.58f) opcion = _indicePlatano;
            else
            {
                int o1 = (_indicePlatano + 1) % _spritesOpciones.Length;
                int o2 = (_indicePlatano + 2) % _spritesOpciones.Length;
                opcion = r < 0.79f ? o1 : o2;
            }

            GameObject go = new GameObject("FrutoCayendo_" + opcion, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(_arena, false);
            if (_canastaRect != null) go.transform.SetSiblingIndex(_canastaRect.GetSiblingIndex());

            RectTransform rt = go.transform as RectTransform;
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(Random.Range(-limiteX + 36f, limiteX - 36f), -18f);
            rt.sizeDelta = new Vector2(102f, 102f);

            Image img = go.GetComponent<Image>();
            img.sprite = _spritesOpciones[opcion];
            img.preserveAspect = true;
            img.raycastTarget = true;

            FrutoCayendo fruto = new FrutoCayendo
            {
                rect = rt,
                indiceOpcion = opcion,
                esPlatano = opcion == _indicePlatano,
                velocidadY = Random.Range(125f, 175f)
            };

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
                    Efectos.LanzarDestellos(_canastaRect, new Vector2(0f, 55f), new Color(1f, 0.90f, 0.25f, 1f), 10);
                }

                if (_atrapados >= META_PLATANOS)
                {
                    _completado = true;
                    LimpiarFrutosRestantes();
                    string ok = "¡Cosecha completa! Atrapaste los 4 plátanos amazónicos";
                    if (_bannerTexto != null) _bannerTexto.text = ok;
                    if (Presenter != null && RetoSeleccionView.ModoSenasActivo)
                    {
                        Presenter.NotificarSeccionSenas("acierto", "Cosecha (4/4)", ok);
                    }
                    StartCoroutine(FinalizarCosecha());
                }
                else
                {
                    int faltan = META_PLATANOS - _atrapados;
                    string msg = faltan == 1
                        ? "¡Muy bien! Solo falta 1 plátano amarillo"
                        : "¡Plátano atrapado! Faltan " + faltan + " plátanos";
                    if (_bannerTexto != null) _bannerTexto.text = msg;
                    HablarYTraducirSeccion("s09_atrapa_" + _atrapados, "atrapa_" + _atrapados, "Cosecha (" + _atrapados + "/4)", msg);
                }
                return;
            }

            StartCoroutine(AnimarReboteCanasta(false));
            string nombre = Configuracion.Opciones != null && fruto.indiceOpcion < Configuracion.Opciones.Length
                ? Configuracion.Opciones[fruto.indiceOpcion]
                : "esa planta";
            string aviso = "¡Uy, eso es " + nombre + "! Esquívala y atrapa solo el plátano amarillo y curvo.";
            if (_bannerTexto != null) _bannerTexto.text = aviso;
            bool esCacao = fruto.indiceOpcion == 1;
            ReaccionarErrorSuave(aviso, esCacao ? "s09_err_cacao" : "s09_err_heliconia", esCacao ? "err_cacao" : "err_heliconia", "Cuidado");
        }

        private void ActualizarMarcador()
        {
            if (_textoContador != null) _textoContador.text = "Plátanos atrapados: " + _atrapados + " / " + META_PLATANOS;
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
            while (t < 0.22f)
            {
                t += Time.unscaledDeltaTime;
                float u = t / 0.22f;
                if (acierto)
                {
                    float s = 1f + Mathf.Sin(u * Mathf.PI) * 0.14f;
                    _canastaRect.localScale = new Vector3(s, 1f + Mathf.Sin(u * Mathf.PI) * 0.08f, 1f);
                }
                else
                {
                    _canastaRect.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(u * Mathf.PI * 3f) * 7f);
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
                Efectos.LanzarDestellos(_arena, Vector2.zero, new Color(1f, 0.90f, 0.25f, 1f), 16);
            }
            yield return new WaitForSecondsRealtime(PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.2f : 0.70f);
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
            public void Inicializar(RectTransform arena, System.Action<float> alMoverX) { _arena = arena; _alMoverX = alMoverX; }
            public void OnPointerMove(PointerEventData e) => Reportar(e);
            public void OnPointerDown(PointerEventData e) => Reportar(e);
            private void Reportar(PointerEventData e)
            {
                if (_arena != null && _alMoverX != null &&
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(_arena, e.position, e.enterEventCamera, out Vector2 loc))
                {
                    _alMoverX(loc.x);
                }
            }
        }
    }
}
