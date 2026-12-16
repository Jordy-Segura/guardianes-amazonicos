using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views
{
    /// <summary>
    /// Panel de configuración de accesibilidad y confirmación de salida con el estilo oficial
    /// de Guardianes Amazónicos (marco dorado con hojas y botones cápsula brillantes),
    /// reutilizado por todas las vistas de Nivel 1 y Nivel 2.
    /// </summary>
    public static class PanelConfiguracionAccesibilidad
    {
        public const string ClaveMovimientoReducido = "HU03_MovimientoReducido";
        public const string ClaveVolumenLectura = "HU03_AudioVolumen";

        public static bool MovimientoReducidoActivo => PlayerPrefs.GetInt(ClaveMovimientoReducido, 0) == 1;

        public static float VolumenLectura => Mathf.Clamp01(PlayerPrefs.GetFloat(ClaveVolumenLectura, 1f));

        public static GameObject Construir(RectTransform raiz, AudioSource fuenteAudio, Action alCerrar,
            TMP_FontAsset fuente = null)
        {
            if (raiz == null) return null;
            fuente = EstiloInterfazJuego.ResolverFuenteOficial(fuente);

            GameObject panelGo = EstiloInterfazJuego.CrearContenedorModal(
                raiz, "PanelConfiguracion", "TarjetaConfiguracion", new Vector2(920f, 670f), 55, out RectTransform tarjeta);

            TMP_Text titulo = EstiloInterfazJuego.CrearTexto(tarjeta, "Titulo", "Configuración", new Vector2(80f, -44f), new Vector2(760f, 64f),
                42f, EstiloInterfazJuego.TintaOscura, TextAlignmentOptions.Center, fuente);
            titulo.fontStyle = FontStyles.Bold;
            EstiloInterfazJuego.CrearTexto(tarjeta, "Subtitulo", "Ajusta la experiencia a tus necesidades",
                new Vector2(80f, -110f), new Vector2(760f, 44f), 22f, EstiloInterfazJuego.TintaSuave,
                TextAlignmentOptions.Center, fuente);

            // Movimiento reducido
            EstiloInterfazJuego.CrearTexto(tarjeta, "TextoMovimiento", "Movimiento reducido", new Vector2(92f, -190f),
                new Vector2(360f, 68f), 28f, EstiloInterfazJuego.TintaOscura, TextAlignmentOptions.Left, fuente);

            Button botonMovimiento = EstiloInterfazJuego.CrearBotonPildora(
                tarjeta, "ReducirMovimiento", TextoMovimiento(), new Vector2(490f, -184f), new Vector2(320f, 78f),
                EstiloInterfazJuego.VarianteBoton.Dorado, fuente, 28f);
            TMP_Text etiquetaMovimiento = botonMovimiento.GetComponentInChildren<TMP_Text>();
            botonMovimiento.onClick.AddListener(() =>
            {
                bool reducir = !MovimientoReducidoActivo;
                PlayerPrefs.SetInt(ClaveMovimientoReducido, reducir ? 1 : 0);
                PlayerPrefs.Save();
                AplicarMovimientoReducido(reducir);
                if (etiquetaMovimiento != null) etiquetaMovimiento.text = TextoMovimiento();
            });

            // Volumen de lectura
            TMP_Text etiquetaVolumen = EstiloInterfazJuego.CrearTexto(tarjeta, "TextoAudio", TextoVolumen(),
                new Vector2(92f, -304f), new Vector2(380f, 68f), 26f, EstiloInterfazJuego.TintaOscura,
                TextAlignmentOptions.Left, fuente);

            EstiloInterfazJuego.CrearBotonPildora(
                tarjeta, "BajarVolumen", "-", new Vector2(490f, -298f), new Vector2(146f, 78f),
                EstiloInterfazJuego.VarianteBoton.Dorado, fuente, 36f).onClick.AddListener(() =>
                {
                    AjustarVolumen(-0.1f, fuenteAudio, etiquetaVolumen);
                });

            EstiloInterfazJuego.CrearBotonPildora(
                tarjeta, "SubirVolumen", "+", new Vector2(664f, -298f), new Vector2(146f, 78f),
                EstiloInterfazJuego.VarianteBoton.Dorado, fuente, 36f).onClick.AddListener(() =>
                {
                    AjustarVolumen(0.1f, fuenteAudio, etiquetaVolumen);
                });

            // Confirmación inline de salida
            GameObject cajaConfirmacion = new GameObject("ConfirmacionSalir", typeof(RectTransform));
            cajaConfirmacion.transform.SetParent(tarjeta, false);
            RectTransform rectConf = cajaConfirmacion.transform as RectTransform;
            rectConf.anchorMin = new Vector2(0f, 1f);
            rectConf.anchorMax = new Vector2(0f, 1f);
            rectConf.pivot = new Vector2(0f, 1f);
            rectConf.anchoredPosition = new Vector2(92f, -522f);
            rectConf.sizeDelta = new Vector2(736f, 108f);

            EstiloInterfazJuego.CrearTexto(rectConf, "PreguntaSalir", "¿Seguro que deseas salir del juego?",
                new Vector2(0f, 0f), new Vector2(736f, 36f), 23f, EstiloInterfazJuego.TintaOscura,
                TextAlignmentOptions.Center, fuente);

            EstiloInterfazJuego.CrearBotonPildora(
                rectConf, "CancelarSalir", "CANCELAR", new Vector2(96f, -40f), new Vector2(250f, 64f),
                EstiloInterfazJuego.VarianteBoton.Verde, fuente, 22f).onClick.AddListener(() => cajaConfirmacion.SetActive(false));

            EstiloInterfazJuego.CrearBotonPildora(
                rectConf, "ConfirmarSalir", "SÍ, SALIR", new Vector2(390f, -40f), new Vector2(250f, 64f),
                EstiloInterfazJuego.VarianteBoton.Rojo, fuente, 22f).onClick.AddListener(SalirDelJuego);
            cajaConfirmacion.SetActive(false);

            // Botones principales de acción (Guardar / Salir)
            Button cerrar = EstiloInterfazJuego.CrearBotonPildora(
                tarjeta, "CerrarConfiguracion", "GUARDAR Y CERRAR", new Vector2(92f, -420f), new Vector2(354f, 82f),
                EstiloInterfazJuego.VarianteBoton.Verde, fuente, 24f);
            cerrar.onClick.AddListener(() =>
            {
                PlayerPrefs.Save();
                if (panelGo != null) panelGo.SetActive(false);
                alCerrar?.Invoke();
            });

            Button salir = EstiloInterfazJuego.CrearBotonPildora(
                tarjeta, "SalirDelJuego", "SALIR DEL JUEGO", new Vector2(474f, -420f), new Vector2(336f, 82f),
                EstiloInterfazJuego.VarianteBoton.Rojo, fuente, 24f);
            salir.onClick.AddListener(() => cajaConfirmacion.SetActive(!cajaConfirmacion.activeSelf));

            panelGo.SetActive(false);
            return panelGo;
        }

        public static void AplicarPreferencias(AudioSource fuenteAudio)
        {
            if (fuenteAudio != null) fuenteAudio.volume = VolumenLectura;
            AplicarMovimientoReducido(MovimientoReducidoActivo);
        }

        public static void AplicarMovimientoReducido(bool reducir)
        {
            AnimacionPersonajePNG[] animaciones = UnityEngine.Object.FindObjectsByType<AnimacionPersonajePNG>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (AnimacionPersonajePNG animacion in animaciones)
            {
                if (animacion != null) animacion.EstablecerReducirMovimiento(reducir);
            }
        }

        public static void SalirDelJuego()
        {
            ControladorAudioReto.DetenerVozGlobal();
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>
        /// Agrega el botón circular ilustrado de Salir en la esquina superior derecha
        /// alineado con Regresar, Avanzar, Inicio y Configuración.
        /// </summary>
        public static void AgregarBotonSalirEnCabecera(
            RectTransform raizCanvas,
            Button botonRegresar,
            Button botonAvanzar,
            Button botonInicio,
            Button botonConfiguracion,
            TMP_FontAsset fuente = null)
        {
            if (botonConfiguracion == null) return;
            Transform padreCabecera = botonConfiguracion.transform.parent;
            if (padreCabecera == null || padreCabecera.Find("BotonSalir") != null) return;

            MoverBotonCabecera(botonRegresar, 1406f);
            MoverBotonCabecera(botonAvanzar, 1506f);
            MoverBotonCabecera(botonInicio, 1606f);
            MoverBotonCabecera(botonConfiguracion, 1706f);

            RectTransform rectCfg = botonConfiguracion.transform as RectTransform;
            GameObject goSalir = new GameObject("BotonSalir", typeof(RectTransform), typeof(Image), typeof(Button));
            goSalir.transform.SetParent(padreCabecera, false);
            RectTransform rectSalir = goSalir.transform as RectTransform;
            rectSalir.anchorMin = rectCfg != null ? rectCfg.anchorMin : new Vector2(0f, 1f);
            rectSalir.anchorMax = rectCfg != null ? rectCfg.anchorMax : new Vector2(0f, 1f);
            rectSalir.pivot = rectCfg != null ? rectCfg.pivot : new Vector2(0f, 1f);
            rectSalir.anchoredPosition = new Vector2(1806f, rectCfg != null ? rectCfg.anchoredPosition.y : -12f);
            rectSalir.sizeDelta = rectCfg != null ? rectCfg.sizeDelta : new Vector2(84f, 84f);

            Image imgSalir = goSalir.GetComponent<Image>();
            Sprite spriteSalir = Resources.Load<Sprite>("UI/BotonSalir");
            if (spriteSalir != null)
            {
                imgSalir.sprite = spriteSalir;
                imgSalir.preserveAspect = true;
                imgSalir.color = Color.white;
            }
            else
            {
                imgSalir.color = EstiloInterfazJuego.RojoRespaldo;
            }

            Button botonSalir = goSalir.GetComponent<Button>();
            botonSalir.targetGraphic = imgSalir;

            RectTransform contenedorModal = raizCanvas;
            if (contenedorModal == null)
            {
                Canvas canvas = botonConfiguracion.GetComponentInParent<Canvas>();
                contenedorModal = canvas != null ? canvas.rootCanvas.transform as RectTransform : padreCabecera as RectTransform;
            }

            GameObject modalSalir = null;
            botonSalir.onClick.AddListener(() =>
            {
                ControladorAudioReto.DetenerVozGlobal();
                if (modalSalir == null)
                {
                    modalSalir = ConstruirModalConfirmarSalir(contenedorModal, fuente);
                }

                if (modalSalir != null)
                {
                    modalSalir.transform.SetAsLastSibling();
                    modalSalir.SetActive(true);
                }
            });
        }

        private static void MoverBotonCabecera(Button boton, float posX)
        {
            if (boton == null || !(boton.transform is RectTransform rect)) return;
            rect.anchoredPosition = new Vector2(posX, rect.anchoredPosition.y);
        }

        private static GameObject ConstruirModalConfirmarSalir(RectTransform raiz, TMP_FontAsset fuente)
        {
            if (raiz == null) return null;
            fuente = EstiloInterfazJuego.ResolverFuenteOficial(fuente);

            GameObject panelGo = EstiloInterfazJuego.CrearContenedorModal(
                raiz, "PanelConfirmarSalir", "TarjetaConfirmarSalir", new Vector2(780f, 410f), 60, out RectTransform tarjeta);

            TMP_Text tituloSalir = EstiloInterfazJuego.CrearTexto(tarjeta, "TituloSalir", "¿Salir del juego?", new Vector2(70f, -54f),
                new Vector2(640f, 64f), 40f, EstiloInterfazJuego.TintaOscura, TextAlignmentOptions.Center, fuente);
            tituloSalir.fontStyle = FontStyles.Bold;
            EstiloInterfazJuego.CrearTexto(tarjeta, "MensajeSalir", "Tu avance queda guardado.\n¿Seguro que deseas cerrar el juego?",
                new Vector2(70f, -134f), new Vector2(640f, 92f), 25f, EstiloInterfazJuego.TintaSuave,
                TextAlignmentOptions.Center, fuente);

            EstiloInterfazJuego.CrearBotonPildora(
                tarjeta, "SeguirJugando", "SEGUIR JUGANDO", new Vector2(68f, -262f), new Vector2(310f, 84f),
                EstiloInterfazJuego.VarianteBoton.Verde, fuente, 24f).onClick.AddListener(() => panelGo.SetActive(false));

            EstiloInterfazJuego.CrearBotonPildora(
                tarjeta, "ConfirmarSalirJuego", "SÍ, SALIR", new Vector2(402f, -262f), new Vector2(310f, 84f),
                EstiloInterfazJuego.VarianteBoton.Rojo, fuente, 24f).onClick.AddListener(SalirDelJuego);

            panelGo.SetActive(false);
            return panelGo;
        }

        private static void AjustarVolumen(float delta, AudioSource fuenteAudio, TMP_Text etiqueta)
        {
            float volumen = Mathf.Clamp01(VolumenLectura + delta);
            PlayerPrefs.SetFloat(ClaveVolumenLectura, volumen);
            PlayerPrefs.Save();
            if (fuenteAudio != null) fuenteAudio.volume = volumen;
            if (etiqueta != null) etiqueta.text = TextoVolumen();
        }

        private static string TextoMovimiento() => MovimientoReducidoActivo ? "SÍ" : "NO";

        private static string TextoVolumen() =>
            "Volumen de lectura: " + Mathf.RoundToInt(VolumenLectura * 100f) + "%";
    }
}
