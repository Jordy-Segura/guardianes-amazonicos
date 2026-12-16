using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views.Mecanicas
{
    /// <summary>
    /// Minijuego «Misión Rescate 3-en-1» para Nivel 2 · Escena 1 (HU-13: Proteger el hogar del Mono Curioso).
    /// En lugar de selección de tarjetas, el estudiante realiza 3 acciones físicas distintas sobre
    /// el bosque del mono:
    /// 1) Arrastrar la basura plástica al tacho verde de reciclaje.
    /// 2) Tocar 3 veces el hacha junto al tronco para detener la tala y proteger el árbol.
    /// 3) Regar el brote sediento tocándolo/arrastrando agua para hacerlo crecer en el bosque.
    /// </summary>
    public sealed class MecanicaLimpiarHabitat : MecanicaRetoBase
    {
        private const int TOTAL_MISIONES = 3;
        private const int GOLPES_HACHA = 3;

        private RectTransform _tablero;
        private ElementoArrastrableUI _basura;
        private ElementoArrastrableUI _seleccionadaToque;
        private ZonaDestinoUI _zonaTacho;
        private RectTransform _rectTacho;

        private Button _botonHacha;
        private TMP_Text _textoGolpesHacha;
        private int _golpesRestantes = GOLPES_HACHA;

        private Button _botonBrote;
        private Image _imagenBrote;
        private TMP_Text _textoBrote;
        private bool _broteRegado;

        private Image[] _estrellasMision;
        private TMP_Text[] _textosMision;
        private TMP_Text _bannerTexto;
        private int _misionesCompletadas;
        private bool _completado;

        protected override void ConstruirMecanica()
        {
            RedimensionarMarcoYEscena(new Vector2(852f, -174f), new Vector2(978f, 518f), marcoBloqueaRaycast: false);
            _tablero = Vista.ObtenerMarcoEscena();
            if (_tablero == null) _tablero = Vista.ObtenerMarcoContenedor();
            if (_tablero == null) return;

            // Misión 1 (en bosque): Basura plástica para arrastrar al tacho verde
            CrearBasuraArrastrable();

            // Misión 2 (en bosque): Hacha en el tronco — tocar 3 veces para desactivar y proteger el árbol
            CrearHachaDesactivable();

            // Misión 3 (en bosque): Brote sediento — tocar para regarlo y hacerlo crecer
            CrearBroteParaRegar();

            // Banner de guía
            _bannerTexto = CrearBannerInstruccion(
                ContenedorMecanica,
                new Vector2(852f, -706f),
                new Vector2(978f, 56f),
                "Completa las 3 misiones de rescate para proteger el hogar del Mono Curioso");

            // Checklist visual de las 3 misiones distintas (izquierda abajo)
            ConstruirPanelMisiones(new Vector2(852f, -776f), new Vector2(656f, 206f));

            // Tacho verde de reciclaje (derecha abajo)
            ConstruirTachoReciclaje(new Vector2(1686f, -878f));
        }

        private void CrearBasuraArrastrable()
        {
            GameObject go = new GameObject("MisionBasura", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_tablero, false);
            RectTransform rt = go.transform as RectTransform;
            rt.anchorMin = new Vector2(0.24f, 0.20f);
            rt.anchorMax = new Vector2(0.24f, 0.20f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(142f, 142f);

            GameObject haloGo = new GameObject("Halo", typeof(RectTransform), typeof(Image));
            haloGo.transform.SetParent(rt, false);
            RectTransform hrt = haloGo.transform as RectTransform;
            hrt.anchorMin = new Vector2(-0.14f, -0.14f);
            hrt.anchorMax = new Vector2(1.14f, 1.14f);
            hrt.offsetMin = Vector2.zero;
            hrt.offsetMax = Vector2.zero;
            Image halo = haloGo.GetComponent<Image>();
            halo.sprite = CargarProp("prop_anillo");
            halo.color = new Color(1f, 0.55f, 0.18f, 0.85f);
            halo.preserveAspect = true;
            halo.raycastTarget = false;

            Image img = go.GetComponent<Image>();
            img.sprite = CargarProp("prop_basura_suelta");
            img.preserveAspect = true;
            img.raycastTarget = true;

            _basura = go.AddComponent<ElementoArrastrableUI>();
            _basura.Configurar("basura", 0, true, ContenedorMecanica, halo, true);
            _basura.OnInicioArrastre += _ => LimpiarSeleccion();
            _basura.OnArrastrando += (_, pos) =>
            {
                if (_zonaTacho != null) _zonaTacho.MostrarResaltado(_zonaTacho.ContienePuntoPantalla(pos, null, 60f));
            };
            _basura.OnSoltado += AlSoltarBasura;
            _basura.OnTocado += AlTocarBasura;
        }

        private void CrearHachaDesactivable()
        {
            GameObject go = new GameObject("MisionHacha", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(_tablero, false);
            RectTransform rt = go.transform as RectTransform;
            rt.anchorMin = new Vector2(0.15f, 0.62f);
            rt.anchorMax = new Vector2(0.15f, 0.62f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(144f, 144f);

            Image img = go.GetComponent<Image>();
            img.sprite = CargarProp("prop_hacha_peligro");
            img.preserveAspect = true;
            img.raycastTarget = true;

            // Etiqueta de toques restantes «Toca x3»
            GameObject badgeGo = new GameObject("BadgeGolpes", typeof(RectTransform), typeof(Image), typeof(Outline));
            badgeGo.transform.SetParent(rt, false);
            RectTransform brt = badgeGo.transform as RectTransform;
            brt.anchorMin = new Vector2(0.5f, 0f);
            brt.anchorMax = new Vector2(0.5f, 0f);
            brt.pivot = new Vector2(0.5f, 1f);
            brt.anchoredPosition = new Vector2(0f, 8f);
            brt.sizeDelta = new Vector2(138f, 38f);
            badgeGo.GetComponent<Image>().color = new Color(0.86f, 0.22f, 0.16f, 0.96f);
            badgeGo.GetComponent<Outline>().effectColor = Color.white;

            GameObject txtGo = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(brt, false);
            RectTransform trt = txtGo.transform as RectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            _textoGolpesHacha = txtGo.GetComponent<TextMeshProUGUI>();
            _textoGolpesHacha.font = Fuente;
            _textoGolpesHacha.text = "¡Toca x3!";
            _textoGolpesHacha.fontSize = 21f;
            _textoGolpesHacha.fontStyle = FontStyles.Bold;
            _textoGolpesHacha.alignment = TextAlignmentOptions.Center;
            _textoGolpesHacha.color = Color.white;
            _textoGolpesHacha.raycastTarget = false;

            _botonHacha = go.GetComponent<Button>();
            _botonHacha.onClick.AddListener(AlTocarHacha);
        }

        private void CrearBroteParaRegar()
        {
            GameObject go = new GameObject("MisionBrote", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(_tablero, false);
            RectTransform rt = go.transform as RectTransform;
            rt.anchorMin = new Vector2(0.80f, 0.23f);
            rt.anchorMax = new Vector2(0.80f, 0.23f);
            rt.pivot = new Vector2(0.5f, 0.15f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(148f, 148f);

            _imagenBrote = go.GetComponent<Image>();
            _imagenBrote.sprite = CargarProp("prop_brote_semilla");
            _imagenBrote.color = new Color(0.92f, 0.85f, 0.62f, 1f); // Un poquito seco hasta que lo rieguen
            _imagenBrote.preserveAspect = true;
            _imagenBrote.raycastTarget = true;

            GameObject badgeGo = new GameObject("BadgeRegar", typeof(RectTransform), typeof(Image), typeof(Outline));
            badgeGo.transform.SetParent(rt, false);
            RectTransform brt = badgeGo.transform as RectTransform;
            brt.anchorMin = new Vector2(0.5f, 1f);
            brt.anchorMax = new Vector2(0.5f, 1f);
            brt.pivot = new Vector2(0.5f, 0f);
            brt.anchoredPosition = new Vector2(0f, -6f);
            brt.sizeDelta = new Vector2(144f, 38f);
            badgeGo.GetComponent<Image>().color = new Color(0.14f, 0.56f, 0.88f, 0.96f);
            badgeGo.GetComponent<Outline>().effectColor = Color.white;

            GameObject txtGo = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(brt, false);
            RectTransform trt = txtGo.transform as RectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            _textoBrote = txtGo.GetComponent<TextMeshProUGUI>();
            _textoBrote.font = Fuente;
            _textoBrote.text = "¡Riega aquí!";
            _textoBrote.fontSize = 21f;
            _textoBrote.fontStyle = FontStyles.Bold;
            _textoBrote.alignment = TextAlignmentOptions.Center;
            _textoBrote.color = Color.white;
            _textoBrote.raycastTarget = false;

            _botonBrote = go.GetComponent<Button>();
            _botonBrote.onClick.AddListener(AlRegarBrote);
        }

        private void ConstruirPanelMisiones(Vector2 posTopLeft, Vector2 tamano)
        {
            GameObject panelGo = new GameObject("PanelMisionesRescate", typeof(RectTransform), typeof(Image), typeof(Outline));
            panelGo.transform.SetParent(ContenedorMecanica, false);
            RectTransform prt = ConfigurarTopLeft(panelGo.transform as RectTransform, posTopLeft, tamano);

            Image bg = panelGo.GetComponent<Image>();
            bg.sprite = Resources.Load<Sprite>("UI/Sprites/PlacaTituloNivel");
            bg.type = bg.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            bg.color = CremaPanel;
            bg.raycastTarget = false;

            Outline o = panelGo.GetComponent<Outline>();
            o.effectColor = BordeDorado;
            o.effectDistance = new Vector2(3f, -3f);

            string[] etiquetas =
            {
                "1. Arrastra la basura al tacho verde",
                "2. Toca 3 veces el hacha para detenerla",
                "3. Toca el brote sediento para regarlo"
            };

            Sprite estrella = EfectosAmbienteSelva.ObtenerSpriteEstrella();
            _estrellasMision = new Image[TOTAL_MISIONES];
            _textosMision = new TMP_Text[TOTAL_MISIONES];

            for (int i = 0; i < TOTAL_MISIONES; i++)
            {
                float y = -20f - i * 58f;
                GameObject eGo = new GameObject("EstrellaMision_" + i, typeof(RectTransform), typeof(Image));
                eGo.transform.SetParent(prt, false);
                ConfigurarCentroTopLeft(eGo.transform as RectTransform, new Vector2(46f, y - 24f), new Vector2(44f, 44f));
                Image imgE = eGo.GetComponent<Image>();
                imgE.sprite = estrella;
                imgE.preserveAspect = true;
                imgE.color = new Color(0.75f, 0.75f, 0.72f, 0.40f);
                _estrellasMision[i] = imgE;

                GameObject tGo = new GameObject("TextoMision_" + i, typeof(RectTransform), typeof(TextMeshProUGUI));
                tGo.transform.SetParent(prt, false);
                ConfigurarTopLeft(tGo.transform as RectTransform, new Vector2(82f, y), new Vector2(552f, 48f));
                TextMeshProUGUI tmp = tGo.GetComponent<TextMeshProUGUI>();
                tmp.font = Fuente;
                tmp.text = etiquetas[i];
                tmp.fontSize = 23f;
                tmp.fontSizeMin = 17f;
                tmp.fontSizeMax = 23f;
                tmp.enableAutoSizing = true;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.MidlineLeft;
                tmp.color = TintaOscura;
                _textosMision[i] = tmp;
            }
        }

        private void ConstruirTachoReciclaje(Vector2 centroTopLeft)
        {
            GameObject tachoGo = new GameObject("TachoReciclaje", typeof(RectTransform), typeof(Image));
            tachoGo.transform.SetParent(ContenedorMecanica, false);
            _rectTacho = ConfigurarCentroTopLeft(tachoGo.transform as RectTransform, centroTopLeft, new Vector2(220f, 220f));

            Image imgTacho = tachoGo.GetComponent<Image>();
            imgTacho.sprite = CargarProp("prop_tacho_reciclaje");
            imgTacho.preserveAspect = true;
            imgTacho.raycastTarget = true;

            GameObject resGo = new GameObject("BrilloTacho", typeof(RectTransform), typeof(Image));
            resGo.transform.SetParent(_rectTacho, false);
            resGo.transform.SetAsFirstSibling();
            RectTransform rrt = resGo.transform as RectTransform;
            rrt.anchorMin = new Vector2(-0.10f, -0.10f);
            rrt.anchorMax = new Vector2(1.10f, 1.10f);
            rrt.offsetMin = Vector2.zero;
            rrt.offsetMax = Vector2.zero;
            Image imgRes = resGo.GetComponent<Image>();
            imgRes.sprite = CargarProp("prop_anillo");
            imgRes.preserveAspect = true;
            imgRes.raycastTarget = false;

            _zonaTacho = tachoGo.AddComponent<ZonaDestinoUI>();
            _zonaTacho.Configurar("tacho", imgRes, new Color(0.45f, 1f, 0.48f, 0.55f), new Color(0.25f, 1f, 0.35f, 0.95f));
            _zonaTacho.MostrarPulsoGuia(true);
            _zonaTacho.OnZonaTocada += AlTocarTacho;
        }

        // --- Misión 1: Basura ---
        private void AlSoltarBasura(ElementoArrastrableUI item, PointerEventData eventData)
        {
            if (_zonaTacho != null) _zonaTacho.MostrarResaltado(false);
            if (_completado || item.Bloqueado) return;

            if (_zonaTacho != null && _zonaTacho.ContienePuntoPantalla(eventData.position, eventData.pressEventCamera, 75f))
            {
                ReciclarBasura();
            }
            else
            {
                item.VolverAOrigenSuave();
            }
        }

        private void AlTocarBasura(ElementoArrastrableUI item)
        {
            if (_completado || item.Bloqueado) return;
            if (_seleccionadaToque == item)
            {
                ReciclarBasura();
                return;
            }
            _seleccionadaToque = item;
            item.MarcarSeleccionToque(true);
            if (_bannerTexto != null) _bannerTexto.text = "¡Ahora toca el tacho verde para reciclar la basura!";
        }

        private void AlTocarTacho(ZonaDestinoUI zona)
        {
            if (_completado || _seleccionadaToque == null) return;
            ReciclarBasura();
        }

        private void ReciclarBasura()
        {
            LimpiarSeleccion();
            if (_basura == null || _basura.Bloqueado) return;
            _basura.Bloqueado = true;
            if (_zonaTacho != null)
            {
                _zonaTacho.MostrarPulsoGuia(false);
                _zonaTacho.ReproducirReboteAcierto();
            }
            StartCoroutine(AnimarBasuraAlTacho());
            MarcarMisionLista(0, "¡Basura reciclada! El suelo del bosque está limpio");
        }

        private IEnumerator AnimarBasuraAlTacho()
        {
            RectTransform rt = _basura.transform as RectTransform;
            Vector3 ini = rt.position;
            Vector3 dst = _rectTacho != null ? _rectTacho.position + new Vector3(0f, 30f, 0f) : ini;
            float dur = PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.12f : 0.36f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                rt.position = Vector3.Lerp(ini, dst, u);
                rt.localScale = Vector3.one * (1f - u);
                yield return null;
            }
            _basura.gameObject.SetActive(false);
            if (Efectos != null && _rectTacho != null) Efectos.LanzarDestellos(_rectTacho, new Vector2(0f, 20f), VerdeBrillo, 12);
        }

        // --- Misión 2: Hacha x3 ---
        private void AlTocarHacha()
        {
            if (_completado || _golpesRestantes <= 0 || _botonHacha == null) return;
            _golpesRestantes--;

            RectTransform rt = _botonHacha.transform as RectTransform;
            if (Efectos != null) Efectos.LanzarDestellos(rt, Vector2.zero, new Color(1f, 0.85f, 0.25f, 1f), 8);

            if (_golpesRestantes > 0)
            {
                if (_textoGolpesHacha != null) _textoGolpesHacha.text = "¡Toca x" + _golpesRestantes + "!";
                StartCoroutine(SacudirObjeto(rt));
                if (_bannerTexto != null) _bannerTexto.text = "¡Sigue! Toca el hacha " + _golpesRestantes + " veces más para proteger el árbol";
                return;
            }

            _botonHacha.interactable = false;
            StartCoroutine(DesvanecerHacha(rt));
            MarcarMisionLista(1, "¡Árbol a salvo! Retiraste el hacha peligrosa");
        }

        private IEnumerator SacudirObjeto(RectTransform rt)
        {
            if (rt == null || PanelConfiguracionAccesibilidad.MovimientoReducidoActivo) yield break;
            float t = 0f;
            while (t < 0.22f)
            {
                t += Time.unscaledDeltaTime;
                float u = t / 0.22f;
                rt.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(u * Mathf.PI * 3f) * 22f);
                rt.localScale = Vector3.one * (1f + Mathf.Sin(u * Mathf.PI) * 0.14f);
                yield return null;
            }
            rt.localEulerAngles = Vector3.zero;
            rt.localScale = Vector3.one;
        }

        private IEnumerator DesvanecerHacha(RectTransform rt)
        {
            float dur = PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.12f : 0.34f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                rt.localScale = Vector3.one * (1f - u);
                rt.localEulerAngles = new Vector3(0f, 0f, u * 260f);
                yield return null;
            }
            rt.gameObject.SetActive(false);
        }

        // --- Misión 3: Regar brote ---
        private void AlRegarBrote()
        {
            if (_completado || _broteRegado || _botonBrote == null) return;
            _broteRegado = true;
            _botonBrote.interactable = false;
            if (_textoBrote != null) _textoBrote.transform.parent.gameObject.SetActive(false);
            StartCoroutine(AnimarCrecimientoBrote());
            MarcarMisionLista(2, "¡Regaste la plantita y el bosque volvió a florecer!");
        }

        private IEnumerator AnimarCrecimientoBrote()
        {
            RectTransform rt = _botonBrote.transform as RectTransform;
            if (_imagenBrote != null) _imagenBrote.color = Color.white;
            if (Efectos != null) Efectos.LanzarDestellos(rt, new Vector2(0f, 45f), new Color(0.32f, 0.84f, 1f, 1f), 14);

            float dur = PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.15f : 0.55f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                rt.localScale = Vector3.one * Mathf.Lerp(1f, 1.48f, Mathf.Sin(u * Mathf.PI * 0.5f));
                yield return null;
            }
            rt.localScale = Vector3.one * 1.45f;
        }

        private void MarcarMisionLista(int indiceMision, string mensaje)
        {
            _misionesCompletadas++;
            if (_estrellasMision != null && indiceMision < _estrellasMision.Length && _estrellasMision[indiceMision] != null)
            {
                _estrellasMision[indiceMision].color = Color.white;
                _estrellasMision[indiceMision].transform.localScale = Vector3.one * 1.15f;
            }
            if (_textosMision != null && indiceMision < _textosMision.Length && _textosMision[indiceMision] != null)
            {
                _textosMision[indiceMision].color = VerdeSelva;
                _textosMision[indiceMision].text = "✓ " + _textosMision[indiceMision].text;
            }
            if (_bannerTexto != null) _bannerTexto.text = mensaje;

            if (_misionesCompletadas >= TOTAL_MISIONES && !_completado)
            {
                _completado = true;
                StartCoroutine(CompletarMisionRescate());
            }
        }

        private IEnumerator CompletarMisionRescate()
        {
            if (Efectos != null && _tablero != null)
            {
                Efectos.LanzarDestellos(_tablero, Vector2.zero, new Color(1f, 0.90f, 0.25f, 1f), 20);
            }
            yield return new WaitForSecondsRealtime(PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.2f : 0.85f);
            CompletarReto(Configuracion.IndiceCorrecto);
        }

        private void LimpiarSeleccion()
        {
            if (_seleccionadaToque != null)
            {
                _seleccionadaToque.MarcarSeleccionToque(false);
                _seleccionadaToque = null;
            }
        }
    }
}
