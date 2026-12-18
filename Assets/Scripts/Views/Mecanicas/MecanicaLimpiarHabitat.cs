using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views.Mecanicas
{
    /// <summary>
    /// Misión Rescate 3-en-1 para Nivel 2 · Escena 1 (HU-13: Proteger el hogar del Mono Curioso).
    /// Bosque en proporción 16:9 exacta sin descuadres ni huecos, con 3 acciones con total sentido:
    /// 1) Arrastrar la basura del suelo al tacho verde de reciclaje.
    /// 2) Tocar 3 veces el hacha del tronco para retirarla suavemente y salvar el árbol.
    /// 3) Regar el brote joven del suelo para verlo crecer como un árbol amazónico sano.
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
            // Bosque del mono en proporción 16:9 exacta dentro de la máscara redondeada ImagenPrincipal
            RedimensionarMarcoYEscena(new Vector2(856f, -158f), new Vector2(950f, 534f), marcoBloqueaRaycast: false);
            _tablero = ObtenerTableroEscena();
            if (_tablero == null) return;

            // Misión 1: Basura sobre la vegetación baja izquierda (bien dentro del encuadre)
            CrearBasuraArrastrable();

            // Misión 2: Hacha apoyada sobre el tronco marrón izquierdo
            CrearHachaDesactivable();

            // Misión 3: Brote joven en la tierra derecha que crece al regarse
            CrearBroteParaRegar();

            // Banner de guía limpio sin hojas tapando texto
            _bannerTexto = CrearBannerInstruccion(
                ContenedorMecanica,
                new Vector2(856f, -704f),
                new Vector2(950f, 56f),
                "Completa las 3 acciones para proteger el hogar del Mono Curioso",
                claveAudioAlTocar: "s201_instruccion");

            // Panel limpio de misiones (sin hojas aplastando los números)
            ConstruirPanelMisiones(new Vector2(856f, -772f), new Vector2(684f, 224f));

            // Tacho verde de reciclaje bien encuadrado a la derecha con su etiqueta
            ConstruirTachoReciclaje(new Vector2(1686f, -866f));
        }

        private void CrearBasuraArrastrable()
        {
            GameObject go = new GameObject("MisionBasura", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_tablero, false);
            RectTransform rt = go.transform as RectTransform;
            rt.anchorMin = new Vector2(0.44f, 0.17f);
            rt.anchorMax = new Vector2(0.44f, 0.17f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(114f, 114f);

            GameObject haloGo = new GameObject("Halo", typeof(RectTransform), typeof(Image));
            haloGo.transform.SetParent(rt, false);
            RectTransform hrt = haloGo.transform as RectTransform;
            hrt.anchorMin = new Vector2(-0.12f, -0.12f);
            hrt.anchorMax = new Vector2(1.12f, 1.12f);
            hrt.offsetMin = Vector2.zero;
            hrt.offsetMax = Vector2.zero;
            Image halo = haloGo.GetComponent<Image>();
            halo.sprite = CargarProp("prop_anillo");
            halo.color = new Color(1f, 0.62f, 0.18f, 0.85f);
            halo.preserveAspect = true;
            halo.raycastTarget = false;

            Image img = go.GetComponent<Image>();
            img.sprite = CargarProp("prop_basura_suelta");
            img.preserveAspect = true;
            img.raycastTarget = true;

            _basura = go.AddComponent<ElementoArrastrableUI>();
            _basura.Configurar("basura", 0, true, ContenedorMecanica, halo, false);
            _basura.OnInicioArrastre += _ => LimpiarSeleccion();
            _basura.OnArrastrando += (_, pos) =>
            {
                if (_zonaTacho != null) _zonaTacho.MostrarResaltado(_zonaTacho.ContienePuntoPantalla(pos, null, 65f));
            };
            _basura.OnSoltado += AlSoltarBasura;
            _basura.OnTocado += AlTocarBasura;
        }

        private void CrearHachaDesactivable()
        {
            // Contenedor interactivo ubicado directamente sobre el tronco grueso izquierdo
            GameObject go = new GameObject("MisionHacha", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(_tablero, false);
            RectTransform rt = go.transform as RectTransform;
            rt.anchorMin = new Vector2(0.235f, 0.35f);
            rt.anchorMax = new Vector2(0.235f, 0.35f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(124f, 124f);

            Image areaToque = go.GetComponent<Image>();
            areaToque.color = new Color(1f, 1f, 1f, 0.004f);
            areaToque.raycastTarget = true;

            // Hijo visual volteado en X para que la hoja metálica muerda el tronco sin invertir la etiqueta
            GameObject imgGo = new GameObject("ImagenHacha", typeof(RectTransform), typeof(Image));
            imgGo.transform.SetParent(rt, false);
            RectTransform irt = imgGo.transform as RectTransform;
            irt.anchorMin = Vector2.zero;
            irt.anchorMax = Vector2.one;
            irt.offsetMin = Vector2.zero;
            irt.offsetMax = Vector2.zero;
            irt.localScale = new Vector3(-1f, 1f, 1f);
            irt.localEulerAngles = new Vector3(0f, 0f, 12f);

            Image img = imgGo.GetComponent<Image>();
            img.sprite = CargarProp("prop_hacha_peligro");
            img.preserveAspect = true;
            img.raycastTarget = false;

            RectTransform brt = RoundedRectangleGraphic.CrearPanelConBorde(
                rt,
                "BadgeGolpes",
                Vector2.zero,
                new Vector2(134f, 36f),
                new Color(0.84f, 0.22f, 0.16f, 0.97f),
                Color.white,
                radio: 16f,
                grosorBorde: 2.5f);
            brt.anchorMin = new Vector2(0.5f, 0f);
            brt.anchorMax = new Vector2(0.5f, 0f);
            brt.pivot = new Vector2(0.5f, 1f);
            brt.anchoredPosition = new Vector2(0f, -2f);

            GameObject txtGo = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(brt, false);
            RectTransform trt = txtGo.transform as RectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            _textoGolpesHacha = txtGo.GetComponent<TextMeshProUGUI>();
            _textoGolpesHacha.font = Fuente;
            _textoGolpesHacha.text = "Quitar (3)";
            _textoGolpesHacha.fontSize = 19f;
            _textoGolpesHacha.fontStyle = FontStyles.Bold;
            _textoGolpesHacha.alignment = TextAlignmentOptions.Center;
            _textoGolpesHacha.color = Color.white;
            _textoGolpesHacha.raycastTarget = false;

            _botonHacha = go.GetComponent<Button>();
            _botonHacha.onClick.AddListener(AlTocarHacha);
        }

        private void CrearBroteParaRegar()
        {
            // Plantado directamente en el claro de tierra fértil del suelo a la derecha
            GameObject go = new GameObject("MisionBrote", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(_tablero, false);
            RectTransform rt = go.transform as RectTransform;
            rt.anchorMin = new Vector2(0.77f, 0.12f);
            rt.anchorMax = new Vector2(0.77f, 0.12f);
            rt.pivot = new Vector2(0.5f, 0.14f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(126f, 126f);

            _imagenBrote = go.GetComponent<Image>();
            _imagenBrote.sprite = CargarProp("prop_brote_semilla");
            _imagenBrote.preserveAspect = true;
            _imagenBrote.raycastTarget = true;

            RectTransform brt = RoundedRectangleGraphic.CrearPanelConBorde(
                rt,
                "BadgeRegar",
                Vector2.zero,
                new Vector2(138f, 36f),
                new Color(0.14f, 0.56f, 0.88f, 0.97f),
                Color.white,
                radio: 16f,
                grosorBorde: 2.5f);
            brt.anchorMin = new Vector2(0.5f, 1f);
            brt.anchorMax = new Vector2(0.5f, 1f);
            brt.pivot = new Vector2(0.5f, 0f);
            brt.anchoredPosition = new Vector2(0f, -2f);

            GameObject txtGo = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(brt, false);
            RectTransform trt = txtGo.transform as RectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            _textoBrote = txtGo.GetComponent<TextMeshProUGUI>();
            _textoBrote.font = Fuente;
            _textoBrote.text = "Regar brote";
            _textoBrote.fontSize = 19f;
            _textoBrote.fontStyle = FontStyles.Bold;
            _textoBrote.alignment = TextAlignmentOptions.Center;
            _textoBrote.color = Color.white;
            _textoBrote.raycastTarget = false;

            _botonBrote = go.GetComponent<Button>();
            _botonBrote.onClick.AddListener(AlRegarBrote);
        }

        private void ConstruirPanelMisiones(Vector2 posTopLeft, Vector2 tamano)
        {
            RectTransform prt = CrearPanelLimpio(ContenedorMecanica, "PanelMisionesRescate", posTopLeft, tamano);

            string[] etiquetas =
            {
                "1. Arrastra la basura al tacho verde",
                "2. Toca 3 veces el hacha del tronco",
                "3. Toca el brote joven para regarlo"
            };
            string[] clavesAudio = { "s201_item_1", "s201_item_2", "s201_item_3" };

            Sprite estrella = EfectosAmbienteSelva.ObtenerSpriteEstrella();
            _estrellasMision = new Image[TOTAL_MISIONES];
            _textosMision = new TMP_Text[TOTAL_MISIONES];

            for (int i = 0; i < TOTAL_MISIONES; i++)
            {
                float y = -26f - i * 60f;
                RectTransform frt = RoundedRectangleGraphic.CrearPanelConBorde(
                    prt,
                    "FilaMision_" + i,
                    new Vector2(24f, y),
                    new Vector2(tamano.x - 48f, 52f),
                    new Color(1f, 0.96f, 0.84f, 0.92f),
                    new Color(0.90f, 0.74f, 0.30f, 0.75f),
                    radio: 14f,
                    grosorBorde: 2f);
                RoundedRectangleGraphic gFila = frt.GetComponent<RoundedRectangleGraphic>();
                if (gFila != null) gFila.raycastTarget = true;

                string clave = clavesAudio[i];
                int numMision = i + 1;
                string textoMision = etiquetas[i];
                Button btnFila = frt.gameObject.AddComponent<Button>();
                btnFila.transition = Selectable.Transition.None;
                btnFila.onClick.AddListener(() => HablarYTraducirSeccion(clave, null, "Misión " + numMision, textoMision));

                GameObject eGo = new GameObject("EstrellaMision_" + i, typeof(RectTransform), typeof(Image));
                eGo.transform.SetParent(frt, false);
                ConfigurarCentroTopLeft(eGo.transform as RectTransform, new Vector2(30f, -26f), new Vector2(38f, 38f));
                Image imgE = eGo.GetComponent<Image>();
                imgE.sprite = estrella;
                imgE.preserveAspect = true;
                imgE.color = new Color(0.75f, 0.75f, 0.72f, 0.42f);
                imgE.raycastTarget = false;
                _estrellasMision[i] = imgE;

                GameObject tGo = new GameObject("TextoMision_" + i, typeof(RectTransform), typeof(TextMeshProUGUI));
                tGo.transform.SetParent(frt, false);
                ConfigurarTopLeft(tGo.transform as RectTransform, new Vector2(62f, -4f), new Vector2(tamano.x - 122f, 44f));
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
                tmp.raycastTarget = false;
                _textosMision[i] = tmp;
            }
        }

        private void ConstruirTachoReciclaje(Vector2 centroTopLeft)
        {
            GameObject tachoGo = new GameObject("TachoReciclaje", typeof(RectTransform), typeof(Image));
            tachoGo.transform.SetParent(ContenedorMecanica, false);
            _rectTacho = ConfigurarCentroTopLeft(tachoGo.transform as RectTransform, centroTopLeft, new Vector2(182f, 182f));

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
            _zonaTacho.Configurar("tacho", imgRes, new Color(0.45f, 1f, 0.48f, 0.50f), new Color(0.25f, 1f, 0.35f, 0.95f));
            _zonaTacho.MostrarPulsoGuia(true);
            _zonaTacho.OnZonaTocada += AlTocarTacho;

            TMP_Text lbl = CrearBannerInstruccion(
                ContenedorMecanica,
                new Vector2(centroTopLeft.x - 95f, -956f),
                new Vector2(190f, 40f),
                "Reciclaje",
                new Color(0.14f, 0.54f, 0.24f, 0.96f),
                Color.white);
            lbl.fontSizeMax = 20f;
        }

        private void AlSoltarBasura(ElementoArrastrableUI item, PointerEventData eventData)
        {
            if (_zonaTacho != null) _zonaTacho.MostrarResaltado(false);
            if (_completado || item.Bloqueado) return;

            if (_zonaTacho != null && _zonaTacho.ContienePuntoPantalla(eventData.position, eventData.pressEventCamera, 80f))
            {
                ReciclarBasura();
            }
            else
            {
                item.VolverAOrigenSuave();
                string msg = "Arrastra la basura hasta el tacho verde de reciclaje.";
                if (_bannerTexto != null) _bannerTexto.text = msg;
                HablarYTraducirSeccion("s201_toca_tacho", null, "Reciclar", msg);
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
            string msg = "¡Ahora toca el tacho verde de reciclaje!";
            if (_bannerTexto != null) _bannerTexto.text = msg;
            HablarYTraducirSeccion("s201_toca_tacho", null, "Reciclar", msg);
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
            MarcarMisionLista(0, "¡Basura reciclada! El bosque del mono está más limpio", "s201_basura_ok");
        }

        private IEnumerator AnimarBasuraAlTacho()
        {
            RectTransform rt = _basura.transform as RectTransform;
            Vector3 ini = rt.position;
            Vector3 dst = _rectTacho != null ? _rectTacho.position + new Vector3(0f, 24f, 0f) : ini;
            float dur = PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.12f : 0.34f;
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

        private void AlTocarHacha()
        {
            if (_completado || _golpesRestantes <= 0 || _botonHacha == null) return;
            _golpesRestantes--;

            RectTransform rt = _botonHacha.transform as RectTransform;
            if (Efectos != null) Efectos.LanzarDestellos(rt, Vector2.zero, new Color(1f, 0.85f, 0.25f, 1f), 8);

            if (_golpesRestantes > 0)
            {
                if (_textoGolpesHacha != null) _textoGolpesHacha.text = "Quitar (" + _golpesRestantes + ")";
                StartCoroutine(RetrocesoSuaveHacha(rt));
                string msg = "¡Bien! Toca el hacha " + _golpesRestantes + (_golpesRestantes == 1 ? " vez más" : " veces más");
                if (_bannerTexto != null) _bannerTexto.text = msg;
                HablarYTraducirSeccion(_golpesRestantes == 1 ? "s201_hacha_1" : "s201_hacha_2", null, "Proteger árbol", msg);
                return;
            }

            _botonHacha.interactable = false;
            StartCoroutine(DesvanecerHachaSuave(rt));
            MarcarMisionLista(1, "¡Árbol protegido! Retiraste el hacha del bosque", "s201_hacha_ok");
        }

        private IEnumerator RetrocesoSuaveHacha(RectTransform rt)
        {
            if (rt == null || PanelConfiguracionAccesibilidad.MovimientoReducidoActivo) yield break;
            float t = 0f;
            while (t < 0.18f)
            {
                t += Time.unscaledDeltaTime;
                float u = t / 0.18f;
                float s = 1f - Mathf.Sin(u * Mathf.PI) * 0.12f;
                rt.localScale = Vector3.one * s;
                yield return null;
            }
            rt.localScale = Vector3.one;
        }

        private IEnumerator DesvanecerHachaSuave(RectTransform rt)
        {
            CanvasGroup cg = rt.GetComponent<CanvasGroup>();
            if (cg == null) cg = rt.gameObject.AddComponent<CanvasGroup>();
            float dur = PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.10f : 0.28f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                cg.alpha = 1f - u;
                rt.localScale = Vector3.one * Mathf.Lerp(1f, 0.72f, u);
                yield return null;
            }
            rt.gameObject.SetActive(false);
        }

        private void AlRegarBrote()
        {
            if (_completado || _broteRegado || _botonBrote == null) return;
            _broteRegado = true;
            _botonBrote.interactable = false;
            if (_textoBrote != null) _textoBrote.transform.parent.gameObject.SetActive(false);
            StartCoroutine(CrecerBroteEnArbol());
            MarcarMisionLista(2, "¡Regaste el brote y creció una planta sana en el bosque!", "s201_brote_ok");
        }

        private IEnumerator CrecerBroteEnArbol()
        {
            RectTransform rt = _botonBrote.transform as RectTransform;
            if (Efectos != null) Efectos.LanzarDestellos(rt, new Vector2(0f, 65f), new Color(0.32f, 0.84f, 1f, 1f), 14);

            Sprite arbolJoven = CargarProp("prop_arbol_joven");
            if (PanelConfiguracionAccesibilidad.MovimientoReducidoActivo)
            {
                if (arbolJoven != null && _imagenBrote != null)
                {
                    _imagenBrote.sprite = arbolJoven;
                    rt.sizeDelta = new Vector2(214f, 214f);
                    rt.pivot = new Vector2(0.5f, 0.10f);
                }
                rt.localScale = Vector3.one;
                yield break;
            }

            // Fase 1: el brote absorbe agua y se prepara para brotar
            float t = 0f;
            while (t < 0.22f)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / 0.22f);
                rt.localScale = Vector3.one * Mathf.Lerp(1f, 1.18f, u);
                yield return null;
            }

            // Fase 2: se transforma en un árbol amazónico joven sano plantado en esa misma tierra
            if (arbolJoven != null && _imagenBrote != null)
            {
                _imagenBrote.sprite = arbolJoven;
                rt.sizeDelta = new Vector2(214f, 214f);
                rt.pivot = new Vector2(0.5f, 0.10f);
                rt.localScale = Vector3.one * 0.42f;
                if (Efectos != null) Efectos.LanzarDestellos(rt, new Vector2(0f, 95f), VerdeBrillo, 14);
            }

            const float dur = 0.52f;
            t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                float inv = u - 1f;
                float easeBack = 1f + 2.5f * inv * inv * inv + 1.5f * inv * inv;
                float escala = arbolJoven != null ? Mathf.Lerp(0.42f, 1f, easeBack) : Mathf.Lerp(1.18f, 1.42f, u);
                rt.localScale = Vector3.one * escala;
                yield return null;
            }
            rt.localScale = arbolJoven != null ? Vector3.one : Vector3.one * 1.42f;
        }

        private void MarcarMisionLista(int indiceMision, string mensaje, string claveAudio)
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
                _textosMision[indiceMision].text = "LISTO - " + _textosMision[indiceMision].text;
            }
            if (_bannerTexto != null) _bannerTexto.text = mensaje;

            if (_misionesCompletadas >= TOTAL_MISIONES && !_completado)
            {
                _completado = true;
                string sufFinal = indiceMision == 0 ? "basura_ok" : (indiceMision == 1 ? "hacha_ok" : "brote_ok");
                HablarYTraducirSeccion(claveAudio, sufFinal, "Misión 3/3", mensaje);
                StartCoroutine(CompletarMisionRescate());
            }
            else
            {
                string sufSenas = indiceMision == 0 ? "basura_ok" : (indiceMision == 1 ? "hacha_ok" : "brote_ok");
                HablarYTraducirSeccion(claveAudio, sufSenas, "Misión " + _misionesCompletadas + "/3", mensaje);
            }
        }

        private IEnumerator CompletarMisionRescate()
        {
            if (Efectos != null && _tablero != null)
            {
                Efectos.LanzarDestellos(_tablero, Vector2.zero, new Color(1f, 0.90f, 0.25f, 1f), 18);
            }
            yield return new WaitForSecondsRealtime(PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.2f : 0.80f);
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
