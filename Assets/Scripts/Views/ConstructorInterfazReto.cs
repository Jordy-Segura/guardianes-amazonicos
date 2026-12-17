using GuardianesAmazonicos.Models;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views
{
    /// <summary>
    /// Construye dinámicamente la jerarquía de una actividad y unifica el estilo de
    /// tarjetas y tipografía conforme a la plantilla aprobada (AC-17, AC-18).
    /// </summary>
    public static class ConstructorInterfazReto
    {
        private static readonly Color TINTA = new Color32(0x24, 0x1B, 0x0E, 0xFF);
        private static readonly Color TINTA_BLANCA = Color.white;
        private static readonly Color ROJO_FALLO = new Color32(0x6B, 0x15, 0x10, 0xFF);
        private static readonly Color VERDE_PISTA = new Color32(0x16, 0x4A, 0x1E, 0xFF);
        private static readonly float[] COLUMNAS_TRES_TARJETAS = { 921f, 1193f, 1465f };

        public static void AjustarTarjetasSinTexto(
            RetoSeleccionView.TarjetaRespuestaVista[] tarjetas,
            RetoSeleccionConfiguracion configuracion = null)
        {
            if (tarjetas == null) return;
            bool cuatroTarjetas = tarjetas.Length == 4;
            bool mostrarTextoOpciones = configuracion != null && configuracion.Nivel >= 2;

            for (int i = 0; i < tarjetas.Length; i++)
            {
                RetoSeleccionView.TarjetaRespuestaVista tarjeta = tarjetas[i];
                if (tarjeta == null) continue;

                if (tarjeta.nombre != null)
                {
                    if (mostrarTextoOpciones && configuracion.Opciones != null && i < configuracion.Opciones.Length &&
                        !string.IsNullOrWhiteSpace(configuracion.Opciones[i]))
                    {
                        tarjeta.nombre.text = configuracion.Opciones[i];
                        tarjeta.nombre.gameObject.SetActive(true);
                        RectTransform rectNombre = tarjeta.nombre.rectTransform;
                        ConfigurarRectTopLeft(rectNombre, new Vector2(12f, -228f), new Vector2(232f, 68f));
                        tarjeta.nombre.fontSize = 22f;
                        tarjeta.nombre.fontSizeMin = 15f;
                        tarjeta.nombre.fontSizeMax = 22f;
                        tarjeta.nombre.enableAutoSizing = true;
                        tarjeta.nombre.textWrappingMode = TextWrappingModes.Normal;
                        tarjeta.nombre.alignment = TextAlignmentOptions.Center;
                    }
                    else if (!mostrarTextoOpciones && tarjeta.nombre.gameObject.activeSelf)
                    {
                        tarjeta.nombre.gameObject.SetActive(false);
                    }
                }

                if (!cuatroTarjetas && tarjeta.boton != null &&
                    tarjeta.boton.transform is RectTransform rectTarjeta && i < COLUMNAS_TRES_TARJETAS.Length)
                {
                    ConfigurarRectTopLeft(rectTarjeta, new Vector2(COLUMNAS_TRES_TARJETAS[i], -663f), new Vector2(256f, 307f));
                }

                if (tarjeta.ilustracion == null) continue;

                if (tarjeta.ilustracion.sprite == null && configuracion != null &&
                    configuracion.ImagenesOpciones != null && i < configuracion.ImagenesOpciones.Length &&
                    configuracion.ImagenesOpciones[i] != null)
                {
                    tarjeta.ilustracion.sprite = configuracion.ImagenesOpciones[i];
                }

                RectTransform rect = tarjeta.ilustracion.rectTransform;
                if (rect.parent != null && rect.parent.name == "RecorteIlustracionRedondeado") continue;
                Vector2 posImg = mostrarTextoOpciones ? new Vector2(28f, -18f) : new Vector2(20f, -28f);
                Vector2 tamImg = mostrarTextoOpciones ? new Vector2(200f, 204f) : new Vector2(216f, 250f);
                ConfigurarRectTopLeft(rect, posImg, tamImg);
                tarjeta.ilustracion.preserveAspect = true;
            }
        }

        public static void UnificarTipografiaYEstilo(
            RetoSeleccionView vista,
            RetoSeleccionView.ReferenciasActividad referencias,
            TMP_FontAsset fuentePreferida)
        {
            TMP_FontAsset fuente = EstiloInterfazJuego.ResolverFuenteOficial(
                fuentePreferida != null ? fuentePreferida : (referencias.textoProgreso != null ? referencias.textoProgreso.font : null));

            if (referencias.botonRegresar != null && !referencias.botonRegresar.gameObject.activeSelf)
            {
                referencias.botonRegresar.gameObject.SetActive(true);
            }

            Canvas rootCanvas = vista.GetComponentInChildren<Canvas>(true);
            if (rootCanvas == null && referencias.capaBase != null)
            {
                rootCanvas = referencias.capaBase.GetComponentInParent<Canvas>();
            }
            if (rootCanvas == null) return;

            TMP_Text[] textos = rootCanvas.GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text texto in textos)
            {
                if (texto == null) continue;
                if (fuente != null) texto.font = fuente;
                if (texto.overflowMode == TextOverflowModes.Ellipsis) texto.overflowMode = TextOverflowModes.Truncate;
                AplicarEstiloPorNombre(texto);
            }
        }

        public static void ConstruirInterfazDinamica(
            Transform contenedorPadre,
            GameObject controladorAudio,
            RetoSeleccionConfiguracion configuracion,
            RetoSeleccionView.ReferenciasActividad referencias)
        {
            RectTransform raiz = CrearCanvasRaiz(contenedorPadre);
            RectTransform capaBase = CrearCapaCompleta("CapaBase", raiz, out referencias.capaBase);
            CrearImagenCompleta("Fondo", capaBase, configuracion.Fondo);

            RectTransform capaActividad = CrearCapaCompleta("CapaActividad", capaBase, out referencias.capaActividad);
            ConstruirCabecera(capaBase, configuracion, referencias);
            Sprite spritePersonaje = ConstruirZonaActividad(capaActividad, configuracion, referencias);
            ConstruirTarjetas(capaActividad, configuracion, referencias);
            ConstruirBotonesAccion(capaActividad, referencias);
            ConstruirPanelesModales(raiz, spritePersonaje, configuracion, referencias);

            referencias.fuenteAudio = controladorAudio.GetComponent<AudioSource>();
            if (referencias.fuenteAudio == null) referencias.fuenteAudio = controladorAudio.AddComponent<AudioSource>();
            referencias.fuenteAudio.playOnAwake = false;
        }

        private static void AplicarEstiloPorNombre(TMP_Text texto)
        {
            switch (texto.gameObject.name)
            {
                case "TextoTituloNivel":
                case "TextoTitulo":
                    ConfigurarTexto(texto, 28f, 18f, TINTA);
                    if (!string.IsNullOrEmpty(texto.text))
                    {
                        texto.text = texto.text.Replace("·", "•").Replace(". Conozco la Selva", " • Conozco la selva");
                    }
                    break;
                case "TextoProgreso":
                    ConfigurarTexto(texto, 36f, 21.6f, null);
                    break;
                case "TextoPregunta":
                    ConfigurarTexto(texto, 38f, 20f, TINTA);
                    texto.textWrappingMode = TextWrappingModes.Normal;
                    break;
                case "TextoCorreccion":
                    ConfigurarTexto(texto, 34f, 19f, ROJO_FALLO);
                    texto.textWrappingMode = TextWrappingModes.Normal;
                    break;
                case "TextoFelicitacion":
                    ConfigurarTexto(texto, 46f, 22f, TINTA_BLANCA);
                    texto.textWrappingMode = TextWrappingModes.Normal;
                    break;
                case "TextoPista":
                    ConfigurarTexto(texto, 38f, 20f, VERDE_PISTA);
                    texto.textWrappingMode = TextWrappingModes.Normal;
                    break;
            }
        }

        private static void ConfigurarTexto(TMP_Text texto, float tamanoMax, float tamanoMin, Color? color)
        {
            texto.fontSize = tamanoMax;
            texto.fontSizeMin = tamanoMin;
            texto.fontSizeMax = tamanoMax;
            texto.enableAutoSizing = true;
            texto.fontStyle = FontStyles.Bold;
            if (color.HasValue) texto.color = color.Value;
        }

        private static RectTransform CrearCanvasRaiz(Transform padre)
        {
            GameObject objeto = new GameObject("CanvasActividad",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            objeto.transform.SetParent(padre, false);

            Canvas canvas = objeto.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler escalador = objeto.GetComponent<CanvasScaler>();
            escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escalador.referenceResolution = new Vector2(1920f, 1080f);
            escalador.matchWidthOrHeight = 0.5f;

            return objeto.transform as RectTransform;
        }

        private static RectTransform CrearCapaCompleta(string nombre, RectTransform padre, out CanvasGroup grupo)
        {
            GameObject objeto = new GameObject(nombre, typeof(RectTransform), typeof(CanvasGroup));
            objeto.transform.SetParent(padre, false);
            RectTransform rect = EstirarCompleto(objeto.transform as RectTransform);
            grupo = objeto.GetComponent<CanvasGroup>();
            return rect;
        }

        private static void ConstruirCabecera(
            RectTransform capaBase,
            RetoSeleccionConfiguracion c,
            RetoSeleccionView.ReferenciasActividad r)
        {
            r.botonLectura = CrearBotonTopLeft("BotonLectura", capaBase, CargarSprite("BotonLectura"), new Vector2(30f, -16f), new Vector2(132f, 114f));
            r.botonSenas = CrearBotonTopLeft("BotonSenas", capaBase, CargarSprite("BotonSenas"), new Vector2(170f, -16f), new Vector2(132f, 114f));
            r.botonAyuda = CrearBotonTopLeft("BotonAyuda", capaBase, CargarSprite("BotonAyuda"), new Vector2(310f, -16f), new Vector2(132f, 114f));

            RectTransform placaTitulo = CrearImagenTopLeft("TituloNivel", capaBase, CargarSprite("PlacaTituloNivel"), Color.white, new Vector2(592f, -12f), new Vector2(484f, 108f)).rectTransform;
            CrearTextoRelativo("TextoTituloNivel", placaTitulo, NormalizarTituloNivel(c.TituloNivel), new Vector2(66f, -22f), new Vector2(352f, 64f), 28f, TINTA, TextAlignmentOptions.Center, true, c.Fuente);

            RectTransform placaProgreso = CrearImagenTopLeft("Progreso", capaBase, CargarSprite("PlacaProgreso"), Color.white, new Vector2(1092f, -16f), new Vector2(236f, 94f)).rectTransform;
            string progreso = ControladorAudioReto.FormatearProgreso(c.NumeroEscena, c.TotalEscenas);
            r.textoProgreso = CrearTextoRelativo("TextoProgreso", placaProgreso, progreso, new Vector2(70f, -14f), new Vector2(148f, 64f), 36f, TINTA_BLANCA, TextAlignmentOptions.Center, true, c.Fuente);

            r.botonRegresar = CrearBotonTopLeft("BotonRegresar", capaBase, CargarSprite("BotonRegresar"), new Vector2(1506f, -12f), new Vector2(84f, 84f));
            r.botonAvanzar = CrearBotonTopLeft("BotonAvanzar", capaBase, CargarSprite("BotonAvanzar"), new Vector2(1606f, -12f), new Vector2(84f, 84f));
            r.botonInicio = CrearBotonTopLeft("BotonInicio", capaBase, CargarSprite("BotonInicio"), new Vector2(1706f, -12f), new Vector2(84f, 84f));
            r.botonConfiguracion = CrearBotonTopLeft("BotonConfiguracion", capaBase, CargarSprite("BotonConfiguracion"), new Vector2(1806f, -12f), new Vector2(84f, 84f));
        }

        private static Sprite ConstruirZonaActividad(
            RectTransform capaActividad,
            RetoSeleccionConfiguracion c,
            RetoSeleccionView.ReferenciasActividad r)
        {
            Sprite spritePersonaje = (c.FotogramasCelebracion != null && c.FotogramasCelebracion.Length > 0)
                ? c.FotogramasCelebracion[0]
                : (c.Personaje != null ? c.Personaje : CargarSprite("Explorador"));

            Image guia = CrearImagenTopLeft("Personaje", capaActividad, spritePersonaje, Color.white, new Vector2(147f, -428f), new Vector2(390f, 562f));
            guia.preserveAspect = true;
            guia.raycastTarget = false;
            r.personajeGuia = guia.gameObject;
            r.imagenPersonajeGuia = guia;
            r.spritePersonajeNormal = spritePersonaje;
            r.spritePersonajeIncorrecto = c.PersonajeIncorrecto != null ? c.PersonajeIncorrecto : CargarSprite("ExploradorPreocupado");
            if (r.spritePersonajeIncorrecto == null) r.spritePersonajeIncorrecto = spritePersonaje;

            RectTransform globo = CrearImagenTopLeft("GloboPregunta", capaActividad, CargarSprite("GloboPregunta"), Color.white, new Vector2(158f, -174f), new Vector2(684f, 240f)).rectTransform;
            string pregunta = string.IsNullOrWhiteSpace(c.Pregunta) ? c.Pregunta : c.Pregunta.Trim();
            CrearTextoRelativo("TextoPregunta", globo, pregunta, new Vector2(43f, -34f), new Vector2(598f, 150f), 40f, TINTA, TextAlignmentOptions.Center, true, c.Fuente);
            r.globoPregunta = globo.gameObject;

            RectTransform globoCorrec = CrearImagenTopLeft("GloboCorreccion", capaActividad, CargarSprite("GloboCorreccion"), Color.white, new Vector2(158f, -174f), new Vector2(684f, 240f)).rectTransform;
            r.textoCorreccion = CrearTextoRelativo("TextoCorreccion", globoCorrec, string.Empty, new Vector2(43f, -34f), new Vector2(598f, 150f), 36f, ROJO_FALLO, TextAlignmentOptions.Center, true, c.Fuente);
            r.globoCorreccion = globoCorrec.gameObject;
            r.globoCorreccion.SetActive(false);

            Image contenedorEscena = CrearImagenTopLeft("ContenedorEscena", capaActividad, null, new Color(1f, 0.972f, 0.91f, 1f), new Vector2(942f, -206f), new Vector2(758f, 390f));
            contenedorEscena.raycastTarget = false;
            contenedorEscena.gameObject.AddComponent<RectMask2D>();

            Sprite spEscena = c.ImagenEscena != null ? c.ImagenEscena : CargarSprite("EscenaSelvaHabitat");
            Image imgEscena = CrearImagenCompleta("Ilustracion", contenedorEscena.rectTransform, spEscena);
            imgEscena.preserveAspect = false;

            Image marco = CrearImagenTopLeft("MarcoEscena", capaActividad, CargarSprite("MarcoEscena"), Color.white, new Vector2(921f, -188f), new Vector2(800f, 425f));
            marco.raycastTarget = false;
            marco.gameObject.SetActive(c.MostrarImagenEscena);

            return spritePersonaje;
        }

        private static void ConstruirTarjetas(
            RectTransform capaActividad,
            RetoSeleccionConfiguracion c,
            RetoSeleccionView.ReferenciasActividad r)
        {
            int cantidad = Mathf.Min(4, c.Opciones != null ? c.Opciones.Length : 0);
            float[] posX = cantidad == 4 ? new[] { 1020f, 1340f, 1020f, 1340f } : COLUMNAS_TRES_TARJETAS;
            float anchoTarjeta = cantidad == 4 ? 240f : 256f;
            float escalaDecoracion = anchoTarjeta / 256f;
            r.tarjetas = new RetoSeleccionView.TarjetaRespuestaVista[cantidad];

            for (int i = 0; i < cantidad; i++)
            {
                float posY = cantidad == 4 ? (i < 2 ? -235f : -560f) : -663f;
                RetoSeleccionView.TarjetaRespuestaVista vistaTarjeta = new RetoSeleccionView.TarjetaRespuestaVista();
                RectTransform rectTarjeta = CrearImagenTopLeft("Respuesta" + (i + 1), capaActividad, CargarSprite("TarjetaRespuesta"), Color.white, new Vector2(posX[i], posY), new Vector2(anchoTarjeta, 307f)).rectTransform;
                vistaTarjeta.boton = rectTarjeta.gameObject.AddComponent<Button>();

                Sprite spriteOpcion = ObtenerSpriteOpcion(c, i);
                Image imgOpcion = CrearImagenTopLeft("Ilustracion", rectTarjeta, spriteOpcion, Color.white, new Vector2(20f, -28f), new Vector2(216f, 250f));
                imgOpcion.preserveAspect = true;
                imgOpcion.raycastTarget = false;
                vistaTarjeta.ilustracion = imgOpcion;

                vistaTarjeta.nombre = CrearTextoRelativo("Nombre", rectTarjeta, c.Opciones[i], new Vector2(15f, -216f), new Vector2(anchoTarjeta - 30f, 76f), 28f, TINTA, TextAlignmentOptions.Center, true, c.Fuente);
                vistaTarjeta.nombre.gameObject.SetActive(false);

                vistaTarjeta.brilloSeleccion = CrearDecoracionTarjeta("BrilloSeleccion", rectTarjeta, "BrilloSeleccion", new Vector2(-40.6f, 56.4f) * escalaDecoracion, new Vector2(351f, 390.4f) * escalaDecoracion);
                vistaTarjeta.bordeIncorrecto = CrearDecoracionTarjeta("BordeIncorrecto", rectTarjeta, "BordeRespuestaIncorrecta", new Vector2(-15.5f, 32.8f) * escalaDecoracion, new Vector2(288.2f, 374.1f) * escalaDecoracion);
                vistaTarjeta.bordeCorrecto = CrearDecoracionTarjeta("BordeCorrecto", rectTarjeta, "BordeRespuestaCorrecta", new Vector2(-15.5f, 32.8f) * escalaDecoracion, new Vector2(288.2f, 374.1f) * escalaDecoracion);

                r.tarjetas[i] = vistaTarjeta;
            }
        }

        private static GameObject CrearDecoracionTarjeta(string nombre, RectTransform padre, string sprite, Vector2 pos, Vector2 tam)
        {
            Image imagen = CrearImagenTopLeft(nombre, padre, CargarSprite(sprite), Color.white, pos, tam);
            imagen.raycastTarget = false;
            imagen.gameObject.SetActive(false);
            return imagen.gameObject;
        }

        private static void ConstruirBotonesAccion(RectTransform capaActividad, RetoSeleccionView.ReferenciasActividad r)
        {
            r.botonAceptar = CrearBotonTopLeft("BotonAceptar", capaActividad, CargarSprite("BotonAceptar"), new Vector2(1171f, -978f), new Vector2(300f, 72f));
            r.botonAceptar.gameObject.SetActive(false);
            r.botonIntentarloDeNuevo = CrearBotonTopLeft("BotonIntentarloDeNuevo", capaActividad, CargarSprite("BotonIntentarloDeNuevo"), new Vector2(1101f, -976f), new Vector2(440f, 72f));
            r.botonIntentarloDeNuevo.gameObject.SetActive(false);
        }

        private static void ConstruirPanelesModales(
            RectTransform raiz,
            Sprite spritePersonaje,
            RetoSeleccionConfiguracion c,
            RetoSeleccionView.ReferenciasActividad r)
        {
            // Estado correcto
            RectTransform rectCorrecto = CrearContenedorCompleto("EstadoCorrecto", raiz);
            r.estadoCorrecto = rectCorrecto.gameObject;
            RectTransform bloqueador = CrearImagenCompleta("ResplandorVerde", rectCorrecto, CargarSprite("PlantillaVerdeIluminada")).rectTransform;
            Image personajeCeleb = CrearImagenTopLeft("PersonajeCelebracion", rectCorrecto, spritePersonaje, Color.white, new Vector2(300f, -290f), new Vector2(470f, 705f));
            personajeCeleb.preserveAspect = true;
            personajeCeleb.raycastTarget = false;
            r.contenidoCelebracion = bloqueador;
            CrearImagenTopLeft("LetreroMuyBien", bloqueador, CargarSprite("LetreroMuyBien"), Color.white, new Vector2(840f, -290f), new Vector2(840f, 242f));
            r.textoFelicitacion = CrearTextoRelativo("TextoFelicitacion", bloqueador, c.Felicitacion, new Vector2(840f, -550f), new Vector2(840f, 80f), 52f, TINTA_BLANCA, TextAlignmentOptions.Center, true, c.Fuente);
            r.botonSiguiente = CrearBotonTopLeft("BotonSiguiente", bloqueador, CargarSprite("BotonSiguiente"), new Vector2(1020f, -650f), new Vector2(480f, 136f));
            r.estadoCorrecto.SetActive(false);

            // Panel de pista
            RectTransform rectPista = CrearContenedorCompleto("PanelPista", raiz);
            r.panelPista = rectPista.gameObject;
            Image fondoLuz = CrearImagenCompleta("FondoLuz", rectPista, CargarSprite("FondoAmarilloPista"));
            fondoLuz.color = new Color(1f, 1f, 1f, 0.55f);
            Image personajePista = CrearImagenTopLeft("PersonajePista", rectPista, spritePersonaje, Color.white, new Vector2(147f, -428f), new Vector2(390f, 562f));
            personajePista.preserveAspect = true;
            personajePista.raycastTarget = false;
            CrearImagenTopLeft("TarjetaPista", rectPista, CargarSprite("PanelPista"), Color.white, new Vector2(560f, -245f), new Vector2(880f, 550f));
            CrearTextoRelativo("TextoPista", rectPista, c.Pista, new Vector2(640f, -440f), new Vector2(720f, 150f), 40f, VERDE_PISTA, TextAlignmentOptions.Center, true, c.Fuente);
            r.botonVoyIntentarlo = CrearBotonTopLeft("BotonVoyIntentarlo", rectPista, CargarSprite("BotonVoyIntentarlo"), new Vector2(750f, -610f), new Vector2(500f, 125f));
            r.panelPista.SetActive(false);

            // Panel de señas
            RectTransform rectSenas = CrearContenedorCompleto("PanelSenas", raiz);
            r.panelSenas = rectSenas.gameObject;
            Image oscurecer = CrearImagenCompleta("Oscurecer", rectSenas, null);
            oscurecer.color = new Color(0.04f, 0.14f, 0.12f, 0.62f);
            RectTransform tarjetaSenas = CrearImagenTopLeft("TarjetaSenas", rectSenas, CargarSprite("PanelSenas"), Color.white, new Vector2(510f, -215f), new Vector2(900f, 650f)).rectTransform;
            r.botonCerrarSenas = CrearBotonTopLeft("BotonCerrar", tarjetaSenas, CargarSprite("BotonCerrar"), new Vector2(820f, -20f), new Vector2(64f, 64f));
            r.botonReproducirSenas = CrearBotonTopLeft("BotonReproducir", tarjetaSenas, CargarSprite("BotonReproducir"), new Vector2(400f, -540f), new Vector2(100f, 80f));
            r.textoEstadoSenas = CrearTextoRelativo("TextoEstado", tarjetaSenas, "Video en lengua de señas", new Vector2(100f, -240f), new Vector2(700f, 200f), 26f, TINTA, TextAlignmentOptions.Center, true, c.Fuente);
            r.panelSenas.SetActive(false);
        }

        private static Sprite ObtenerSpriteOpcion(RetoSeleccionConfiguracion c, int indice)
        {
            if (c.ImagenesOpciones != null && indice < c.ImagenesOpciones.Length && c.ImagenesOpciones[indice] != null)
                return c.ImagenesOpciones[indice];
            if (c.imagenes != null && indice < c.imagenes.Length && c.imagenes[indice] != null)
                return c.imagenes[indice];
            return c.Opciones != null && indice < c.Opciones.Length ? CargarSprite(c.Opciones[indice]) : null;
        }

        private static Sprite CargarSprite(string nombre)
        {
            Sprite s = Resources.Load<Sprite>("UI/Sprites/" + nombre) ?? Resources.Load<Sprite>(nombre);
            if (s != null) return s;
#if UNITY_EDITOR
            string[] rutas =
            {
                "Assets/Art/Characters/" + nombre + ".png",
                "Assets/Art/UI/Sprites/" + nombre + ".png",
                "Assets/Resources/UI/Sprites/" + nombre + ".png",
                "Assets/Art/Backgrounds/" + nombre + ".png",
                "Assets/Art/Backgrounds/Niveles/" + nombre + ".png"
            };
            foreach (string ruta in rutas)
            {
                s = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
                if (s != null) return s;
            }
#endif
            return null;
        }

        private static RectTransform CrearContenedorCompleto(string nombre, RectTransform padre)
        {
            GameObject objeto = new GameObject(nombre, typeof(RectTransform));
            objeto.transform.SetParent(padre, false);
            return EstirarCompleto(objeto.transform as RectTransform);
        }

        private static RectTransform EstirarCompleto(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static void ConfigurarRectTopLeft(RectTransform rect, Vector2 posicion, Vector2 tamano)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = posicion;
            rect.sizeDelta = tamano;
        }

        private static Image CrearImagenCompleta(string nombre, RectTransform padre, Sprite sprite)
        {
            GameObject objeto = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            objeto.transform.SetParent(padre, false);
            EstirarCompleto(objeto.transform as RectTransform);
            Image imagen = objeto.GetComponent<Image>();
            imagen.sprite = sprite;
            imagen.color = Color.white;
            imagen.raycastTarget = false;
            return imagen;
        }

        private static Image CrearImagenTopLeft(string nombre, RectTransform padre, Sprite sprite, Color color, Vector2 pos, Vector2 tam)
        {
            GameObject objeto = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            objeto.transform.SetParent(padre, false);
            ConfigurarRectTopLeft(objeto.transform as RectTransform, pos, tam);
            Image imagen = objeto.GetComponent<Image>();
            imagen.sprite = sprite;
            imagen.color = color;
            return imagen;
        }

        private static Button CrearBotonTopLeft(string nombre, RectTransform padre, Sprite sprite, Vector2 pos, Vector2 tam)
        {
            Image imagen = CrearImagenTopLeft(nombre, padre, sprite, Color.white, pos, tam);
            imagen.raycastTarget = true;
            Button boton = imagen.gameObject.AddComponent<Button>();
            boton.targetGraphic = imagen;
            return boton;
        }

        private static TMP_Text CrearTextoRelativo(
            string nombre, RectTransform padre, string contenido, Vector2 pos, Vector2 tam,
            float tamanoFuente, Color color, TextAlignmentOptions alineacion, bool negrita, TMP_FontAsset fuente)
        {
            GameObject objeto = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI));
            objeto.transform.SetParent(padre, false);
            ConfigurarRectTopLeft(objeto.transform as RectTransform, pos, tam);

            TMP_Text texto = objeto.GetComponent<TextMeshProUGUI>();
            texto.text = contenido;
            if (fuente != null) texto.font = fuente;
            texto.fontSize = tamanoFuente;
            texto.fontSizeMin = 12f;
            texto.fontSizeMax = tamanoFuente;
            texto.enableAutoSizing = true;
            texto.overflowMode = TextOverflowModes.Truncate;
            texto.color = color;
            texto.alignment = alineacion;
            texto.fontStyle = negrita ? FontStyles.Bold : FontStyles.Normal;
            texto.raycastTarget = false;
            return texto;
        }

        private static string NormalizarTituloNivel(string titulo)
        {
            if (string.IsNullOrWhiteSpace(titulo)) return "Nivel 1 • Conozco la selva";
            return titulo.Trim().Replace("·", "•").Replace(" - ", " • ").Replace(" \xB7 ", " • ");
        }
    }
}
