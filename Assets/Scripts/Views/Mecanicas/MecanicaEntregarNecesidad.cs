using System.Collections;
using System.Collections.Generic;
using GuardianesAmazonicos.Presenters;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views.Mecanicas
{
    /// <summary>
    /// Juego de «Unir Parejas con Líneas Brillantes» para Nivel 2 · Escena 7
    /// (HU-17: Relacionar necesidades vitales básicas de los animales de la selva).
    /// En un solo tablero interactivo, el estudiante conecta con líneas luminosas
    /// (arrastrando o tocando izquierda + derecha) a los 3 animales (Mono, Tortuga, Jaguar)
    /// con sus 3 necesidades vitales (Alimento, Agua limpia, Lugar seguro), evitando la trampa (Jaula).
    /// </summary>
    public sealed class MecanicaEntregarNecesidad : MecanicaRetoBase
    {
        private sealed class NodoPareja
        {
            public int idPareja; // 0=Alimento, 1=Agua, 2=Lugar seguro, -1=Trampa
            public string etiqueta;
            public RectTransform rectTarjeta;
            public RectTransform puntoConector;
            public Image fondoTarjeta;
            public Image haloSeleccion;
            public bool conectado;
        }

        private static readonly Color[] COLORES_LINEA =
        {
            new Color(0.98f, 0.72f, 0.14f, 1f),
            new Color(0.18f, 0.76f, 0.96f, 1f),
            new Color(0.26f, 0.84f, 0.34f, 1f)
        };

        private NecesidadesVitalesPresenter _presenterNecesidades;
        private RectTransform _tableroConexiones;
        private RectTransform _capaLineas;
        private readonly List<NodoPareja> _animales = new List<NodoPareja>();
        private readonly List<NodoPareja> _necesidades = new List<NodoPareja>();
        private NodoPareja _animalSeleccionado;
        private LineaConexionUI _lineaTemporal;
        private TMP_Text _textoContador;
        private TMP_Text _bannerTexto;
        private Image[] _estrellasParejas;
        private int _parejasConectadas;
        private bool _completado;

        protected override void ConstruirMecanica()
        {
            _presenterNecesidades = Presenter as NecesidadesVitalesPresenter;

            // Ocultar el marco único tradicional para dar paso al gran tablero de unir parejas
            RectTransform marco = Vista.ObtenerMarcoContenedor();
            RectTransform imgEscena = Vista.ObtenerMarcoEscena();
            if (marco != null) marco.gameObject.SetActive(false);
            if (imgEscena != null) imgEscena.gameObject.SetActive(false);

            // 1. Marcador superior de parejas conectadas (0/3)
            ConstruirMarcadorParejas(new Vector2(832f, -132f), new Vector2(1008f, 54f));

            // 2. Gran tablero de conexiones con borde dorado
            GameObject tabGo = new GameObject("TableroUnirParejas", typeof(RectTransform), typeof(Image), typeof(Outline));
            tabGo.transform.SetParent(ContenedorMecanica, false);
            _tableroConexiones = ConfigurarTopLeft(tabGo.transform as RectTransform, new Vector2(832f, -196f), new Vector2(1008f, 702f));

            Image bgTab = tabGo.GetComponent<Image>();
            bgTab.sprite = Resources.Load<Sprite>("UI/Sprites/PlacaTituloNivel");
            bgTab.type = bgTab.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            bgTab.color = new Color(0.99f, 0.975f, 0.91f, 0.95f);
            bgTab.raycastTarget = false;

            Outline outTab = tabGo.GetComponent<Outline>();
            outTab.effectColor = BordeDorado;
            outTab.effectDistance = new Vector2(4f, -4f);

            // Encabezados de columnas
            CrearEncabezadoColumna(_tableroConexiones, new Vector2(36f, -12f), new Vector2(340f, 38f), "ANIMALES DE LA SELVA");
            CrearEncabezadoColumna(_tableroConexiones, new Vector2(630f, -12f), new Vector2(340f, 38f), "¿QUÉ NECESITAN?");

            // Capa intermedia donde se dibujan las líneas brillantes
            GameObject lineasGo = new GameObject("CapaLineas", typeof(RectTransform));
            lineasGo.transform.SetParent(_tableroConexiones, false);
            _capaLineas = lineasGo.transform as RectTransform;
            _capaLineas.anchorMin = Vector2.zero;
            _capaLineas.anchorMax = Vector2.one;
            _capaLineas.offsetMin = Vector2.zero;
            _capaLineas.offsetMax = Vector2.zero;

            // Extraer sprites de las 3 rondas configuradas en NecesidadesVitalesPresenter
            NecesidadesVitalesPresenter.RondaNecesidad[] rondas = _presenterNecesidades != null
                ? _presenterNecesidades.ObtenerRondas()
                : null;

            Sprite spMono = rondas != null && rondas.Length > 0 ? rondas[0].imagenAnimal : Configuracion.ImagenEscena;
            Sprite spTortuga = rondas != null && rondas.Length > 1 ? rondas[1].imagenAnimal : Configuracion.ImagenEscena;
            Sprite spJaguar = rondas != null && rondas.Length > 2 ? rondas[2].imagenAnimal : Configuracion.ImagenEscena;

            Sprite spAlimento = ExtraerSpriteRonda(rondas, 0, true);
            Sprite spAgua = ExtraerSpriteRonda(rondas, 1, true);
            Sprite spRefugio = ExtraerSpriteRonda(rondas, 2, true);
            Sprite spJaula = ExtraerSpriteDistractor(rondas);

            // 3 Animales a la izquierda
            CrearNodoAnimal(0, "Mono\n(Hambre)", spMono, new Vector2(204f, -162f));
            CrearNodoAnimal(1, "Tortuga\n(Sed)", spTortuga, new Vector2(204f, -372f));
            CrearNodoAnimal(2, "Jaguar\n(Descanso)", spJaguar, new Vector2(204f, -582f));

            // 4 Opciones a la derecha (desordenadas + 1 trampa «Jaula»)
            CrearNodoNecesidad(1, "Agua limpia", spAgua, new Vector2(800f, -132f));
            CrearNodoNecesidad(2, "Lugar seguro", spRefugio, new Vector2(800f, -294f));
            CrearNodoNecesidad(0, "Frutas frescas", spAlimento, new Vector2(800f, -456f));
            CrearNodoNecesidad(-1, "Jaula (Trampa)", spJaula, new Vector2(800f, -618f));

            // Banner de instrucciones abajo
            _bannerTexto = CrearBannerInstruccion(
                ContenedorMecanica,
                new Vector2(832f, -912f),
                new Vector2(1008f, 64f),
                "Une con una línea cada animal con su necesidad vital (arrastra o toca izquierda y derecha)");

            ActualizarMarcador();
        }

        private Sprite ExtraerSpriteRonda(NecesidadesVitalesPresenter.RondaNecesidad[] rondas, int idxRonda, bool correcta)
        {
            if (rondas != null && idxRonda < rondas.Length && rondas[idxRonda].imagenesTarjetas != null)
            {
                int idx = correcta ? rondas[idxRonda].indiceCorrecto : 0;
                if (idx >= 0 && idx < rondas[idxRonda].imagenesTarjetas.Length)
                {
                    return rondas[idxRonda].imagenesTarjetas[idx];
                }
            }
            return Configuracion.ImagenesOpciones != null && idxRonda < Configuracion.ImagenesOpciones.Length
                ? Configuracion.ImagenesOpciones[idxRonda]
                : null;
        }

        private Sprite ExtraerSpriteDistractor(NecesidadesVitalesPresenter.RondaNecesidad[] rondas)
        {
            if (rondas != null && rondas.Length > 0 && rondas[0].imagenesTarjetas != null && rondas[0].imagenesTarjetas.Length > 2)
            {
                return rondas[0].imagenesTarjetas[2]; // Jaula
            }
            return Configuracion.ImagenesOpciones != null && Configuracion.ImagenesOpciones.Length > 2
                ? Configuracion.ImagenesOpciones[2]
                : null;
        }

        private void ConstruirMarcadorParejas(Vector2 posTopLeft, Vector2 tamano)
        {
            GameObject go = new GameObject("MarcadorParejas", typeof(RectTransform), typeof(Image), typeof(Outline));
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
            ConfigurarTopLeft(tGo.transform as RectTransform, new Vector2(28f, -4f), new Vector2(620f, tamano.y - 8f));
            _textoContador = tGo.GetComponent<TextMeshProUGUI>();
            _textoContador.font = Fuente;
            _textoContador.fontSize = 25f;
            _textoContador.fontStyle = FontStyles.Bold;
            _textoContador.alignment = TextAlignmentOptions.MidlineLeft;
            _textoContador.color = VerdeSelva;
            _textoContador.raycastTarget = false;

            Sprite estrella = EfectosAmbienteSelva.ObtenerSpriteEstrella();
            _estrellasParejas = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject eGo = new GameObject("EstrellaPareja_" + i, typeof(RectTransform), typeof(Image));
                eGo.transform.SetParent(rt, false);
                ConfigurarCentroTopLeft(eGo.transform as RectTransform, new Vector2(804f + i * 60f, -tamano.y * 0.5f), new Vector2(42f, 42f));
                Image img = eGo.GetComponent<Image>();
                img.sprite = estrella;
                img.preserveAspect = true;
                img.raycastTarget = false;
                _estrellasParejas[i] = img;
            }
        }

        private void CrearEncabezadoColumna(RectTransform padre, Vector2 pos, Vector2 tam, string texto)
        {
            GameObject go = new GameObject("Encabezado_" + texto, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(padre, false);
            ConfigurarTopLeft(go.transform as RectTransform, pos, tam);
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.font = Fuente;
            tmp.text = texto;
            tmp.fontSize = 22f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = VerdeSelva;
            tmp.raycastTarget = false;
        }

        private void CrearNodoAnimal(int idPareja, string etiqueta, Sprite sprite, Vector2 centro)
        {
            GameObject go = CrearTarjetaHorizontal(_tableroConexiones, "Animal_" + idPareja, centro, new Vector2(336f, 176f), sprite, etiqueta, true, out Image halo, out RectTransform conector);
            NodoPareja nodo = new NodoPareja
            {
                idPareja = idPareja,
                etiqueta = etiqueta.Replace("\n", " "),
                rectTarjeta = go.transform as RectTransform,
                puntoConector = conector,
                fondoTarjeta = go.GetComponent<Image>(),
                haloSeleccion = halo
            };
            _animales.Add(nodo);

            ControladorArrastreConexion ctrl = go.AddComponent<ControladorArrastreConexion>();
            ctrl.Inicializar(
                () => AlTocarAnimal(nodo),
                pos => AlIniciarLineaDesdeAnimal(nodo, pos),
                pos => AlMoverLineaTemporal(pos),
                pos => AlSoltarLineaDesdeAnimal(nodo, pos));
        }

        private void CrearNodoNecesidad(int idPareja, string etiqueta, Sprite sprite, Vector2 centro)
        {
            GameObject go = CrearTarjetaHorizontal(_tableroConexiones, "Necesidad_" + idPareja, centro, new Vector2(336f, 138f), sprite, etiqueta, false, out Image halo, out RectTransform conector);
            NodoPareja nodo = new NodoPareja
            {
                idPareja = idPareja,
                etiqueta = etiqueta,
                rectTarjeta = go.transform as RectTransform,
                puntoConector = conector,
                fondoTarjeta = go.GetComponent<Image>(),
                haloSeleccion = halo
            };
            _necesidades.Add(nodo);

            Button btn = go.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => AlTocarNecesidad(nodo));
        }

        private GameObject CrearTarjetaHorizontal(
            RectTransform padre,
            string nombre,
            Vector2 centro,
            Vector2 tamano,
            Sprite sprite,
            string etiqueta,
            bool conectorDerecha,
            out Image halo,
            out RectTransform puntoConector)
        {
            GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Image), typeof(Outline));
            go.transform.SetParent(padre, false);
            RectTransform rt = ConfigurarCentroTopLeft(go.transform as RectTransform, centro, tamano);

            Image bg = go.GetComponent<Image>();
            bg.sprite = Resources.Load<Sprite>("UI/Sprites/TarjetaRespuesta");
            bg.type = bg.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            bg.color = Color.white;
            bg.raycastTarget = true;

            Outline o = go.GetComponent<Outline>();
            o.effectColor = new Color(0.85f, 0.62f, 0.14f, 0.75f);
            o.effectDistance = new Vector2(2f, -2f);

            // Halo dorado al seleccionar
            GameObject haloGo = new GameObject("Halo", typeof(RectTransform), typeof(Image));
            haloGo.transform.SetParent(rt, false);
            RectTransform hrt = haloGo.transform as RectTransform;
            hrt.anchorMin = Vector2.zero;
            hrt.anchorMax = Vector2.one;
            hrt.offsetMin = new Vector2(-8f, -8f);
            hrt.offsetMax = new Vector2(8f, 8f);
            halo = haloGo.GetComponent<Image>();
            halo.sprite = Resources.Load<Sprite>("UI/Sprites/BrilloSeleccion");
            halo.color = new Color(1f, 0.88f, 0.22f, 0.92f);
            halo.raycastTarget = false;
            haloGo.SetActive(false);

            // Ilustración a la izquierda de la tarjeta
            GameObject imgGo = new GameObject("Ilustracion", typeof(RectTransform), typeof(Image));
            imgGo.transform.SetParent(rt, false);
            RectTransform irt = imgGo.transform as RectTransform;
            irt.anchorMin = new Vector2(0.05f, 0.10f);
            irt.anchorMax = new Vector2(0.54f, 0.90f);
            irt.offsetMin = Vector2.zero;
            irt.offsetMax = Vector2.zero;
            Image img = imgGo.GetComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;

            // Texto a la derecha
            GameObject txtGo = new GameObject("Etiqueta", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(rt, false);
            RectTransform trt = txtGo.transform as RectTransform;
            trt.anchorMin = new Vector2(0.56f, 0.08f);
            trt.anchorMax = new Vector2(0.95f, 0.92f);
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
            tmp.font = Fuente;
            tmp.text = etiqueta;
            tmp.fontSize = 22f;
            tmp.fontSizeMin = 15f;
            tmp.fontSizeMax = 22f;
            tmp.enableAutoSizing = true;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = TintaOscura;
            tmp.raycastTarget = false;

            // Punto conector circular en el borde interno
            GameObject pGo = new GameObject("PuntoConector", typeof(RectTransform), typeof(Image));
            pGo.transform.SetParent(rt, false);
            puntoConector = pGo.transform as RectTransform;
            float ax = conectorDerecha ? 1f : 0f;
            puntoConector.anchorMin = new Vector2(ax, 0.5f);
            puntoConector.anchorMax = new Vector2(ax, 0.5f);
            puntoConector.pivot = new Vector2(0.5f, 0.5f);
            puntoConector.anchoredPosition = Vector2.zero;
            puntoConector.sizeDelta = new Vector2(30f, 30f);
            Image imgP = pGo.GetComponent<Image>();
            imgP.sprite = CargarProp("prop_anillo");
            imgP.color = BordeDorado;
            imgP.raycastTarget = false;

            return go;
        }

        private void AlTocarAnimal(NodoPareja animal)
        {
            if (_completado || animal.conectado) return;
            LimpiarSeleccionAnimal();
            _animalSeleccionado = animal;
            if (animal.haloSeleccion != null) animal.haloSeleccion.gameObject.SetActive(true);
            if (_bannerTexto != null) _bannerTexto.text = "¡Ahora toca a la derecha lo que necesita el " + animal.etiqueta + "!";
        }

        private void AlIniciarLineaDesdeAnimal(NodoPareja animal, Vector2 posPantalla)
        {
            if (_completado || animal.conectado) return;
            AlTocarAnimal(animal);
            DestruirLineaTemporal();
            _lineaTemporal = LineaConexionUI.Crear(_capaLineas, "LineaTemporal", COLORES_LINEA[animal.idPareja % COLORES_LINEA.Length], 12f);
            AlMoverLineaTemporal(posPantalla);
        }

        private void AlMoverLineaTemporal(Vector2 posPantalla)
        {
            if (_lineaTemporal == null || _animalSeleccionado == null || _capaLineas == null) return;
            Vector2 inicio = ConvertirALocalCapa(_animalSeleccionado.puntoConector.position);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_capaLineas, posPantalla, null, out Vector2 fin))
            {
                _lineaTemporal.ActualizarExtremos(inicio, fin);
            }
        }

        private void AlSoltarLineaDesdeAnimal(NodoPareja animal, Vector2 posPantalla)
        {
            DestruirLineaTemporal();
            if (_completado || animal.conectado) return;

            for (int i = 0; i < _necesidades.Count; i++)
            {
                NodoPareja nec = _necesidades[i];
                if (nec.conectado || nec.rectTarjeta == null) continue;
                if (RectTransformUtility.RectangleContainsScreenPoint(nec.rectTarjeta, posPantalla, null))
                {
                    EvaluarConexion(animal, nec);
                    return;
                }
            }
        }

        private void AlTocarNecesidad(NodoPareja necesidad)
        {
            if (_completado || necesidad.conectado) return;
            if (_animalSeleccionado == null)
            {
                if (_bannerTexto != null) _bannerTexto.text = "¡Primero toca un animal de la izquierda (o arrastra desde él)!";
                return;
            }
            EvaluarConexion(_animalSeleccionado, necesidad);
        }

        private void EvaluarConexion(NodoPareja animal, NodoPareja necesidad)
        {
            LimpiarSeleccionAnimal();

            if (animal.idPareja == necesidad.idPareja)
            {
                animal.conectado = true;
                necesidad.conectado = true;

                Color colorLinea = COLORES_LINEA[animal.idPareja % COLORES_LINEA.Length];
                LineaConexionUI linea = LineaConexionUI.Crear(_capaLineas, "Conexion_" + animal.idPareja, colorLinea, 14f);
                linea.ActualizarExtremos(
                    ConvertirALocalCapa(animal.puntoConector.position),
                    ConvertirALocalCapa(necesidad.puntoConector.position));

                if (animal.fondoTarjeta != null) animal.fondoTarjeta.color = new Color(0.84f, 0.98f, 0.80f, 1f);
                if (necesidad.fondoTarjeta != null) necesidad.fondoTarjeta.color = new Color(0.84f, 0.98f, 0.80f, 1f);

                if (Efectos != null)
                {
                    Efectos.LanzarDestellos(necesidad.rectTarjeta, Vector2.zero, colorLinea, 12);
                }

                _parejasConectadas++;
                ActualizarMarcador();

                if (_parejasConectadas >= 3)
                {
                    _completado = true;
                    if (_bannerTexto != null) _bannerTexto.text = "¡Increíble! Conectaste a los 3 animales con sus necesidades vitales";
                    StartCoroutine(FinalizarParejas());
                }
                else
                {
                    if (_bannerTexto != null) _bannerTexto.text = "¡Exacto! " + animal.etiqueta + " → " + necesidad.etiqueta + ". ¡Une el siguiente animal!";
                }
                return;
            }

            // Conexión incorrecta: línea roja fugaz + explicación amable sin borrar parejas previas
            StartCoroutine(MostrarLineaErrorFugaz(animal, necesidad));
            string pistaError = necesidad.idPareja < 0
                ? "Una jaula encierra a los animales y NO es una necesidad vital. Busca alimento, agua limpia o un lugar seguro."
                : "¡Casi! Revisa qué necesita " + animal.etiqueta + " (alimento, agua o un lugar seguro).";
            if (_bannerTexto != null) _bannerTexto.text = pistaError;
            ReportarError(necesidad.idPareja < 0 ? 2 : 1, pistaError);
        }

        private IEnumerator MostrarLineaErrorFugaz(NodoPareja animal, NodoPareja necesidad)
        {
            LineaConexionUI err = LineaConexionUI.Crear(_capaLineas, "LineaError", new Color(0.92f, 0.24f, 0.20f, 0.92f), 11f);
            err.ActualizarExtremos(
                ConvertirALocalCapa(animal.puntoConector.position),
                ConvertirALocalCapa(necesidad.puntoConector.position));
            yield return new WaitForSecondsRealtime(0.45f);
            if (err != null) Destroy(err.gameObject);
        }

        private Vector2 ConvertirALocalCapa(Vector3 posMundo)
        {
            return _capaLineas != null ? (Vector2)_capaLineas.InverseTransformPoint(posMundo) : Vector2.zero;
        }

        private void ActualizarMarcador()
        {
            if (_textoContador != null) _textoContador.text = "Parejas conectadas: " + _parejasConectadas + " / 3";
            if (_estrellasParejas != null)
            {
                for (int i = 0; i < _estrellasParejas.Length; i++)
                {
                    if (_estrellasParejas[i] == null) continue;
                    bool ganada = i < _parejasConectadas;
                    _estrellasParejas[i].color = ganada ? Color.white : new Color(0.75f, 0.75f, 0.72f, 0.38f);
                    _estrellasParejas[i].transform.localScale = ganada ? Vector3.one * 1.12f : Vector3.one * 0.88f;
                }
            }
        }

        private IEnumerator FinalizarParejas()
        {
            if (Efectos != null && _tableroConexiones != null)
            {
                Efectos.LanzarDestellos(_tableroConexiones, Vector2.zero, new Color(1f, 0.90f, 0.25f, 1f), 20);
            }
            yield return new WaitForSecondsRealtime(PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.2f : 0.8f);
            if (_presenterNecesidades != null)
            {
                _presenterNecesidades.CompletarTodasLasNecesidades();
            }
            else
            {
                CompletarReto(Configuracion.IndiceCorrecto);
            }
        }

        private void LimpiarSeleccionAnimal()
        {
            if (_animalSeleccionado != null && _animalSeleccionado.haloSeleccion != null)
            {
                _animalSeleccionado.haloSeleccion.gameObject.SetActive(false);
            }
            _animalSeleccionado = null;
        }

        private void DestruirLineaTemporal()
        {
            if (_lineaTemporal != null)
            {
                Destroy(_lineaTemporal.gameObject);
                _lineaTemporal = null;
            }
        }

        private sealed class ControladorArrastreConexion : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
        {
            private System.Action _alClick;
            private System.Action<Vector2> _alBegin;
            private System.Action<Vector2> _alDrag;
            private System.Action<Vector2> _alEnd;

            public void Inicializar(System.Action alClick, System.Action<Vector2> alBegin, System.Action<Vector2> alDrag, System.Action<Vector2> alEnd)
            {
                _alClick = alClick;
                _alBegin = alBegin;
                _alDrag = alDrag;
                _alEnd = alEnd;
            }

            public void OnPointerClick(PointerEventData eventData) => _alClick?.Invoke();
            public void OnBeginDrag(PointerEventData eventData) => _alBegin?.Invoke(eventData.position);
            public void OnDrag(PointerEventData eventData) => _alDrag?.Invoke(eventData.position);
            public void OnEndDrag(PointerEventData eventData) => _alEnd?.Invoke(eventData.position);
        }
    }
}
