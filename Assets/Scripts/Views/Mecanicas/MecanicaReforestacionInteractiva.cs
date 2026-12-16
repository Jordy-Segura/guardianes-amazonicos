using System.Collections;
using GuardianesAmazonicos.Presenters;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views.Mecanicas
{
    /// <summary>
    /// Mecánica creativa para Nivel 2 · Escena 10 (HU-21: Proteger el hábitat sembrando árboles).
    /// Convierte el claro de tierra fértil en un mini-juego interactivo de reforestación:
    /// el estudiante arrastra (o toca y coloca) un brote verde en cada uno de los 3 puntos
    /// de siembra y ve crecer en vivo un árbol amazónico real en cada lugar, evitando
    /// acciones dañinas como talar árboles o arrojar desechos al río.
    /// </summary>
    public sealed class MecanicaReforestacionInteractiva : MecanicaRetoBase
    {
        private const int ARBOLES_META = 3;

        private static readonly Vector2[] PUNTOS_SIEMBRA_ANCHOR =
        {
            new Vector2(0.32f, 0.24f),
            new Vector2(0.50f, 0.18f),
            new Vector2(0.68f, 0.24f)
        };

        private static readonly float[] ESCALAS_ARBOL = { 0.86f, 1.04f, 0.88f };

        private ProtegerHabitatArbolesPresenter _presenterArboles;
        private RectTransform _tablero;
        private ZonaDestinoUI[] _hoyosSiembra;
        private RectTransform[] _arbolesCrecidos;
        private ElementoArrastrableUI[] _herramientas;
        private ElementoArrastrableUI _seleccionadaToque;
        private TMP_Text _textoContador;
        private Image[] _estrellasSiembra;
        private TMP_Text _bannerTexto;
        private int _sembrados;
        private bool _completado;

        protected override void ConstruirMecanica()
        {
            _presenterArboles = Presenter as ProtegerHabitatArbolesPresenter;
            RectTransform marcoContenedor = Vista.ObtenerMarcoContenedor();
            if (marcoContenedor != null)
            {
                RedimensionarMarcoYEscena(new Vector2(886f, -196f), new Vector2(888f, 430f));
            }

            _tablero = Vista.ObtenerMarcoEscena();
            if (_tablero == null) _tablero = marcoContenedor;
            if (_tablero == null) return;

            // 1. Contador superior de reforestación con 3 estrellas
            ConstruirContadorSiembra(new Vector2(886f, -134f), new Vector2(888f, 52f));

            // 2. Tres puntos luminosos de siembra sobre la tierra fértil del claro
            Sprite anillo = CargarProp("prop_anillo");
            _hoyosSiembra = new ZonaDestinoUI[ARBOLES_META];
            _arbolesCrecidos = new RectTransform[ARBOLES_META];

            for (int i = 0; i < ARBOLES_META; i++)
            {
                GameObject hoyoGo = new GameObject("PuntoSiembra_" + i, typeof(RectTransform), typeof(Image));
                hoyoGo.transform.SetParent(_tablero, false);
                RectTransform hrt = hoyoGo.transform as RectTransform;
                hrt.anchorMin = PUNTOS_SIEMBRA_ANCHOR[i];
                hrt.anchorMax = PUNTOS_SIEMBRA_ANCHOR[i];
                hrt.pivot = new Vector2(0.5f, 0.5f);
                hrt.anchoredPosition = Vector2.zero;
                hrt.sizeDelta = new Vector2(118f, 118f);

                Image imgHoyo = hoyoGo.GetComponent<Image>();
                imgHoyo.sprite = anillo;
                imgHoyo.preserveAspect = true;
                imgHoyo.raycastTarget = true;

                // Indicador "+" pequeño dentro del hoyo
                GameObject plusGo = new GameObject("SignoSiembra", typeof(RectTransform), typeof(TextMeshProUGUI));
                plusGo.transform.SetParent(hrt, false);
                RectTransform prt = plusGo.transform as RectTransform;
                prt.anchorMin = Vector2.zero;
                prt.anchorMax = Vector2.one;
                prt.offsetMin = Vector2.zero;
                prt.offsetMax = Vector2.zero;
                TextMeshProUGUI tmpPlus = plusGo.GetComponent<TextMeshProUGUI>();
                tmpPlus.font = Fuente;
                tmpPlus.text = "+";
                tmpPlus.fontSize = 46f;
                tmpPlus.fontStyle = FontStyles.Bold;
                tmpPlus.alignment = TextAlignmentOptions.Center;
                tmpPlus.color = new Color(1f, 0.98f, 0.80f, 0.95f);
                tmpPlus.raycastTarget = false;

                ZonaDestinoUI zona = hoyoGo.AddComponent<ZonaDestinoUI>();
                zona.Configurar("hoyo_" + i, imgHoyo, new Color(0.45f, 1f, 0.42f, 0.72f), new Color(1f, 0.94f, 0.25f, 0.98f));
                zona.MostrarPulsoGuia(true);
                zona.OnZonaTocada += AlTocarHoyo;
                _hoyosSiembra[i] = zona;
            }

            // 3. Banner guía debajo del claro
            _bannerTexto = CrearBannerInstruccion(
                ContenedorMecanica,
                new Vector2(886f, -636f),
                new Vector2(888f, 48f),
                "Arrastra la acción que protege el bosque a los 3 espacios de tierra fértil");
            _bannerTexto.fontSizeMax = 21f;

            // 4. Tres tarjetas/herramientas arrastrables abajo (usando prop_brote_semilla + distractores del juego)
            Sprite[] spritesConfig = Configuracion.ImagenesOpciones;
            string[] opciones = Configuracion.Opciones;
            int indiceCorrecto = Configuracion.IndiceCorrecto;
            Sprite spriteBrote = CargarProp("prop_brote_semilla");

            float[] centrosX = { 1038f, 1330f, 1622f };
            _herramientas = new ElementoArrastrableUI[3];

            for (int i = 0; i < 3; i++)
            {
                Sprite imgOpcion = (i == indiceCorrecto && spriteBrote != null)
                    ? spriteBrote
                    : (spritesConfig != null && i < spritesConfig.Length ? spritesConfig[i] : null);
                string etiqueta = opciones != null && i < opciones.Length ? opciones[i] : string.Empty;

                GameObject go = CrearTarjetaInteractiva(
                    ContenedorMecanica,
                    "AccionBosque_" + i,
                    new Vector2(centrosX[i], -844f),
                    new Vector2(252f, 282f),
                    imgOpcion,
                    etiqueta,
                    out Image halo);

                ElementoArrastrableUI drag = go.AddComponent<ElementoArrastrableUI>();
                drag.Configurar("accion_" + i, i, i == indiceCorrecto, ContenedorMecanica, halo, true);
                drag.OnInicioArrastre += AlIniciarArrastre;
                drag.OnArrastrando += AlArrastrar;
                drag.OnSoltado += AlSoltarAccion;
                drag.OnTocado += AlTocarAccion;
                _herramientas[i] = drag;
            }

            ActualizarContador();
        }

        private void ConstruirContadorSiembra(Vector2 posTopLeft, Vector2 tamano)
        {
            GameObject barraGo = new GameObject("ContadorReforestacion", typeof(RectTransform), typeof(Image), typeof(Outline));
            barraGo.transform.SetParent(ContenedorMecanica, false);
            RectTransform brt = ConfigurarTopLeft(barraGo.transform as RectTransform, posTopLeft, tamano);

            Image bg = barraGo.GetComponent<Image>();
            bg.sprite = Resources.Load<Sprite>("UI/Sprites/PlacaTituloNivel");
            bg.type = bg.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            bg.color = CremaPanel;
            bg.raycastTarget = false;

            Outline borde = barraGo.GetComponent<Outline>();
            borde.effectColor = BordeDorado;
            borde.effectDistance = new Vector2(2.5f, -2.5f);

            GameObject txtGo = new GameObject("TextoContador", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(brt, false);
            ConfigurarTopLeft(txtGo.transform as RectTransform, new Vector2(28f, -4f), new Vector2(560f, tamano.y - 8f));
            _textoContador = txtGo.GetComponent<TextMeshProUGUI>();
            _textoContador.font = Fuente;
            _textoContador.fontSize = 25f;
            _textoContador.fontStyle = FontStyles.Bold;
            _textoContador.alignment = TextAlignmentOptions.MidlineLeft;
            _textoContador.color = VerdeSelva;
            _textoContador.raycastTarget = false;

            Sprite estrella = EfectosAmbienteSelva.ObtenerSpriteEstrella();
            _estrellasSiembra = new Image[ARBOLES_META];
            for (int i = 0; i < ARBOLES_META; i++)
            {
                GameObject eGo = new GameObject("EstrellaArbol_" + i, typeof(RectTransform), typeof(Image));
                eGo.transform.SetParent(brt, false);
                ConfigurarCentroTopLeft(eGo.transform as RectTransform, new Vector2(705f + i * 58f, -tamano.y * 0.5f), new Vector2(42f, 42f));
                Image img = eGo.GetComponent<Image>();
                img.sprite = estrella;
                img.preserveAspect = true;
                img.raycastTarget = false;
                _estrellasSiembra[i] = img;
            }
        }

        private void Update()
        {
            if (_arbolesCrecidos == null || PanelConfiguracionAccesibilidad.MovimientoReducidoActivo) return;
            float t = Time.unscaledTime;
            for (int i = 0; i < _arbolesCrecidos.Length; i++)
            {
                RectTransform arbol = _arbolesCrecidos[i];
                if (arbol == null || arbol.localScale.x < 0.7f) continue;
                float brisa = Mathf.Sin(t * 2.6f + i * 1.4f) * 2.2f;
                arbol.localEulerAngles = new Vector3(0f, 0f, brisa);
            }
        }

        private void AlIniciarArrastre(ElementoArrastrableUI item)
        {
            if (_completado) return;
            LimpiarSeleccionToque();
            Presenter.ReproducirPronunciacionOpcion(item.IndiceOpcion);
        }

        private void AlArrastrar(ElementoArrastrableUI item, Vector2 posPantalla)
        {
            if (_completado || _hoyosSiembra == null) return;
            for (int i = 0; i < _hoyosSiembra.Length; i++)
            {
                ZonaDestinoUI z = _hoyosSiembra[i];
                if (z == null || z.Ocupada) continue;
                z.MostrarResaltado(z.ContienePuntoPantalla(posPantalla, null, 45f));
            }
        }

        private void AlSoltarAccion(ElementoArrastrableUI item, PointerEventData eventData)
        {
            ApagarResaltados();
            if (_completado)
            {
                item.VolverAOrigenSuave();
                return;
            }

            // Verificar si se soltó sobre algún hoyo disponible o sobre el claro de tierra
            int hoyoLibre = BuscarHoyoEnPunto(eventData.position, eventData.pressEventCamera);
            bool sobreTablero = _tablero != null &&
                                RectTransformUtility.RectangleContainsScreenPoint(_tablero, eventData.position, eventData.pressEventCamera);

            if (hoyoLibre >= 0)
            {
                EvaluarSiembra(item, hoyoLibre);
                return;
            }

            if (sobreTablero)
            {
                int siguienteLibre = BuscarPrimerHoyoLibre();
                if (siguienteLibre >= 0)
                {
                    EvaluarSiembra(item, siguienteLibre);
                    return;
                }
            }

            item.VolverAOrigenSuave();
        }

        private void AlTocarAccion(ElementoArrastrableUI item)
        {
            if (_completado) return;
            Presenter.ReproducirPronunciacionOpcion(item.IndiceOpcion);

            if (!item.EsCorrecto)
            {
                // Si el niño toca una acción dañina intentando usarla, primero la selecciona; al tocar de nuevo o tocar el bosque, explica el error
                if (_seleccionadaToque == item)
                {
                    EvaluarSiembra(item, Mathf.Max(0, BuscarPrimerHoyoLibre()));
                    return;
                }
            }
            else if (_seleccionadaToque == item)
            {
                int libre = BuscarPrimerHoyoLibre();
                if (libre >= 0)
                {
                    EvaluarSiembra(item, libre);
                    return;
                }
            }

            LimpiarSeleccionToque();
            _seleccionadaToque = item;
            item.MarcarSeleccionToque(true);
            if (_bannerTexto != null) _bannerTexto.text = "¡Ahora toca uno de los círculos verdes en la tierra fértil!";
        }

        private void AlTocarHoyo(ZonaDestinoUI zona)
        {
            if (_completado || zona == null || zona.Ocupada) return;
            int idx = System.Array.IndexOf(_hoyosSiembra, zona);
            if (idx < 0) return;

            if (_seleccionadaToque != null)
            {
                EvaluarSiembra(_seleccionadaToque, idx);
                return;
            }

            // Si tocó el hoyo sin seleccionar herramienta, dar una indicación amable
            if (_bannerTexto != null) _bannerTexto.text = "¡Primero elige o arrastra la acción que ayuda a proteger el bosque!";
        }

        private void EvaluarSiembra(ElementoArrastrableUI item, int indiceHoyo)
        {
            LimpiarSeleccionToque();
            if (!item.EsCorrecto)
            {
                if (indiceHoyo >= 0 && indiceHoyo < _hoyosSiembra.Length && _hoyosSiembra[indiceHoyo] != null)
                {
                    _hoyosSiembra[indiceHoyo].ReproducirSacudidaError();
                }
                item.VolverAOrigenSuave(true);
                ReportarError(item.IndiceOpcion);
                return;
            }

            if (indiceHoyo < 0 || indiceHoyo >= _hoyosSiembra.Length || _hoyosSiembra[indiceHoyo].Ocupada)
            {
                item.VolverAOrigenSuave();
                return;
            }

            // ¡Sembrar un árbol real en ese punto!
            ZonaDestinoUI hoyo = _hoyosSiembra[indiceHoyo];
            hoyo.Ocupada = true;
            hoyo.MostrarPulsoGuia(false);
            hoyo.gameObject.SetActive(false);

            item.VolverAOrigenSuave();
            _sembrados++;
            ActualizarContador();

            StartCoroutine(HacerBrotarArbolEn(indiceHoyo));

            if (_sembrados >= ARBOLES_META)
            {
                _completado = true;
                BloquearHerramientas(true);
                if (_bannerTexto != null) _bannerTexto.text = "¡Bosque reforestado! Los 3 árboles protegen a los animales amazónicos";
                StartCoroutine(FinalizarReforestacion(item.IndiceOpcion));
            }
            else
            {
                int faltan = ARBOLES_META - _sembrados;
                if (_bannerTexto != null)
                {
                    _bannerTexto.text = faltan == 1
                        ? "¡Qué lindo árbol! Siembra 1 árbol más para completar el bosque"
                        : "¡Muy bien! Siembra " + faltan + " árboles más en la tierra fértil";
                }
            }
        }

        private IEnumerator HacerBrotarArbolEn(int indice)
        {
            Sprite spriteArbol = _presenterArboles != null ? _presenterArboles.SpriteArbolCreciente : null;
            if (spriteArbol == null || _tablero == null) yield break;

            GameObject go = new GameObject("ArbolSembrado_" + indice, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_tablero, false);
            RectTransform rt = go.transform as RectTransform;
            Vector2 anchor = PUNTOS_SIEMBRA_ANCHOR[indice];
            rt.anchorMin = new Vector2(anchor.x, anchor.y - 0.08f);
            rt.anchorMax = new Vector2(anchor.x, anchor.y - 0.08f);
            rt.pivot = new Vector2(0.5f, 0.08f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(275f, 298f);
            rt.localScale = Vector3.zero;

            Image img = go.GetComponent<Image>();
            img.sprite = spriteArbol;
            img.preserveAspect = true;
            img.raycastTarget = false;
            _arbolesCrecidos[indice] = rt;

            if (Efectos != null)
            {
                Efectos.LanzarDestellos(rt, new Vector2(0f, 110f), VerdeBrillo, 12);
            }

            float escFinal = ESCALAS_ARBOL[indice];
            if (PanelConfiguracionAccesibilidad.MovimientoReducidoActivo)
            {
                rt.localScale = Vector3.one * escFinal;
                yield break;
            }

            const float dur = 0.68f;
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

        private IEnumerator FinalizarReforestacion(int indiceCorrecto)
        {
            if (_presenterArboles != null)
            {
                _presenterArboles.MarcarArbolesSembradosEnVivo(true);
            }

            yield return new WaitForSecondsRealtime(PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.25f : 0.95f);

            if (Efectos != null && _tablero != null)
            {
                Efectos.LanzarDestellos(_tablero, Vector2.zero, new Color(1f, 0.90f, 0.25f, 1f), 18);
            }

            yield return new WaitForSecondsRealtime(PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.15f : 0.45f);
            CompletarReto(indiceCorrecto);
        }

        private void ActualizarContador()
        {
            if (_textoContador != null)
            {
                _textoContador.text = "Árboles sembrados: " + _sembrados + " / " + ARBOLES_META;
            }

            if (_estrellasSiembra != null)
            {
                for (int i = 0; i < _estrellasSiembra.Length; i++)
                {
                    if (_estrellasSiembra[i] == null) continue;
                    bool ganada = i < _sembrados;
                    _estrellasSiembra[i].color = ganada ? Color.white : new Color(0.75f, 0.75f, 0.72f, 0.38f);
                    _estrellasSiembra[i].transform.localScale = ganada ? Vector3.one * 1.12f : Vector3.one * 0.90f;
                }
            }
        }

        private int BuscarHoyoEnPunto(Vector2 posPantalla, Camera cam)
        {
            if (_hoyosSiembra == null) return -1;
            for (int i = 0; i < _hoyosSiembra.Length; i++)
            {
                if (_hoyosSiembra[i] != null && !_hoyosSiembra[i].Ocupada &&
                    _hoyosSiembra[i].ContienePuntoPantalla(posPantalla, cam, 55f))
                {
                    return i;
                }
            }
            return -1;
        }

        private int BuscarPrimerHoyoLibre()
        {
            if (_hoyosSiembra == null) return -1;
            for (int i = 0; i < _hoyosSiembra.Length; i++)
            {
                if (_hoyosSiembra[i] != null && !_hoyosSiembra[i].Ocupada) return i;
            }
            return -1;
        }

        private void ApagarResaltados()
        {
            if (_hoyosSiembra == null) return;
            for (int i = 0; i < _hoyosSiembra.Length; i++)
            {
                if (_hoyosSiembra[i] != null && !_hoyosSiembra[i].Ocupada) _hoyosSiembra[i].MostrarResaltado(false);
            }
        }

        private void LimpiarSeleccionToque()
        {
            if (_seleccionadaToque != null)
            {
                _seleccionadaToque.MarcarSeleccionToque(false);
                _seleccionadaToque = null;
            }
        }

        private void BloquearHerramientas(bool bloquear)
        {
            if (_herramientas == null) return;
            for (int i = 0; i < _herramientas.Length; i++)
            {
                if (_herramientas[i] != null) _herramientas[i].Bloqueado = bloquear;
            }
        }

        protected override void AlReintentar()
        {
            if (_completado) return;
            LimpiarSeleccionToque();
            if (_herramientas != null)
            {
                for (int i = 0; i < _herramientas.Length; i++)
                {
                    if (_herramientas[i] != null) _herramientas[i].RestaurarInmediato();
                }
            }
        }
    }
}
