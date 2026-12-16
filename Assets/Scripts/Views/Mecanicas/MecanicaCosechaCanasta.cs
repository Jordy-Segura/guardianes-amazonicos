using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views.Mecanicas
{
    /// <summary>
    /// Mecánica creativa para Nivel 1 · Escena 9 (HU-09: Identificar el plátano).
    /// En lugar de selección pasiva, el estudiante cosecha el fruto correcto arrastrándolo
    /// (o tocando fruto + canasta en modo accesible) hacia una canasta amazónica tejida.
    /// </summary>
    public sealed class MecanicaCosechaCanasta : MecanicaRetoBase
    {
        private ElementoArrastrableUI[] _frutos;
        private ElementoArrastrableUI _frutoSeleccionadoToque;
        private ZonaDestinoUI _zonaCanasta;
        private RectTransform _rectCanasta;
        private TMP_Text _textoCanasta;
        private TMP_Text _bannerTexto;
        private bool _cosechado;

        protected override void ConstruirMecanica()
        {
            Sprite[] sprites = Configuracion.ImagenesOpciones;
            int indiceCorrecto = Configuracion.IndiceCorrecto;
            if (sprites == null || sprites.Length < 3) return;

            // Banner guía sobre la zona de cosecha
            _bannerTexto = CrearBannerInstruccion(
                ContenedorMecanica,
                new Vector2(880f, -642f),
                new Vector2(920f, 56f),
                "Arrastra el PLÁTANO dentro de la canasta amazónica (o tócalo y toca la canasta)");

            // Tres frutos cosechables a la izquierda/centro (sin texto, siguiendo diseño del Nivel 1)
            float[] centrosX = { 982f, 1185f, 1388f };
            _frutos = new ElementoArrastrableUI[3];

            for (int i = 0; i < 3; i++)
            {
                GameObject go = CrearTarjetaInteractiva(
                    ContenedorMecanica,
                    "FrutoCosechable_" + i,
                    new Vector2(centrosX[i], -834f),
                    new Vector2(186f, 224f),
                    sprites[i],
                    null,
                    out Image halo);

                ElementoArrastrableUI drag = go.AddComponent<ElementoArrastrableUI>();
                drag.Configurar("fruto_" + i, i, i == indiceCorrecto, ContenedorMecanica, halo, true);
                drag.OnInicioArrastre += AlIniciarArrastre;
                drag.OnArrastrando += AlArrastrar;
                drag.OnSoltado += AlSoltarFruto;
                drag.OnTocado += AlTocarFruto;
                _frutos[i] = drag;
            }

            // Canasta amazónica receptora a la derecha
            GameObject canastaGo = new GameObject("CanastaAmazonica", typeof(RectTransform), typeof(Image));
            canastaGo.transform.SetParent(ContenedorMecanica, false);
            _rectCanasta = ConfigurarCentroTopLeft(canastaGo.transform as RectTransform, new Vector2(1675f, -834f), new Vector2(276f, 260f));

            Image imgCanasta = canastaGo.GetComponent<Image>();
            imgCanasta.sprite = CargarProp("prop_canasta_amazonica");
            imgCanasta.preserveAspect = true;
            imgCanasta.raycastTarget = true;

            // Halo luminoso detrás/sobre la canasta
            GameObject resGo = new GameObject("BrilloCanasta", typeof(RectTransform), typeof(Image));
            resGo.transform.SetParent(_rectCanasta, false);
            resGo.transform.SetAsFirstSibling();
            RectTransform rrt = resGo.transform as RectTransform;
            rrt.anchorMin = new Vector2(-0.08f, -0.08f);
            rrt.anchorMax = new Vector2(1.08f, 1.08f);
            rrt.offsetMin = Vector2.zero;
            rrt.offsetMax = Vector2.zero;
            Image imgRes = resGo.GetComponent<Image>();
            imgRes.sprite = CargarProp("prop_anillo");
            imgRes.preserveAspect = true;
            imgRes.raycastTarget = false;

            _zonaCanasta = canastaGo.AddComponent<ZonaDestinoUI>();
            _zonaCanasta.Configurar("canasta", imgRes, new Color(1f, 0.90f, 0.28f, 0.55f), new Color(0.32f, 0.95f, 0.36f, 0.92f));
            _zonaCanasta.MostrarPulsoGuia(true);
            _zonaCanasta.OnZonaTocada += AlTocarCanasta;

            // Etiqueta pequeña debajo de la canasta
            _textoCanasta = CrearBannerInstruccion(
                ContenedorMecanica,
                new Vector2(1542f, -958f),
                new Vector2(268f, 44f),
                "Suelta aquí",
                new Color(0.16f, 0.58f, 0.24f, 0.96f),
                Color.white);
            _textoCanasta.fontSizeMax = 21f;
        }

        private void AlIniciarArrastre(ElementoArrastrableUI fruto)
        {
            if (_cosechado) return;
            LimpiarSeleccionToque();
            Presenter.ReproducirPronunciacionOpcion(fruto.IndiceOpcion);
        }

        private void AlArrastrar(ElementoArrastrableUI fruto, Vector2 posicionPantalla)
        {
            if (_zonaCanasta == null || _cosechado) return;
            bool encima = _zonaCanasta.ContienePuntoPantalla(posicionPantalla, null, 45f);
            _zonaCanasta.MostrarResaltado(encima);
        }

        private void AlSoltarFruto(ElementoArrastrableUI fruto, PointerEventData eventData)
        {
            if (_zonaCanasta == null || _cosechado)
            {
                fruto.VolverAOrigenSuave();
                return;
            }

            _zonaCanasta.MostrarResaltado(false);
            if (_zonaCanasta.ContienePuntoPantalla(eventData.position, eventData.pressEventCamera, 55f))
            {
                EvaluarEntregaEnCanasta(fruto);
            }
            else
            {
                fruto.VolverAOrigenSuave();
            }
        }

        private void AlTocarFruto(ElementoArrastrableUI fruto)
        {
            if (_cosechado) return;
            Presenter.ReproducirPronunciacionOpcion(fruto.IndiceOpcion);

            if (_frutoSeleccionadoToque == fruto)
            {
                // Segundo toque al mismo fruto lo envía directo a la canasta para máxima facilidad
                EvaluarEntregaEnCanasta(fruto);
                return;
            }

            LimpiarSeleccionToque();
            _frutoSeleccionadoToque = fruto;
            fruto.MarcarSeleccionToque(true);
            if (_textoCanasta != null) _textoCanasta.text = "¡Toca la canasta!";
        }

        private void AlTocarCanasta(ZonaDestinoUI zona)
        {
            if (_cosechado || _frutoSeleccionadoToque == null) return;
            EvaluarEntregaEnCanasta(_frutoSeleccionadoToque);
        }

        private void EvaluarEntregaEnCanasta(ElementoArrastrableUI fruto)
        {
            LimpiarSeleccionToque();
            if (fruto.EsCorrecto)
            {
                _cosechado = true;
                BloquearTodosFrutos(true);
                _zonaCanasta.MostrarPulsoGuia(false);
                _zonaCanasta.ReproducirReboteAcierto();
                if (_textoCanasta != null) _textoCanasta.text = "¡Cosechado!";
                if (_bannerTexto != null) _bannerTexto.text = "¡Genial! Cosechaste el plátano amazónico";
                StartCoroutine(AnimarEntradaACanasta(fruto));
                return;
            }

            _zonaCanasta.ReproducirSacudidaError();
            fruto.VolverAOrigenSuave(true);
            if (_textoCanasta != null) _textoCanasta.text = "Suelta aquí";
            ReportarError(fruto.IndiceOpcion);
        }

        private IEnumerator AnimarEntradaACanasta(ElementoArrastrableUI fruto)
        {
            RectTransform rt = fruto.transform as RectTransform;
            Vector3 inicio = rt.position;
            Vector3 destino = _rectCanasta.position + new Vector3(0f, 18f, 0f);
            Vector3 escInicio = rt.localScale;
            float dur = PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.12f : 0.42f;
            float t = 0f;

            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                float arco = Mathf.Sin(u * Mathf.PI) * 70f;
                rt.position = Vector3.Lerp(inicio, destino, u) + new Vector3(0f, arco, 0f);
                rt.localScale = Vector3.Lerp(escInicio, Vector3.one * 0.58f, u);
                yield return null;
            }

            if (Efectos != null)
            {
                Efectos.LanzarDestellos(_rectCanasta, new Vector2(0f, 30f), new Color(1f, 0.90f, 0.25f, 1f), 16);
            }

            yield return new WaitForSecondsRealtime(PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.15f : 0.55f);
            CompletarReto(fruto.IndiceOpcion);
        }

        private void LimpiarSeleccionToque()
        {
            if (_frutoSeleccionadoToque != null)
            {
                _frutoSeleccionadoToque.MarcarSeleccionToque(false);
                _frutoSeleccionadoToque = null;
            }
        }

        private void BloquearTodosFrutos(bool bloquear)
        {
            if (_frutos == null) return;
            for (int i = 0; i < _frutos.Length; i++)
            {
                if (_frutos[i] != null) _frutos[i].Bloqueado = bloquear;
            }
        }

        protected override void AlReintentar()
        {
            if (_cosechado) return;
            LimpiarSeleccionToque();
            if (_textoCanasta != null) _textoCanasta.text = "Suelta aquí";
            if (_frutos != null)
            {
                for (int i = 0; i < _frutos.Length; i++)
                {
                    if (_frutos[i] != null) _frutos[i].RestaurarInmediato();
                }
            }
        }
    }
}
