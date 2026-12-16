using System.Collections;
using GuardianesAmazonicos.Presenters;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views.Mecanicas
{
    /// <summary>
    /// Mecánica creativa para Nivel 2 · Escena 7 (HU-17: Relacionar necesidades vitales
    /// básicas de los animales de la selva). Convierte el recuadro del animal en una zona
    /// receptora viva con burbuja de necesidad y medallas de progreso (Alimento, Agua, Refugio);
    /// el estudiante arrastra la tarjeta correcta directamente hacia el animal (o toca tarjeta + animal).
    /// </summary>
    public sealed class MecanicaEntregarNecesidad : MecanicaRetoBase
    {
        private static readonly string[] NOMBRES_MEDALLAS = { "1. Alimento", "2. Agua", "3. Lugar seguro" };
        private static readonly string[] TEXTOS_BURBUJA =
        {
            "¡Arrastra mi alimento!",
            "¡Arrastra mi agua!",
            "¡Arrastra mi hogar seguro!"
        };

        private NecesidadesVitalesPresenter _presenterNecesidades;
        private ZonaDestinoUI _zonaAnimal;
        private RectTransform _marcoContenedor;
        private ElementoArrastrableUI[] _tarjetas;
        private ElementoArrastrableUI _seleccionadaToque;
        private Image[] _fondosMedallas;
        private Image[] _estrellasMedallas;
        private TMP_Text _textoBurbuja;
        private TMP_Text _bannerTexto;
        private int _rondaActual;
        private bool _bloqueandoEntrega;

        protected override void ConstruirMecanica()
        {
            _presenterNecesidades = Presenter as NecesidadesVitalesPresenter;
            _rondaActual = _presenterNecesidades != null ? _presenterNecesidades.IndiceRondaActual : 0;

            _marcoContenedor = Vista.ObtenerMarcoContenedor();
            if (_marcoContenedor == null) return;

            // 1. Barra de 3 Medallas de Necesidades encima del recuadro del animal
            ConstruirBarraMedallas(new Vector2(885f, -138f), new Vector2(880f, 52f));

            // Ajustar marco e imagen principal juntos para lucir las medallas arriba con amplitud
            RedimensionarMarcoYEscena(new Vector2(895f, -198f), new Vector2(860f, 418f), marcoBloqueaRaycast: true);

            // 2. Convertir el marco del animal en ZonaDestinoUI con halo luminoso
            GameObject haloGo = new GameObject("HaloEntregaAnimal", typeof(RectTransform), typeof(Image));
            haloGo.transform.SetParent(_marcoContenedor, false);
            RectTransform hrt = haloGo.transform as RectTransform;
            hrt.anchorMin = Vector2.zero;
            hrt.anchorMax = Vector2.one;
            hrt.offsetMin = new Vector2(-12f, -12f);
            hrt.offsetMax = new Vector2(12f, 12f);
            Image imgHalo = haloGo.GetComponent<Image>();
            imgHalo.sprite = Resources.Load<Sprite>("UI/Sprites/BrilloSeleccion");
            imgHalo.color = new Color(1f, 0.90f, 0.28f, 0.55f);
            imgHalo.raycastTarget = false;

            _zonaAnimal = _marcoContenedor.gameObject.GetComponent<ZonaDestinoUI>();
            if (_zonaAnimal == null) _zonaAnimal = _marcoContenedor.gameObject.AddComponent<ZonaDestinoUI>();
            _zonaAnimal.Configurar("animal_objetivo", imgHalo, new Color(1f, 0.90f, 0.28f, 0.45f), new Color(0.32f, 0.95f, 0.36f, 0.95f));
            _zonaAnimal.MostrarPulsoGuia(true);
            _zonaAnimal.OnZonaTocada += AlTocarAnimal;

            // Asegurar que el clic directo sobre la imagen del animal llegue a ZonaDestinoUI (en MarcoImagen)
            RectTransform imgRect = Vista.ObtenerMarcoEscena();
            Image imgEscena = imgRect != null ? imgRect.GetComponent<Image>() : null;
            if (imgEscena != null && imgRect != _marcoContenedor) imgEscena.raycastTarget = false;

            // Burbuja de necesidad sobre la esquina superior derecha del animal (en ContenedorMecanica para quedar siempre encima)
            _textoBurbuja = CrearBannerInstruccion(
                ContenedorMecanica,
                new Vector2(1372f, -216f),
                new Vector2(362f, 52f),
                TEXTOS_BURBUJA[0],
                new Color(1f, 0.97f, 0.80f, 0.96f),
                VerdeSelva);
            _textoBurbuja.fontSizeMax = 22f;

            // Banner de guía entre el animal y las tarjetas
            _bannerTexto = CrearBannerInstruccion(
                ContenedorMecanica,
                new Vector2(895f, -630f),
                new Vector2(860f, 48f),
                "Arrastra la necesidad correcta hacia el animal (o tócala y toca al animal)");
            _bannerTexto.fontSizeMax = 21f;

            ReconstruirTarjetasRonda(_rondaActual);
        }

        private void ConstruirBarraMedallas(Vector2 posTopLeft, Vector2 tamano)
        {
            GameObject barraGo = new GameObject("BarraMedallasNecesidades", typeof(RectTransform));
            barraGo.transform.SetParent(ContenedorMecanica, false);
            RectTransform brt = ConfigurarTopLeft(barraGo.transform as RectTransform, posTopLeft, tamano);

            _fondosMedallas = new Image[3];
            _estrellasMedallas = new Image[3];
            Sprite estrella = EfectosAmbienteSelva.ObtenerSpriteEstrella();
            float anchoItem = 278f;

            for (int i = 0; i < 3; i++)
            {
                GameObject itemGo = new GameObject("Medalla_" + i, typeof(RectTransform), typeof(Image), typeof(Outline));
                itemGo.transform.SetParent(brt, false);
                RectTransform irt = ConfigurarTopLeft(itemGo.transform as RectTransform, new Vector2(i * (anchoItem + 22f), 0f), new Vector2(anchoItem, tamano.y));

                Image bg = itemGo.GetComponent<Image>();
                bg.sprite = Resources.Load<Sprite>("UI/Sprites/PlacaTituloNivel");
                bg.type = bg.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
                bg.raycastTarget = false;
                _fondosMedallas[i] = bg;

                Outline borde = itemGo.GetComponent<Outline>();
                borde.effectColor = BordeDorado;
                borde.effectDistance = new Vector2(2f, -2f);

                // Estrella indicadora a la izquierda
                GameObject estGo = new GameObject("Estrella", typeof(RectTransform), typeof(Image));
                estGo.transform.SetParent(irt, false);
                ConfigurarCentroTopLeft(estGo.transform as RectTransform, new Vector2(30f, -tamano.y * 0.5f), new Vector2(34f, 34f));
                Image imgEst = estGo.GetComponent<Image>();
                imgEst.sprite = estrella;
                imgEst.preserveAspect = true;
                imgEst.raycastTarget = false;
                _estrellasMedallas[i] = imgEst;

                // Nombre de la necesidad
                GameObject txtGo = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
                txtGo.transform.SetParent(irt, false);
                ConfigurarTopLeft(txtGo.transform as RectTransform, new Vector2(52f, -4f), new Vector2(anchoItem - 64f, tamano.y - 8f));
                TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
                tmp.font = Fuente;
                tmp.text = NOMBRES_MEDALLAS[i];
                tmp.fontSize = 21f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.MidlineLeft;
                tmp.color = TintaOscura;
                tmp.raycastTarget = false;
            }
        }

        private void ActualizarMedallas(int ronda)
        {
            if (_fondosMedallas == null) return;
            for (int i = 0; i < _fondosMedallas.Length; i++)
            {
                bool completada = i < ronda;
                bool actual = i == ronda;

                if (_fondosMedallas[i] != null)
                {
                    _fondosMedallas[i].color = completada
                        ? new Color(0.76f, 0.96f, 0.72f, 0.98f)
                        : (actual ? new Color(1f, 0.96f, 0.74f, 0.98f) : new Color(0.95f, 0.94f, 0.89f, 0.75f));
                }

                if (_estrellasMedallas[i] != null)
                {
                    _estrellasMedallas[i].color = completada
                        ? Color.white
                        : (actual ? new Color(1f, 0.85f, 0.30f, 0.75f) : new Color(0.7f, 0.7f, 0.68f, 0.35f));
                }
            }

            if (_textoBurbuja != null && ronda >= 0 && ronda < TEXTOS_BURBUJA.Length)
            {
                _textoBurbuja.text = TEXTOS_BURBUJA[ronda];
            }
        }

        private void ReconstruirTarjetasRonda(int ronda)
        {
            _rondaActual = ronda;
            _bloqueandoEntrega = false;
            LimpiarSeleccionToque();
            Vista.OcultarTarjetasTradicionales(true);
            ActualizarMedallas(ronda);

            // Limpiar tarjetas arrastrables previas
            if (_tarjetas != null)
            {
                for (int i = 0; i < _tarjetas.Length; i++)
                {
                    if (_tarjetas[i] != null) Destroy(_tarjetas[i].gameObject);
                }
            }

            Sprite[] sprites = Configuracion.ImagenesOpciones;
            string[] opciones = Configuracion.Opciones;
            int indiceCorrecto = Configuracion.IndiceCorrecto;
            if (sprites == null || sprites.Length < 3) return;

            float[] centrosX = { 1042f, 1324f, 1606f };
            _tarjetas = new ElementoArrastrableUI[3];

            for (int i = 0; i < 3; i++)
            {
                string etiqueta = opciones != null && i < opciones.Length ? opciones[i] : string.Empty;
                GameObject go = CrearTarjetaInteractiva(
                    ContenedorMecanica,
                    "TarjetaNecesidad_" + ronda + "_" + i,
                    new Vector2(centrosX[i], -842f),
                    new Vector2(248f, 286f),
                    sprites[i],
                    etiqueta,
                    out Image halo);

                ElementoArrastrableUI drag = go.AddComponent<ElementoArrastrableUI>();
                drag.Configurar("necesidad_" + i, i, i == indiceCorrecto, ContenedorMecanica, halo, true);
                drag.OnInicioArrastre += AlIniciarArrastre;
                drag.OnArrastrando += AlArrastrar;
                drag.OnSoltado += AlSoltarTarjeta;
                drag.OnTocado += AlTocarTarjeta;
                _tarjetas[i] = drag;
            }
        }

        protected override void AlCambiarRonda(int indiceRonda)
        {
            ReconstruirTarjetasRonda(indiceRonda);
        }

        private void AlIniciarArrastre(ElementoArrastrableUI tarjeta)
        {
            if (_bloqueandoEntrega) return;
            LimpiarSeleccionToque();
            Presenter.ReproducirPronunciacionOpcion(tarjeta.IndiceOpcion);
        }

        private void AlArrastrar(ElementoArrastrableUI tarjeta, Vector2 posPantalla)
        {
            if (_zonaAnimal == null || _bloqueandoEntrega) return;
            _zonaAnimal.MostrarResaltado(_zonaAnimal.ContienePuntoPantalla(posPantalla, null, 35f));
        }

        private void AlSoltarTarjeta(ElementoArrastrableUI tarjeta, PointerEventData eventData)
        {
            if (_zonaAnimal != null) _zonaAnimal.MostrarResaltado(false);
            if (_bloqueandoEntrega)
            {
                tarjeta.VolverAOrigenSuave();
                return;
            }

            if (_zonaAnimal != null && _zonaAnimal.ContienePuntoPantalla(eventData.position, eventData.pressEventCamera, 45f))
            {
                EvaluarEntrega(tarjeta);
            }
            else
            {
                tarjeta.VolverAOrigenSuave();
            }
        }

        private void AlTocarTarjeta(ElementoArrastrableUI tarjeta)
        {
            if (_bloqueandoEntrega) return;
            Presenter.ReproducirPronunciacionOpcion(tarjeta.IndiceOpcion);

            if (_seleccionadaToque == tarjeta)
            {
                EvaluarEntrega(tarjeta);
                return;
            }

            LimpiarSeleccionToque();
            _seleccionadaToque = tarjeta;
            tarjeta.MarcarSeleccionToque(true);
            if (_bannerTexto != null) _bannerTexto.text = "¡Ahora toca la imagen del animal para entregárselo!";
        }

        private void AlTocarAnimal(ZonaDestinoUI zona)
        {
            if (_bloqueandoEntrega || _seleccionadaToque == null) return;
            EvaluarEntrega(_seleccionadaToque);
        }

        private void EvaluarEntrega(ElementoArrastrableUI tarjeta)
        {
            LimpiarSeleccionToque();
            if (tarjeta.EsCorrecto)
            {
                _bloqueandoEntrega = true;
                BloquearTarjetas(true);
                if (_zonaAnimal != null) _zonaAnimal.ReproducirReboteAcierto();
                ActualizarMedallas(_rondaActual + 1);
                if (_textoBurbuja != null) _textoBurbuja.text = "¡Gracias, guardián!";
                StartCoroutine(AnimarEntregaAlAnimal(tarjeta));
                return;
            }

            if (_zonaAnimal != null) _zonaAnimal.ReproducirSacudidaError();
            tarjeta.VolverAOrigenSuave(true);
            if (_bannerTexto != null) _bannerTexto.text = "Arrastra la necesidad correcta hacia el animal (o tócala y toca al animal)";
            ReportarError(tarjeta.IndiceOpcion);
        }

        private IEnumerator AnimarEntregaAlAnimal(ElementoArrastrableUI tarjeta)
        {
            RectTransform rt = tarjeta.transform as RectTransform;
            Vector3 inicio = rt.position;
            Vector3 destino = _marcoContenedor != null ? _marcoContenedor.position : inicio;
            Vector3 escInicio = rt.localScale;
            float dur = PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.12f : 0.40f;
            float t = 0f;

            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                rt.position = Vector3.Lerp(inicio, destino, u);
                rt.localScale = Vector3.Lerp(escInicio, Vector3.one * 0.48f, u);
                yield return null;
            }

            tarjeta.gameObject.SetActive(false);
            if (Efectos != null && _marcoContenedor != null)
            {
                Efectos.LanzarDestellos(_marcoContenedor, Vector2.zero, new Color(1f, 0.90f, 0.25f, 1f), 16);
            }

            yield return new WaitForSecondsRealtime(PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.15f : 0.50f);
            CompletarReto(tarjeta.IndiceOpcion);
        }

        private void LimpiarSeleccionToque()
        {
            if (_seleccionadaToque != null)
            {
                _seleccionadaToque.MarcarSeleccionToque(false);
                _seleccionadaToque = null;
            }
        }

        private void BloquearTarjetas(bool bloquear)
        {
            if (_tarjetas == null) return;
            for (int i = 0; i < _tarjetas.Length; i++)
            {
                if (_tarjetas[i] != null) _tarjetas[i].Bloqueado = bloquear;
            }
        }

        protected override void AlReintentar()
        {
            if (_bloqueandoEntrega) return;
            LimpiarSeleccionToque();
            if (_bannerTexto != null) _bannerTexto.text = "Arrastra la necesidad correcta hacia el animal (o tócala y toca al animal)";
            if (_tarjetas != null)
            {
                for (int i = 0; i < _tarjetas.Length; i++)
                {
                    if (_tarjetas[i] != null) _tarjetas[i].RestaurarInmediato();
                }
            }
        }
    }
}
