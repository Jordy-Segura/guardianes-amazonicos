using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views.Mecanicas
{
    /// <summary>
    /// Mecánica creativa para Nivel 2 · Escena 1 (HU-13: Proteger el hogar del Mono Curioso).
    /// Tras la bienvenida del nivel, el bosque del mono aparece con 3 amenazas reales
    /// (dos montones de basura y un hacha junto al tronco). El estudiante limpia la basura
    /// llevándola al tacho de reciclaje y retira el hacha para llenar la barra de «Salud del Hogar».
    /// </summary>
    public sealed class MecanicaLimpiarHabitat : MecanicaRetoBase
    {
        private const int TOTAL_AMENAZAS = 3;

        private ElementoArrastrableUI[] _amenazas;
        private ElementoArrastrableUI _seleccionadaToque;
        private ZonaDestinoUI _zonaTacho;
        private RectTransform _rectTacho;
        private Image _barraRelleno;
        private Image[] _estrellasProgreso;
        private TMP_Text _textoSalud;
        private TMP_Text _bannerTexto;
        private int _limpiadas;
        private bool _completado;

        protected override void ConstruirMecanica()
        {
            RectTransform marcoContenedor = Vista.ObtenerMarcoContenedor();
            if (marcoContenedor != null)
            {
                RedimensionarMarcoYEscena(new Vector2(858f, -178f), new Vector2(968f, 512f));
            }

            RectTransform tablero = Vista.ObtenerMarcoEscena();
            if (tablero == null) tablero = marcoContenedor;
            if (tablero == null) return;

            // 1. Tres amenazas interactivas colocadas sobre el bosque del Mono Curioso
            _amenazas = new ElementoArrastrableUI[TOTAL_AMENAZAS];
            Sprite spriteBasura = CargarProp("prop_basura_suelta");
            Sprite spriteHacha = CargarProp("prop_hacha_peligro");

            _amenazas[0] = CrearAmenazaEnBosque(tablero, "BasuraBosque_1", spriteBasura, new Vector2(0.24f, 0.22f), new Vector2(138f, 138f), 0);
            _amenazas[1] = CrearAmenazaEnBosque(tablero, "BasuraBosque_2", spriteBasura, new Vector2(0.76f, 0.20f), new Vector2(132f, 132f), 0);
            _amenazas[2] = CrearAmenazaEnBosque(tablero, "HachaPeligro", spriteHacha, new Vector2(0.14f, 0.56f), new Vector2(146f, 146f), 2);

            // 2. Banner de misión claro debajo del marco
            _bannerTexto = CrearBannerInstruccion(
                ContenedorMecanica,
                new Vector2(860f, -708f),
                new Vector2(964f, 58f),
                "Lleva la basura al tacho verde y retira el hacha para cuidar el bosque");

            // 3. Panel de Salud del Hogar (izquierda abajo)
            ConstruirPanelSaludHogar(new Vector2(862f, -782f), new Vector2(610f, 196f));

            // 4. Tacho verde de reciclaje (derecha abajo)
            GameObject tachoGo = new GameObject("TachoReciclaje", typeof(RectTransform), typeof(Image));
            tachoGo.transform.SetParent(ContenedorMecanica, false);
            _rectTacho = ConfigurarCentroTopLeft(tachoGo.transform as RectTransform, new Vector2(1660f, -876f), new Vector2(228f, 228f));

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

            ActualizarProgresoVisual();
        }

        private ElementoArrastrableUI CrearAmenazaEnBosque(
            RectTransform tablero,
            string nombre,
            Sprite sprite,
            Vector2 anchorPos,
            Vector2 tamano,
            int indiceOpcionRelacionada)
        {
            GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(tablero, false);
            RectTransform rt = go.transform as RectTransform;
            rt.anchorMin = anchorPos;
            rt.anchorMax = anchorPos;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = tamano;

            // Halo suave naranja para que el niño identifique fácilmente los objetos a retirar
            GameObject haloGo = new GameObject("HaloAmenaza", typeof(RectTransform), typeof(Image));
            haloGo.transform.SetParent(rt, false);
            RectTransform hrt = haloGo.transform as RectTransform;
            hrt.anchorMin = new Vector2(-0.14f, -0.14f);
            hrt.anchorMax = new Vector2(1.14f, 1.14f);
            hrt.offsetMin = Vector2.zero;
            hrt.offsetMax = Vector2.zero;
            Image halo = haloGo.GetComponent<Image>();
            halo.sprite = CargarProp("prop_anillo");
            halo.color = new Color(1f, 0.55f, 0.18f, 0.80f);
            halo.preserveAspect = true;
            halo.raycastTarget = false;

            Image img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = true;

            ElementoArrastrableUI drag = go.AddComponent<ElementoArrastrableUI>();
            drag.Configurar(nombre, indiceOpcionRelacionada, true, ContenedorMecanica, halo, true);
            drag.OnInicioArrastre += _ => LimpiarSeleccion();
            drag.OnArrastrando += (_, pos) =>
            {
                if (_zonaTacho != null) _zonaTacho.MostrarResaltado(_zonaTacho.ContienePuntoPantalla(pos, null, 55f));
            };
            drag.OnSoltado += AlSoltarAmenaza;
            drag.OnTocado += AlTocarAmenaza;
            return drag;
        }

        private void ConstruirPanelSaludHogar(Vector2 posTopLeft, Vector2 tamano)
        {
            GameObject panelGo = new GameObject("PanelSaludHogar", typeof(RectTransform), typeof(Image), typeof(Outline));
            panelGo.transform.SetParent(ContenedorMecanica, false);
            RectTransform prt = ConfigurarTopLeft(panelGo.transform as RectTransform, posTopLeft, tamano);

            Image bg = panelGo.GetComponent<Image>();
            bg.sprite = Resources.Load<Sprite>("UI/Sprites/PlacaTituloNivel");
            bg.type = bg.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            bg.color = CremaPanel;
            bg.raycastTarget = false;

            Outline borde = panelGo.GetComponent<Outline>();
            borde.effectColor = BordeDorado;
            borde.effectDistance = new Vector2(3f, -3f);

            // Título de salud
            GameObject tituloGo = new GameObject("TituloSalud", typeof(RectTransform), typeof(TextMeshProUGUI));
            tituloGo.transform.SetParent(prt, false);
            ConfigurarTopLeft(tituloGo.transform as RectTransform, new Vector2(24f, -14f), new Vector2(560f, 44f));
            _textoSalud = tituloGo.GetComponent<TextMeshProUGUI>();
            _textoSalud.font = Fuente;
            _textoSalud.fontSize = 27f;
            _textoSalud.fontStyle = FontStyles.Bold;
            _textoSalud.alignment = TextAlignmentOptions.Center;
            _textoSalud.color = VerdeSelva;

            // Barra de llenado
            GameObject fondoBarraGo = new GameObject("BarraFondo", typeof(RectTransform), typeof(Image));
            fondoBarraGo.transform.SetParent(prt, false);
            RectTransform fbrt = ConfigurarTopLeft(fondoBarraGo.transform as RectTransform, new Vector2(34f, -72f), new Vector2(542f, 36f));
            fondoBarraGo.GetComponent<Image>().color = new Color(0.84f, 0.88f, 0.78f, 1f);

            GameObject rellenoGo = new GameObject("BarraRelleno", typeof(RectTransform), typeof(Image));
            rellenoGo.transform.SetParent(fbrt, false);
            RectTransform rrt = rellenoGo.transform as RectTransform;
            rrt.anchorMin = Vector2.zero;
            rrt.anchorMax = new Vector2(0f, 1f);
            rrt.offsetMin = Vector2.zero;
            rrt.offsetMax = Vector2.zero;
            _barraRelleno = rellenoGo.GetComponent<Image>();
            _barraRelleno.color = VerdeBrillo;

            // 3 estrellas de logros
            Sprite estrella = EfectosAmbienteSelva.ObtenerSpriteEstrella();
            _estrellasProgreso = new Image[TOTAL_AMENAZAS];
            for (int i = 0; i < TOTAL_AMENAZAS; i++)
            {
                GameObject eGo = new GameObject("EstrellaSalud_" + i, typeof(RectTransform), typeof(Image));
                eGo.transform.SetParent(prt, false);
                ConfigurarCentroTopLeft(eGo.transform as RectTransform, new Vector2(180f + i * 125f, -148f), new Vector2(62f, 62f));
                Image imgE = eGo.GetComponent<Image>();
                imgE.sprite = estrella;
                imgE.preserveAspect = true;
                imgE.color = new Color(0.75f, 0.75f, 0.72f, 0.45f);
                _estrellasProgreso[i] = imgE;
            }
        }

        private void AlSoltarAmenaza(ElementoArrastrableUI amenaza, PointerEventData eventData)
        {
            if (_zonaTacho != null) _zonaTacho.MostrarResaltado(false);
            if (_completado || amenaza.Bloqueado) return;

            bool enTacho = _zonaTacho != null && _zonaTacho.ContienePuntoPantalla(eventData.position, eventData.pressEventCamera, 70f);
            // El hacha también puede retirarse sacándola del árbol o llevándola al tacho
            bool esHachaRetirada = amenaza.Id == "HachaPeligro" && eventData.position.y < Screen.height * 0.42f;

            if (enTacho || esHachaRetirada)
            {
                LimpiarAmenaza(amenaza);
            }
            else
            {
                amenaza.VolverAOrigenSuave();
            }
        }

        private void AlTocarAmenaza(ElementoArrastrableUI amenaza)
        {
            if (_completado || amenaza.Bloqueado) return;

            // El hacha se retira con un toque directo (súper intuitivo), o la basura con toque + tacho (o doble toque)
            if (amenaza.Id == "HachaPeligro" || _seleccionadaToque == amenaza)
            {
                LimpiarAmenaza(amenaza);
                return;
            }

            LimpiarSeleccion();
            _seleccionadaToque = amenaza;
            amenaza.MarcarSeleccionToque(true);
            if (_bannerTexto != null) _bannerTexto.text = "¡Ahora toca el tacho verde para reciclar la basura!";
        }

        private void AlTocarTacho(ZonaDestinoUI zona)
        {
            if (_completado || _seleccionadaToque == null) return;
            LimpiarAmenaza(_seleccionadaToque);
        }

        private void LimpiarAmenaza(ElementoArrastrableUI amenaza)
        {
            LimpiarSeleccion();
            amenaza.Bloqueado = true;
            _limpiadas++;

            if (_zonaTacho != null) _zonaTacho.ReproducirReboteAcierto();
            StartCoroutine(AnimarDesaparicionAlTacho(amenaza));
            ActualizarProgresoVisual();

            if (_limpiadas >= TOTAL_AMENAZAS)
            {
                _completado = true;
                if (_zonaTacho != null) _zonaTacho.MostrarPulsoGuia(false);
                if (_bannerTexto != null) _bannerTexto.text = "¡Bosque limpio y seguro! Protegiste el hogar del Mono Curioso";
                StartCoroutine(FinalizarTrasCelebracion());
            }
            else
            {
                int restantes = TOTAL_AMENAZAS - _limpiadas;
                if (_bannerTexto != null)
                {
                    _bannerTexto.text = restantes == 1
                        ? "¡Muy bien! Solo falta 1 objeto por retirar del bosque"
                        : "¡Genial! Faltan " + restantes + " objetos para dejar limpio el bosque";
                }
            }
        }

        private IEnumerator AnimarDesaparicionAlTacho(ElementoArrastrableUI amenaza)
        {
            RectTransform rt = amenaza.transform as RectTransform;
            Vector3 inicio = rt.position;
            Vector3 destino = _rectTacho != null ? _rectTacho.position + new Vector3(0f, 35f, 0f) : inicio;
            Vector3 escInicio = rt.localScale;
            float dur = PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.12f : 0.36f;
            float t = 0f;

            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                rt.position = Vector3.Lerp(inicio, destino, u);
                rt.localScale = Vector3.Lerp(escInicio, Vector3.zero, u);
                rt.localEulerAngles = new Vector3(0f, 0f, u * 180f);
                yield return null;
            }

            amenaza.gameObject.SetActive(false);
            if (Efectos != null && _rectTacho != null)
            {
                Efectos.LanzarDestellos(_rectTacho, new Vector2(0f, 24f), VerdeBrillo, 12);
            }
        }

        private void ActualizarProgresoVisual()
        {
            float fraccion = Mathf.Clamp01((float)_limpiadas / TOTAL_AMENAZAS);
            if (_barraRelleno != null)
            {
                RectTransform rrt = _barraRelleno.rectTransform;
                rrt.anchorMax = new Vector2(fraccion, 1f);
            }

            if (_textoSalud != null)
            {
                _textoSalud.text = "Salud del hogar del mono: " + _limpiadas + " / " + TOTAL_AMENAZAS;
            }

            if (_estrellasProgreso != null)
            {
                for (int i = 0; i < _estrellasProgreso.Length; i++)
                {
                    if (_estrellasProgreso[i] == null) continue;
                    bool ganada = i < _limpiadas;
                    _estrellasProgreso[i].color = ganada ? Color.white : new Color(0.75f, 0.75f, 0.72f, 0.42f);
                    _estrellasProgreso[i].transform.localScale = ganada ? Vector3.one * 1.12f : Vector3.one * 0.90f;
                }
            }
        }

        private IEnumerator FinalizarTrasCelebracion()
        {
            RectTransform tablero = Vista.ObtenerMarcoEscena();
            if (Efectos != null && tablero != null)
            {
                Efectos.LanzarDestellos(tablero, Vector2.zero, new Color(1f, 0.90f, 0.25f, 1f), 18);
            }

            yield return new WaitForSecondsRealtime(PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.18f : 0.75f);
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
