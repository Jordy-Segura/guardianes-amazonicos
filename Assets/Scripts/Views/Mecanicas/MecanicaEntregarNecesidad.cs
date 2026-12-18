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
    /// Tablero limpio sin hojas sobre el texto, con lectura en voz alta y lengua de señas
    /// sección por sección al seleccionar cada animal o unir cada pareja.
    /// </summary>
    public sealed class MecanicaEntregarNecesidad : MecanicaRetoBase
    {
        private sealed class NodoPareja
        {
            public int idPareja; // 0=Alimento, 1=Agua, 2=Lugar seguro, -1=Jaula
            public string etiqueta;
            public string claveAudioToque;
            public RectTransform rectTarjeta;
            public RectTransform puntoConector;
            public RoundedRectangleGraphic fondoTarjeta;
            public RoundedRectangleGraphic haloSeleccion;
            public bool conectado;
        }

        private static readonly Color[] COLORES_LINEA =
        {
            new Color(0.98f, 0.72f, 0.14f, 1f),
            new Color(0.18f, 0.76f, 0.96f, 1f),
            new Color(0.26f, 0.84f, 0.34f, 1f)
        };

        private static readonly string[] CLAVES_OK = { "s207_ok_alimento", "s207_ok_agua", "s207_ok_refugio" };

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

            RectTransform marco = Vista.ObtenerMarcoContenedor();
            RectTransform mascara = Vista.ObtenerMascaraEscena();
            RectTransform imgEscena = Vista.ObtenerMarcoEscena();
            if (marco != null) marco.gameObject.SetActive(false);
            if (mascara != null) mascara.gameObject.SetActive(false);
            if (imgEscena != null) imgEscena.gameObject.SetActive(false);

            // 1. Marcador superior limpio (sin hojas sobre el texto)
            ConstruirMarcadorParejas(new Vector2(834f, -130f), new Vector2(1002f, 54f));

            // 2. Tablero limpio con borde dorado (TarjetaRespuesta 9-sliced, sin hojas gigantes detrás)
            _tableroConexiones = CrearPanelLimpio(
                ContenedorMecanica,
                "TableroUnirParejas",
                new Vector2(834f, -192f),
                new Vector2(1002f, 708f),
                new Color(1f, 0.985f, 0.93f, 0.96f));

            // Encabezados de columnas en su propia franja superior bien visible
            CrearEncabezadoColumna(_tableroConexiones, new Vector2(44f, -20f), new Vector2(342f, 40f), "ANIMALES DE LA SELVA");
            CrearEncabezadoColumna(_tableroConexiones, new Vector2(616f, -20f), new Vector2(342f, 40f), "¿QUÉ NECESITAN?");

            GameObject lineasGo = new GameObject("CapaLineas", typeof(RectTransform));
            lineasGo.transform.SetParent(_tableroConexiones, false);
            _capaLineas = lineasGo.transform as RectTransform;
            _capaLineas.anchorMin = Vector2.zero;
            _capaLineas.anchorMax = Vector2.one;
            _capaLineas.offsetMin = Vector2.zero;
            _capaLineas.offsetMax = Vector2.zero;

            NecesidadesVitalesPresenter.RondaNecesidad[] rondas = _presenterNecesidades != null
                ? _presenterNecesidades.ObtenerRondas()
                : null;

            Sprite spMono = rondas != null && rondas.Length > 0 ? rondas[0].imagenAnimal : Configuracion.ImagenEscena;
            Sprite spTortuga = rondas != null && rondas.Length > 1 ? rondas[1].imagenAnimal : Configuracion.ImagenEscena;
            Sprite spJaguar = rondas != null && rondas.Length > 2 ? rondas[2].imagenAnimal : Configuracion.ImagenEscena;

            Sprite spAlimento = ExtraerSpriteRonda(rondas, 0);
            Sprite spAgua = ExtraerSpriteRonda(rondas, 1);
            Sprite spRefugio = ExtraerSpriteRonda(rondas, 2);
            Sprite spJaula = ExtraerSpriteDistractor(rondas);

            // 3 Animales a la izquierda con espacio cómodo debajo del encabezado
            CrearNodoAnimal(0, "Mono\n(Tiene hambre)", "s207_animal_mono", spMono, new Vector2(215f, -172f));
            CrearNodoAnimal(1, "Tortuga\n(Tiene sed)", "s207_animal_tortuga", spTortuga, new Vector2(215f, -382f));
            CrearNodoAnimal(2, "Jaguar\n(Busca hogar)", "s207_animal_jaguar", spJaguar, new Vector2(215f, -592f));

            // 4 Tarjetas a la derecha (sin regalar la respuesta en "Jaula")
            CrearNodoNecesidad(1, "Agua limpia", spAgua, new Vector2(787f, -142f));
            CrearNodoNecesidad(2, "Lugar seguro", spRefugio, new Vector2(787f, -302f));
            CrearNodoNecesidad(0, "Frutas frescas", spAlimento, new Vector2(787f, -462f));
            CrearNodoNecesidad(-1, "Jaula", spJaula, new Vector2(787f, -622f));

            // Banner inferior limpio
            _bannerTexto = CrearBannerInstruccion(
                ContenedorMecanica,
                new Vector2(834f, -912f),
                new Vector2(1002f, 64f),
                "Une con una línea cada animal con su necesidad vital (arrastra o toca izquierda y derecha)",
                claveAudioAlTocar: "s207_instruccion");

            ActualizarMarcador();
        }

        private Sprite ExtraerSpriteRonda(NecesidadesVitalesPresenter.RondaNecesidad[] rondas, int idxRonda)
        {
            if (rondas != null && idxRonda < rondas.Length && rondas[idxRonda].imagenesTarjetas != null)
            {
                int idx = rondas[idxRonda].indiceCorrecto;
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
                return rondas[0].imagenesTarjetas[2];
            }
            return Configuracion.ImagenesOpciones != null && Configuracion.ImagenesOpciones.Length > 2
                ? Configuracion.ImagenesOpciones[2]
                : null;
        }

        private void ConstruirMarcadorParejas(Vector2 posTopLeft, Vector2 tamano)
        {
            RectTransform rt = CrearPanelLimpio(ContenedorMecanica, "MarcadorParejas", posTopLeft, tamano);

            GameObject tGo = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
            tGo.transform.SetParent(rt, false);
            ConfigurarTopLeft(tGo.transform as RectTransform, new Vector2(30f, -6f), new Vector2(620f, tamano.y - 12f));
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
                ConfigurarCentroTopLeft(eGo.transform as RectTransform, new Vector2(812f + i * 56f, -tamano.y * 0.5f), new Vector2(40f, 40f));
                Image img = eGo.GetComponent<Image>();
                img.sprite = estrella;
                img.preserveAspect = true;
                img.raycastTarget = false;
                _estrellasParejas[i] = img;
            }
        }

        private void CrearEncabezadoColumna(RectTransform padre, Vector2 pos, Vector2 tam, string texto)
        {
            RectTransform rt = RoundedRectangleGraphic.CrearPanelConBorde(
                padre,
                "Franja_" + texto,
                pos,
                tam,
                new Color(0.14f, 0.54f, 0.24f, 0.96f),
                new Color(0.09f, 0.38f, 0.16f, 1f),
                radio: 14f,
                grosorBorde: 2f);

            GameObject go = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(rt, false);
            RectTransform trt = go.transform as RectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(12f, 2f);
            trt.offsetMax = new Vector2(-12f, -2f);
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.font = Fuente;
            tmp.text = texto;
            tmp.fontSize = 20f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
        }

        private void CrearNodoAnimal(int idPareja, string etiqueta, string claveAudio, Sprite sprite, Vector2 centro)
        {
            GameObject go = CrearTarjetaHorizontal(_tableroConexiones, "Animal_" + idPareja, centro, new Vector2(342f, 174f), sprite, etiqueta, true, out RoundedRectangleGraphic fondoRelleno, out RoundedRectangleGraphic halo, out RectTransform conector);
            NodoPareja nodo = new NodoPareja
            {
                idPareja = idPareja,
                etiqueta = etiqueta.Replace("\n", " "),
                claveAudioToque = claveAudio,
                rectTarjeta = go.transform as RectTransform,
                puntoConector = conector,
                fondoTarjeta = fondoRelleno,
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
            GameObject go = CrearTarjetaHorizontal(_tableroConexiones, "Necesidad_" + idPareja, centro, new Vector2(342f, 134f), sprite, etiqueta, false, out RoundedRectangleGraphic fondoRelleno, out RoundedRectangleGraphic halo, out RectTransform conector);
            NodoPareja nodo = new NodoPareja
            {
                idPareja = idPareja,
                etiqueta = etiqueta,
                rectTarjeta = go.transform as RectTransform,
                puntoConector = conector,
                fondoTarjeta = fondoRelleno,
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
            out RoundedRectangleGraphic fondoRelleno,
            out RoundedRectangleGraphic halo,
            out RectTransform puntoConector)
        {
            Vector2 posTopLeft = new Vector2(centro.x - tamano.x * 0.5f, centro.y + tamano.y * 0.5f);
            RectTransform rt = RoundedRectangleGraphic.CrearPanelConBorde(
                padre,
                nombre,
                posTopLeft,
                tamano,
                new Color(1f, 0.992f, 0.955f, 1f),
                BordeDorado,
                radio: 20f,
                grosorBorde: 5f);

            GameObject go = rt.gameObject;
            RoundedRectangleGraphic gExt = go.GetComponent<RoundedRectangleGraphic>();
            if (gExt != null) gExt.raycastTarget = true;

            Transform relTr = rt.Find("Relleno");
            fondoRelleno = relTr != null ? relTr.GetComponent<RoundedRectangleGraphic>() : gExt;

            GameObject haloGo = new GameObject("Halo", typeof(RectTransform), typeof(CanvasRenderer), typeof(RoundedRectangleGraphic));
            haloGo.transform.SetParent(rt, false);
            haloGo.transform.SetAsFirstSibling();
            RectTransform hrt = haloGo.transform as RectTransform;
            hrt.anchorMin = Vector2.zero;
            hrt.anchorMax = Vector2.one;
            hrt.offsetMin = new Vector2(-7f, -7f);
            hrt.offsetMax = new Vector2(7f, 7f);
            halo = haloGo.GetComponent<RoundedRectangleGraphic>();
            halo.color = new Color(1f, 0.85f, 0.14f, 0.85f);
            halo.RadioEsquina = 25f;
            halo.raycastTarget = false;
            haloGo.SetActive(false);

            GameObject imgGo = new GameObject("Ilustracion", typeof(RectTransform), typeof(Image));
            imgGo.transform.SetParent(rt, false);
            RectTransform irt = imgGo.transform as RectTransform;
            irt.anchorMin = new Vector2(0.06f, 0.12f);
            irt.anchorMax = new Vector2(0.52f, 0.88f);
            irt.offsetMin = Vector2.zero;
            irt.offsetMax = Vector2.zero;
            Image img = imgGo.GetComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;

            GameObject txtGo = new GameObject("Etiqueta", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(rt, false);
            RectTransform trt = txtGo.transform as RectTransform;
            trt.anchorMin = new Vector2(0.54f, 0.10f);
            trt.anchorMax = new Vector2(0.94f, 0.90f);
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
            tmp.font = Fuente;
            tmp.text = etiqueta;
            tmp.fontSize = 21f;
            tmp.fontSizeMin = 15f;
            tmp.fontSizeMax = 21f;
            tmp.enableAutoSizing = true;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = TintaOscura;
            tmp.raycastTarget = false;

            GameObject pGo = new GameObject("PuntoConector", typeof(RectTransform), typeof(Image));
            pGo.transform.SetParent(rt, false);
            puntoConector = pGo.transform as RectTransform;
            float ax = conectorDerecha ? 1f : 0f;
            puntoConector.anchorMin = new Vector2(ax, 0.5f);
            puntoConector.anchorMax = new Vector2(ax, 0.5f);
            puntoConector.pivot = new Vector2(0.5f, 0.5f);
            puntoConector.anchoredPosition = Vector2.zero;
            puntoConector.sizeDelta = new Vector2(34f, 34f);
            Image imgP = pGo.GetComponent<Image>();
            imgP.sprite = CargarProp("prop_anillo");
            imgP.color = new Color(0.96f, 0.68f, 0.08f, 1f);
            imgP.raycastTarget = false;

            return go;
        }

        private void AlTocarAnimal(NodoPareja animal)
        {
            if (_completado || animal.conectado) return;
            LimpiarSeleccionAnimal();
            _animalSeleccionado = animal;
            if (animal.haloSeleccion != null) animal.haloSeleccion.gameObject.SetActive(true);
            string msg = "Ahora toca a la derecha lo que necesita: " + animal.etiqueta;
            if (_bannerTexto != null) _bannerTexto.text = msg;
            string sufAnimal = animal.idPareja == 0 ? "animal_mono" : (animal.idPareja == 1 ? "animal_tortuga" : "animal_jaguar");
            HablarYTraducirSeccion(animal.claveAudioToque, sufAnimal, animal.etiqueta, msg);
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
                string aviso = "Primero toca un animal de la izquierda (o arrastra desde él).";
                if (_bannerTexto != null) _bannerTexto.text = aviso;
                HablarYTraducirSeccion("s207_elige_izq", null, "Guía", aviso);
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

                if (Efectos != null) Efectos.LanzarDestellos(necesidad.rectTarjeta, Vector2.zero, colorLinea, 12);

                _parejasConectadas++;
                ActualizarMarcador();

                if (_parejasConectadas >= 3)
                {
                    _completado = true;
                    string ok = "¡Excelente! Conectaste a los 3 animales con sus necesidades vitales";
                    if (_bannerTexto != null) _bannerTexto.text = ok;
                    if (Presenter != null && RetoSeleccionView.ModoSenasActivo)
                    {
                        Presenter.NotificarSeccionSenas("acierto", "Parejas (3/3)", ok);
                    }
                    StartCoroutine(FinalizarParejas());
                }
                else
                {
                    string okMsg = "¡Muy bien! " + animal.etiqueta + " -> " + necesidad.etiqueta + ". Une el siguiente animal.";
                    if (_bannerTexto != null) _bannerTexto.text = okMsg;
                    string sufOk = animal.idPareja == 0 ? "ok_alimento" : (animal.idPareja == 1 ? "ok_agua" : "ok_refugio");
                    HablarYTraducirSeccion(CLAVES_OK[animal.idPareja], sufOk, "Pareja correcta", okMsg);
                }
                return;
            }

            StartCoroutine(MostrarLineaErrorFugaz(animal, necesidad));
            string pistaError = necesidad.idPareja < 0
                ? "Una jaula encierra a los animales y NO es una necesidad vital. Busca alimento, agua limpia o un lugar seguro."
                : "¡Casi! Piensa qué necesita este animal: alimento, agua limpia o un lugar seguro.";
            if (_bannerTexto != null) _bannerTexto.text = pistaError;
            ReaccionarErrorSuave(
                pistaError,
                necesidad.idPareja < 0 ? "s207_err_jaula" : "s207_err_pareja",
                necesidad.idPareja < 0 ? "err_jaula" : "err_pareja",
                "Intenta de nuevo");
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

        private Vector2 ConvertirALocalCapa(Vector3 posMundo) =>
            _capaLineas != null ? (Vector2)_capaLineas.InverseTransformPoint(posMundo) : Vector2.zero;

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
                Efectos.LanzarDestellos(_tableroConexiones, Vector2.zero, new Color(1f, 0.90f, 0.25f, 1f), 18);
            }
            yield return new WaitForSecondsRealtime(PanelConfiguracionAccesibilidad.MovimientoReducidoActivo ? 0.2f : 0.75f);
            if (_presenterNecesidades != null) _presenterNecesidades.CompletarTodasLasNecesidades();
            else CompletarReto(Configuracion.IndiceCorrecto);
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

            public void OnPointerClick(PointerEventData e) => _alClick?.Invoke();
            public void OnBeginDrag(PointerEventData e) => _alBegin?.Invoke(e.position);
            public void OnDrag(PointerEventData e) => _alDrag?.Invoke(e.position);
            public void OnEndDrag(PointerEventData e) => _alEnd?.Invoke(e.position);
        }
    }
}
