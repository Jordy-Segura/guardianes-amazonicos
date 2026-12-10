using System.Collections.Generic;
using GuardianesAmazonicos.Models;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views
{
    /// <summary>
    /// Rig 2D articulado y fluido a 60 FPS que permite al mismo Guardián de la Selva
    /// realizar señas LSEC directamente en su posición original dentro de la escena,
    /// usando interpolación Catmull-Rom, suavizado amortiguado (SmoothDamp), IK natural
    /// de codos hacia abajo, respiración, movimiento de cabeza y parpadeo de ojos.
    /// </summary>
    public sealed class RigSenasGuardian : MonoBehaviour
    {
        private const string RUTA_PARTES = "LSEC/Partes/";
        private const string RUTA_ICONOS = "LSEC/Iconos/";
        private const float ASPECTO_FIGURA = 512f / 768f;

        private static readonly Vector2 HOMBRO_DER_NORM = new Vector2(0.360f, 0.604f);
        private static readonly Vector2 HOMBRO_IZQ_NORM = new Vector2(0.640f, 0.604f);
        private static readonly Vector2 CUELLO_NORM = new Vector2(0.500f, 0.651f);
        private static readonly Vector2 OJO_IZQ_NORM = new Vector2(0.418f, 0.773f);
        private static readonly Vector2 OJO_DER_NORM = new Vector2(0.582f, 0.773f);
        private static readonly Vector2 CEJA_PREGUNTA_NORM = new Vector2(0.595f, 0.840f);
        private static readonly Vector2 REPOSO_DER = new Vector2(0.24f, 0.34f);
        private static readonly Vector2 REPOSO_IZQ = new Vector2(0.76f, 0.34f);

        private const float LONGITUD_BRAZO_NORM = 0.145f;
        private const float LONGITUD_ANTEBRAZO_NORM = 0.155f;
        private const float TIEMPO_SUAVIZADO_MANO = 0.09f;
        private const float TIEMPO_SUAVIZADO_CABEZA = 0.15f;

        private RectTransform _raiz;
        private RectTransform _contenedorFigura;
        private RectTransform _cuerpoRect;
        private RectTransform _cabezaRect;
        private Image _parpadoIzq;
        private Image _parpadoDer;
        private Image _cejaPregunta;
        private float _anchoFiguraActual;
        private float _altoFiguraActual;

        private RectTransform _mangaDer;
        private RectTransform _antebrazoDer;
        private RectTransform _manoDerRect;
        private Image _manoDerImg;

        private RectTransform _mangaIzq;
        private RectTransform _antebrazoIzq;
        private RectTransform _manoIzqRect;
        private Image _manoIzqImg;

        private GameObject _etiquetaGlosa;
        private Image _iconoManoOficial;
        private TMP_Text _textoGlosa;
        private TMP_Text _textoPaso;

        private readonly Dictionary<TipoManoLSEC, Sprite> _spritesManos = new Dictionary<TipoManoLSEC, Sprite>();
        private readonly Dictionary<string, Sprite> _cacheIconos = new Dictionary<string, Sprite>();

        private Image _personajeOriginal;
        private AnimacionPersonajePNG _animacionOriginal;

        private DefinicionSenaLSEC[] _secuencia;
        private int _indiceSena;
        private float _tiempoEnSena;
        private float _tiempoGlobal;
        private bool _activo;

        private Vector2 _posDerActual = REPOSO_DER;
        private Vector2 _velDer;
        private Vector2 _posIzqActual = REPOSO_IZQ;
        private Vector2 _velIzq;
        private float _cabezaActual;
        private float _velCabeza;
        private float _rotManoDerActual;
        private float _velRotDer;
        private float _rotManoIzqActual;
        private float _velRotIzq;

        public bool Activo => _activo;

        /// <summary>Crea o recupera el rig sobre el personaje guía existente en la escena.</summary>
        public static RigSenasGuardian ObtenerOCrear(
            Image imagenPersonajeOriginal,
            AnimacionPersonajePNG animacionOriginal,
            TMP_FontAsset fuente)
        {
            if (imagenPersonajeOriginal == null) return null;

            Transform padre = imagenPersonajeOriginal.transform.parent;
            if (padre == null) return null;

            RigSenasGuardian[] existentes = padre.GetComponentsInChildren<RigSenasGuardian>(true);
            for (int i = 0; i < existentes.Length; i++)
            {
                if (existentes[i] != null && existentes[i]._personajeOriginal == imagenPersonajeOriginal)
                {
                    existentes[i].VincularPersonajeOriginal(imagenPersonajeOriginal, animacionOriginal);
                    return existentes[i];
                }
            }

            GameObject go = new GameObject("RigSenas_" + imagenPersonajeOriginal.gameObject.name, typeof(RectTransform));
            go.transform.SetParent(padre, false);
            go.transform.SetSiblingIndex(imagenPersonajeOriginal.transform.GetSiblingIndex() + 1);

            RigSenasGuardian rig = go.AddComponent<RigSenasGuardian>();
            rig.Construir(imagenPersonajeOriginal, animacionOriginal, fuente);
            return rig;
        }

        public void VincularPersonajeOriginal(Image imagenOriginal, AnimacionPersonajePNG animacionOriginal)
        {
            _personajeOriginal = imagenOriginal;
            _animacionOriginal = animacionOriginal;
            SincronizarRectConPersonaje();
        }

        public void IniciarSecuencia(string archivoVideo)
        {
            _secuencia = CatalogoSenasLSEC.ObtenerSecuenciaPorArchivo(archivoVideo);
            if (_secuencia == null || _secuencia.Length == 0) return;

            SincronizarRectConPersonaje();
            _indiceSena = 0;
            _tiempoEnSena = 0f;
            _posDerActual = REPOSO_DER;
            _posIzqActual = REPOSO_IZQ;
            _velDer = Vector2.zero;
            _velIzq = Vector2.zero;
            _cabezaActual = 0f;
            _velCabeza = 0f;
            _activo = true;

            if (_animacionOriginal != null) _animacionOriginal.Pausar();
            if (_personajeOriginal != null) _personajeOriginal.enabled = false;

            gameObject.SetActive(true);
            AplicarMetadatosSenaActual();
            ActualizarPoseInstantanea();
        }

        public void Detener()
        {
            if (!_activo && !gameObject.activeSelf) return;
            _activo = false;
            gameObject.SetActive(false);

            if (_personajeOriginal != null) _personajeOriginal.enabled = true;
            if (_animacionOriginal != null && _personajeOriginal != null && _personajeOriginal.gameObject.activeInHierarchy)
            {
                _animacionOriginal.ReproducirContinuo();
            }
        }

        private void Update()
        {
            if (!_activo || _secuencia == null || _secuencia.Length == 0) return;

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            _tiempoGlobal += dt;
            _tiempoEnSena += dt;

            DefinicionSenaLSEC actual = _secuencia[_indiceSena];
            float duracion = Mathf.Max(1.2f, actual.Duracion);
            if (_tiempoEnSena >= duracion)
            {
                _tiempoEnSena -= duracion;
                _indiceSena = (_indiceSena + 1) % _secuencia.Length;
                actual = _secuencia[_indiceSena];
                AplicarMetadatosSenaActual();
            }

            float u = Mathf.Clamp01(_tiempoEnSena / duracion);
            EvaluarCatmullRom(actual.Claves, u, out Vector2 objDer, out Vector2 objIzq, out float objCab, out float objRotDer, out float objRotIzq);

            // Respiración orgánica y suave seguimiento del torso y la cabeza
            bool movReducido = PanelConfiguracionAccesibilidad.MovimientoReducidoActivo;
            float factorOrganico = movReducido ? 0.25f : 1f;
            float respiracion = Mathf.Sin(_tiempoGlobal * 2.2f) * factorOrganico;
            objDer.y += respiracion * 0.004f;
            objIzq.y += respiracion * 0.004f;

            _posDerActual = Vector2.SmoothDamp(_posDerActual, objDer, ref _velDer, TIEMPO_SUAVIZADO_MANO, Mathf.Infinity, dt);
            _posIzqActual = Vector2.SmoothDamp(_posIzqActual, objIzq, ref _velIzq, TIEMPO_SUAVIZADO_MANO, Mathf.Infinity, dt);
            _cabezaActual = Mathf.SmoothDampAngle(_cabezaActual, objCab + respiracion * 1.1f, ref _velCabeza, TIEMPO_SUAVIZADO_CABEZA, Mathf.Infinity, dt);
            _rotManoDerActual = Mathf.SmoothDampAngle(_rotManoDerActual, objRotDer, ref _velRotDer, TIEMPO_SUAVIZADO_MANO, Mathf.Infinity, dt);
            _rotManoIzqActual = Mathf.SmoothDampAngle(_rotManoIzqActual, objRotIzq, ref _velRotIzq, TIEMPO_SUAVIZADO_MANO, Mathf.Infinity, dt);

            if (_cuerpoRect != null)
            {
                float escalaResp = 1f + respiracion * 0.008f;
                _cuerpoRect.localScale = new Vector3(1f - respiracion * 0.004f, escalaResp, 1f);
                _cuerpoRect.localEulerAngles = new Vector3(0f, 0f, _cabezaActual * 0.18f * factorOrganico);
            }

            ActualizarParpadeo();
            ActualizarPoseInstantanea(respiracion);
        }

        private void ActualizarPoseInstantanea(float respiracion = 0f)
        {
            if (_raiz == null || _contenedorFigura == null) return;
            ActualizarDimensionesFigura();

            float w = _anchoFiguraActual;
            float h = _altoFiguraActual;
            float desfaseRespY = respiracion * h * 0.004f;

            if (_cabezaRect != null)
            {
                Vector2 posCuello = NormAPuntoLocal(CUELLO_NORM, w, h);
                _cabezaRect.anchoredPosition = new Vector2(posCuello.x, posCuello.y + desfaseRespY);
                _cabezaRect.localEulerAngles = new Vector3(0f, 0f, _cabezaActual);
            }

            Vector2 hombroDer = HOMBRO_DER_NORM + new Vector2(0f, respiracion * 0.004f);
            Vector2 hombroIzq = HOMBRO_IZQ_NORM + new Vector2(0f, respiracion * 0.004f);

            ActualizarBrazo(
                hombroDer, _posDerActual, _rotManoDerActual, true,
                _mangaDer, _antebrazoDer, _manoDerRect, w, h);

            ActualizarBrazo(
                hombroIzq, _posIzqActual, _rotManoIzqActual, false,
                _mangaIzq, _antebrazoIzq, _manoIzqRect, w, h);
        }

        private void ActualizarBrazo(
            Vector2 hombroNorm,
            Vector2 manoNorm,
            float rotExtraMano,
            bool esDerechoDelPersonaje,
            RectTransform manga,
            RectTransform antebrazo,
            RectTransform manoRect,
            float ancho,
            float alto)
        {
            Vector2 hombro = NormAPuntoLocal(hombroNorm, ancho, alto);
            Vector2 mano = NormAPuntoLocal(manoNorm, ancho, alto);
            float l1 = LONGITUD_BRAZO_NORM * alto;
            float l2 = LONGITUD_ANTEBRAZO_NORM * alto;

            Vector2 codo = ResolverCodoNatural(hombro, mano, l1, l2, esDerechoDelPersonaje);

            ColocarSegmento(manga, hombro, codo, 0.18f, 0.78f);
            ColocarSegmento(antebrazo, codo, mano, 0.15f, 0.85f);

            if (manoRect != null)
            {
                manoRect.anchoredPosition = mano;
                Vector2 dir = mano - codo;
                float angBrazo = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
                while (angBrazo > 180f) angBrazo -= 360f;
                while (angBrazo < -180f) angBrazo += 360f;

                float angMano = Mathf.Clamp(angBrazo * 0.35f, -35f, 35f) + rotExtraMano;
                manoRect.localEulerAngles = new Vector3(0f, 0f, angMano);
            }
        }

        private static Vector2 ResolverCodoNatural(Vector2 hombro, Vector2 mano, float l1, float l2, bool ladoIzquierdoPantalla)
        {
            Vector2 d = mano - hombro;
            float dist = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + 4f, l1 + l2 - 1f);
            float angBase = Mathf.Atan2(d.y, d.x);
            float cosA = Mathf.Clamp((l1 * l1 + dist * dist - l2 * l2) / (2f * l1 * dist), -1f, 1f);
            float angA = Mathf.Acos(cosA);

            Vector2 c1 = hombro + new Vector2(Mathf.Cos(angBase + angA), Mathf.Sin(angBase + angA)) * l1;
            Vector2 c2 = hombro + new Vector2(Mathf.Cos(angBase - angA), Mathf.Sin(angBase - angA)) * l1;

            // En coordenadas Unity (+Y arriba), preferimos el codo MÁS ABAJO (menor Y) y hacia afuera del torso
            float p1 = -c1.y * 2.4f + (ladoIzquierdoPantalla ? (hombro.x - c1.x) : (c1.x - hombro.x)) * 0.9f;
            float p2 = -c2.y * 2.4f + (ladoIzquierdoPantalla ? (hombro.x - c2.x) : (c2.x - hombro.x)) * 0.9f;
            return p1 >= p2 ? c1 : c2;
        }

        private static void ColocarSegmento(RectTransform seg, Vector2 origen, Vector2 destino, float pivotX, float finUtil)
        {
            if (seg == null) return;
            Vector2 delta = destino - origen;
            float distancia = Mathf.Max(8f, delta.magnitude);
            float angulo = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

            seg.anchoredPosition = origen;
            seg.localEulerAngles = new Vector3(0f, 0f, angulo);
            float longitudTotal = distancia / Mathf.Max(0.2f, finUtil - pivotX);
            seg.sizeDelta = new Vector2(longitudTotal, seg.sizeDelta.y);
        }

        private static Vector2 NormAPuntoLocal(Vector2 norm, float ancho, float alto)
        {
            return new Vector2((norm.x - 0.5f) * ancho, (norm.y - 0.5f) * alto);
        }

        private void ActualizarParpadeo()
        {
            float ciclo = _tiempoGlobal % 3.2f;
            bool parpadeo = ciclo > 2.95f && ciclo < 3.12f;
            if (_parpadoIzq != null && _parpadoIzq.enabled != parpadeo) _parpadoIzq.enabled = parpadeo;
            if (_parpadoDer != null && _parpadoDer.enabled != parpadeo) _parpadoDer.enabled = parpadeo;
        }

        private void AplicarMetadatosSenaActual()
        {
            if (_secuencia == null || _indiceSena >= _secuencia.Length) return;
            DefinicionSenaLSEC sena = _secuencia[_indiceSena];

            if (_manoDerImg != null && _spritesManos.TryGetValue(sena.ManoDerecha, out Sprite spDer))
            {
                _manoDerImg.sprite = spDer;
            }
            if (_manoIzqImg != null && _spritesManos.TryGetValue(sena.ManoIzquierda, out Sprite spIzq))
            {
                _manoIzqImg.sprite = spIzq;
            }
            if (_cejaPregunta != null)
            {
                _cejaPregunta.enabled = sena.Expresion == ExpresionSena.Pregunta;
            }

            if (_textoGlosa != null) _textoGlosa.text = sena.Etiqueta;
            if (_textoPaso != null) _textoPaso.text = "LSEC  " + (_indiceSena + 1) + "/" + _secuencia.Length;

            if (_iconoManoOficial != null)
            {
                Sprite icono = ObtenerIconoOficial(sena.Clave);
                _iconoManoOficial.sprite = icono;
                _iconoManoOficial.enabled = icono != null;
            }
        }

        private Sprite ObtenerIconoOficial(string clave)
        {
            if (string.IsNullOrEmpty(clave)) return null;
            if (_cacheIconos.TryGetValue(clave, out Sprite cache)) return cache;
            Sprite cargado = Resources.Load<Sprite>(RUTA_ICONOS + clave);
            _cacheIconos[clave] = cargado;
            return cargado;
        }

        private static void EvaluarCatmullRom(
            FotogramaClaveSena[] claves,
            float u,
            out Vector2 manoDer,
            out Vector2 manoIzq,
            out float cabeza,
            out float rotDer,
            out float rotIzq)
        {
            int n = claves.Length;
            if (n == 1)
            {
                manoDer = claves[0].ManoDerecha;
                manoIzq = claves[0].ManoIzquierda;
                cabeza = claves[0].InclinacionCabeza;
                rotDer = claves[0].RotacionManoDer;
                rotIzq = claves[0].RotacionManoIzq;
                return;
            }

            int seg = 0;
            for (int i = 0; i < n - 1; i++)
            {
                if (u >= claves[i].TiempoNorm) seg = i;
            }

            int i0 = Mathf.Max(0, seg - 1);
            int i1 = seg;
            int i2 = Mathf.Min(n - 1, seg + 1);
            int i3 = Mathf.Min(n - 1, seg + 2);

            float tInicio = claves[i1].TiempoNorm;
            float tFin = Mathf.Max(tInicio + 0.001f, claves[i2].TiempoNorm);
            float t = Mathf.Clamp01((u - tInicio) / (tFin - tInicio));
            // Smoothstep suave en los extremos de cada segmento para evitar rigidez robótica
            t = t * t * (3f - 2f * t);

            manoDer = CatmullRom(claves[i0].ManoDerecha, claves[i1].ManoDerecha, claves[i2].ManoDerecha, claves[i3].ManoDerecha, t);
            manoIzq = CatmullRom(claves[i0].ManoIzquierda, claves[i1].ManoIzquierda, claves[i2].ManoIzquierda, claves[i3].ManoIzquierda, t);
            cabeza = CatmullRom(claves[i0].InclinacionCabeza, claves[i1].InclinacionCabeza, claves[i2].InclinacionCabeza, claves[i3].InclinacionCabeza, t);
            rotDer = CatmullRom(claves[i0].RotacionManoDer, claves[i1].RotacionManoDer, claves[i2].RotacionManoDer, claves[i3].RotacionManoDer, t);
            rotIzq = CatmullRom(claves[i0].RotacionManoIzq, claves[i1].RotacionManoIzq, claves[i2].RotacionManoIzq, claves[i3].RotacionManoIzq, t);
        }

        private static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (
                (2f * p1) +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        private static float CatmullRom(float p0, float p1, float p2, float p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (
                (2f * p1) +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        // ----- Construcción del rig 2D articulado -----

        private void Construir(Image imagenOriginal, AnimacionPersonajePNG animacionOriginal, TMP_FontAsset fuente)
        {
            _raiz = transform as RectTransform;
            _personajeOriginal = imagenOriginal;
            _animacionOriginal = animacionOriginal;
            SincronizarRectConPersonaje();
            CargarSpritesManos();

            // Contenedor interno con relación 512:768 (2:3) idéntica a preserveAspect de Explorador_01
            GameObject goContenedor = new GameObject("FiguraGuardian", typeof(RectTransform));
            goContenedor.transform.SetParent(_raiz, false);
            _contenedorFigura = goContenedor.transform as RectTransform;
            _contenedorFigura.anchorMin = new Vector2(0.5f, 0.5f);
            _contenedorFigura.anchorMax = new Vector2(0.5f, 0.5f);
            _contenedorFigura.pivot = new Vector2(0.5f, 0.5f);
            _contenedorFigura.anchoredPosition = Vector2.zero;

            CalcularDimensionesFigura(out float w, out float h);
            _anchoFiguraActual = w;
            _altoFiguraActual = h;
            _contenedorFigura.sizeDelta = new Vector2(w, h);

            // 1. Cuerpo base (torso + botas ancladas al suelo)
            Image imgCuerpo = CrearParteCompleta("CuerpoBase", _contenedorFigura, Resources.Load<Sprite>(RUTA_PARTES + "GuardianCuerpoBase"), w, h);
            _cuerpoRect = imgCuerpo.rectTransform;
            _cuerpoRect.pivot = new Vector2(0.5f, 0.04f);
            _cuerpoRect.anchoredPosition = new Vector2(0f, -h * 0.46f);

            // 2. Cabeza articulada (pivote exacto en el cuello)
            Image imgCabeza = CrearParteCompleta("Cabeza", _contenedorFigura, Resources.Load<Sprite>(RUTA_PARTES + "GuardianCabeza"), w, h);
            _cabezaRect = imgCabeza.rectTransform;
            _cabezaRect.pivot = CUELLO_NORM;
            _cabezaRect.anchoredPosition = NormAPuntoLocal(CUELLO_NORM, w, h);

            // Parpadeo de ojos y ceja expresiva hijos de la cabeza (anclados al centro de la cabeza)
            Sprite spParpado = Resources.Load<Sprite>(RUTA_PARTES + "ParpadoCerrado");
            _parpadoIzq = CrearOverlayFacial("ParpadoIzq", _cabezaRect, spParpado, OJO_IZQ_NORM, w, h, new Vector2(w * 0.095f, w * 0.095f));
            _parpadoDer = CrearOverlayFacial("ParpadoDer", _cabezaRect, spParpado, OJO_DER_NORM, w, h, new Vector2(w * 0.095f, w * 0.095f));
            _cejaPregunta = CrearOverlayFacial("CejaPregunta", _cabezaRect, Resources.Load<Sprite>(RUTA_PARTES + "CejaExpresion"),
                CEJA_PREGUNTA_NORM, w, h, new Vector2(w * 0.11f, w * 0.055f));

            // 3. Brazos articulados (mangas verdes + antebrazos + manos LSEC pintadas)
            Sprite spManga = Resources.Load<Sprite>(RUTA_PARTES + "MangaExplorador");
            Sprite spAntebrazo = Resources.Load<Sprite>(RUTA_PARTES + "AntebrazoExplorador");
            Sprite spManoInicial = _spritesManos.TryGetValue(TipoManoLSEC.Abierta, out Sprite m0) ? m0 : null;

            float altoManga = w * 0.165f;
            float altoAntebrazo = w * 0.118f;
            Vector2 tamMano = new Vector2(w * 0.25f, w * 0.25f);

            _mangaDer = CrearSegmento("MangaDerecha", _contenedorFigura, spManga, new Vector2(0.18f, 0.5f), new Vector2(w * 0.30f, altoManga));
            _antebrazoDer = CrearSegmento("AntebrazoDerecho", _contenedorFigura, spAntebrazo, new Vector2(0.15f, 0.5f), new Vector2(w * 0.28f, altoAntebrazo));
            _manoDerRect = CrearMano("ManoDerecha", _contenedorFigura, spManoInicial, tamMano, false, out _manoDerImg);

            _mangaIzq = CrearSegmento("MangaIzquierda", _contenedorFigura, spManga, new Vector2(0.18f, 0.5f), new Vector2(w * 0.30f, altoManga));
            _antebrazoIzq = CrearSegmento("AntebrazoIzquierdo", _contenedorFigura, spAntebrazo, new Vector2(0.15f, 0.5f), new Vector2(w * 0.28f, altoAntebrazo));
            _manoIzqRect = CrearMano("ManoIzquierda", _contenedorFigura, spManoInicial, tamMano, true, out _manoIzqImg);

            // 4. Etiqueta compacta flotante de glosa LSEC al pie del Guardián (no obstruye pregunta ni opciones)
            ConstruirEtiquetaGlosa(w, h, fuente);

            gameObject.SetActive(false);
        }

        private void CalcularDimensionesFigura(out float ancho, out float alto)
        {
            float rectW = _raiz != null && _raiz.rect.width > 10f ? _raiz.rect.width : 360f;
            float rectH = _raiz != null && _raiz.rect.height > 10f ? _raiz.rect.height : 540f;

            if (rectW / rectH > ASPECTO_FIGURA)
            {
                alto = rectH;
                ancho = rectH * ASPECTO_FIGURA;
            }
            else
            {
                ancho = rectW;
                alto = rectW / ASPECTO_FIGURA;
            }
        }

        private void ActualizarDimensionesFigura()
        {
            CalcularDimensionesFigura(out float w, out float h);
            if (Mathf.Abs(w - _anchoFiguraActual) < 0.5f && Mathf.Abs(h - _altoFiguraActual) < 0.5f) return;

            _anchoFiguraActual = w;
            _altoFiguraActual = h;
            if (_contenedorFigura != null) _contenedorFigura.sizeDelta = new Vector2(w, h);

            if (_cuerpoRect != null)
            {
                _cuerpoRect.sizeDelta = new Vector2(w, h);
                _cuerpoRect.anchoredPosition = new Vector2(0f, -h * 0.46f);
            }

            if (_cabezaRect != null)
            {
                _cabezaRect.sizeDelta = new Vector2(w, h);
                _cabezaRect.anchoredPosition = NormAPuntoLocal(CUELLO_NORM, w, h);
            }

            ActualizarOverlayFacial(_parpadoIzq, OJO_IZQ_NORM, w, h, new Vector2(w * 0.095f, w * 0.095f));
            ActualizarOverlayFacial(_parpadoDer, OJO_DER_NORM, w, h, new Vector2(w * 0.095f, w * 0.095f));
            ActualizarOverlayFacial(_cejaPregunta, CEJA_PREGUNTA_NORM, w, h, new Vector2(w * 0.11f, w * 0.055f));

            float altoManga = w * 0.165f;
            float altoAntebrazo = w * 0.118f;
            Vector2 tamMano = new Vector2(w * 0.25f, w * 0.25f);

            if (_mangaDer != null) _mangaDer.sizeDelta = new Vector2(_mangaDer.sizeDelta.x, altoManga);
            if (_mangaIzq != null) _mangaIzq.sizeDelta = new Vector2(_mangaIzq.sizeDelta.x, altoManga);
            if (_antebrazoDer != null) _antebrazoDer.sizeDelta = new Vector2(_antebrazoDer.sizeDelta.x, altoAntebrazo);
            if (_antebrazoIzq != null) _antebrazoIzq.sizeDelta = new Vector2(_antebrazoIzq.sizeDelta.x, altoAntebrazo);
            if (_manoDerRect != null) _manoDerRect.sizeDelta = tamMano;
            if (_manoIzqRect != null) _manoIzqRect.sizeDelta = tamMano;
        }

        private static void ActualizarOverlayFacial(Image img, Vector2 normEnFigura, float w, float h, Vector2 tam)
        {
            if (img == null) return;
            RectTransform r = img.rectTransform;
            r.anchoredPosition = NormAPuntoLocal(normEnFigura, w, h);
            r.sizeDelta = tam;
        }

        private void ConstruirEtiquetaGlosa(float w, float h, TMP_FontAsset fuente)
        {
            GameObject caja = new GameObject("EtiquetaGlosaLSEC", typeof(RectTransform), typeof(Image));
            caja.transform.SetParent(_raiz, false);
            RectTransform rectCaja = caja.transform as RectTransform;
            rectCaja.anchorMin = new Vector2(0.5f, 0f);
            rectCaja.anchorMax = new Vector2(0.5f, 0f);
            rectCaja.pivot = new Vector2(0.5f, 0f);
            rectCaja.anchoredPosition = new Vector2(20f, 8f);
            rectCaja.sizeDelta = new Vector2(Mathf.Max(310f, w * 0.92f), 74f);

            Image fondo = caja.GetComponent<Image>();
            fondo.color = new Color32(0x16, 0x4A, 0x36, 0xEB);
            fondo.raycastTarget = false;

            Outline borde = caja.AddComponent<Outline>();
            borde.effectColor = new Color32(0xF4, 0xC6, 0x3E, 0xFF);
            borde.effectDistance = new Vector2(3f, -3f);

            // Ícono oficial de configuración manual CONADIS
            GameObject goIcono = new GameObject("IconoManoLSEC", typeof(RectTransform), typeof(Image));
            goIcono.transform.SetParent(rectCaja, false);
            RectTransform rectIcono = goIcono.transform as RectTransform;
            rectIcono.anchorMin = new Vector2(0f, 0.5f);
            rectIcono.anchorMax = new Vector2(0f, 0.5f);
            rectIcono.pivot = new Vector2(0f, 0.5f);
            rectIcono.anchoredPosition = new Vector2(10f, 0f);
            rectIcono.sizeDelta = new Vector2(56f, 54f);
            _iconoManoOficial = goIcono.GetComponent<Image>();
            _iconoManoOficial.preserveAspect = true;
            _iconoManoOficial.raycastTarget = false;

            // Texto paso (ej. "LSEC 1/4")
            _textoPaso = CrearTextoGlosa("TextoPasoLSEC", rectCaja, new Vector2(76f, 16f), new Vector2(220f, 22f),
                16f, new Color32(0xFF, 0xD4, 0x3B, 0xFF), fuente);

            // Texto glosa activa (ej. "OBSERVAR")
            _textoGlosa = CrearTextoGlosa("TextoGlosaLSEC", rectCaja, new Vector2(76f, -12f), new Vector2(235f, 36f),
                26f, Color.white, fuente);

            _etiquetaGlosa = caja;
        }

        private static TMP_Text CrearTextoGlosa(
            string nombre, RectTransform padre, Vector2 pos, Vector2 tam, float size, Color color, TMP_FontAsset fuente)
        {
            GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(padre, false);
            RectTransform r = go.transform as RectTransform;
            r.anchorMin = new Vector2(0f, 0.5f);
            r.anchorMax = new Vector2(0f, 0.5f);
            r.pivot = new Vector2(0f, 0.5f);
            r.anchoredPosition = pos;
            r.sizeDelta = tam;

            TMP_Text t = go.GetComponent<TextMeshProUGUI>();
            if (fuente != null) t.font = fuente;
            t.fontSize = size;
            t.fontSizeMin = 14f;
            t.fontSizeMax = size;
            t.enableAutoSizing = true;
            t.overflowMode = TextOverflowModes.Truncate;
            t.fontStyle = FontStyles.Bold;
            t.color = color;
            t.alignment = TextAlignmentOptions.MidlineLeft;
            t.raycastTarget = false;
            return t;
        }

        private void CargarSpritesManos()
        {
            _spritesManos[TipoManoLSEC.Abierta] = Resources.Load<Sprite>(RUTA_PARTES + "Mano_Abierta");
            _spritesManos[TipoManoLSEC.Indice] = Resources.Load<Sprite>(RUTA_PARTES + "Mano_Indice");
            _spritesManos[TipoManoLSEC.Pulgar] = Resources.Load<Sprite>(RUTA_PARTES + "Mano_Pulgar");
            _spritesManos[TipoManoLSEC.Garra] = Resources.Load<Sprite>(RUTA_PARTES + "Mano_Garra");
            _spritesManos[TipoManoLSEC.Pico] = Resources.Load<Sprite>(RUTA_PARTES + "Mano_Pico");
            _spritesManos[TipoManoLSEC.Caparazon] = Resources.Load<Sprite>(RUTA_PARTES + "Mano_Caparazon");
            _spritesManos[TipoManoLSEC.Relajada] = Resources.Load<Sprite>(RUTA_PARTES + "Mano_Relajada");
        }

        private void SincronizarRectConPersonaje()
        {
            if (_raiz == null || _personajeOriginal == null) return;
            RectTransform orig = _personajeOriginal.rectTransform;
            _raiz.anchorMin = orig.anchorMin;
            _raiz.anchorMax = orig.anchorMax;
            _raiz.pivot = orig.pivot;
            _raiz.anchoredPosition = orig.anchoredPosition;
            _raiz.sizeDelta = orig.sizeDelta;
            _raiz.localScale = orig.localScale;
        }

        private static Image CrearParteCompleta(string nombre, RectTransform padre, Sprite sprite, float w, float h)
        {
            GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(padre, false);
            RectTransform r = go.transform as RectTransform;
            r.anchorMin = new Vector2(0.5f, 0.5f);
            r.anchorMax = new Vector2(0.5f, 0.5f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(w, h);
            r.anchoredPosition = Vector2.zero;
            Image img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        private static Image CrearOverlayFacial(
            string nombre, RectTransform cabeza, Sprite sprite, Vector2 normEnFigura, float w, float h, Vector2 tam)
        {
            GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(cabeza, false);
            RectTransform r = go.transform as RectTransform;
            r.anchorMin = new Vector2(0.5f, 0.5f);
            r.anchorMax = new Vector2(0.5f, 0.5f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = NormAPuntoLocal(normEnFigura, w, h);
            r.sizeDelta = tam;
            Image img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.enabled = false;
            return img;
        }

        private static RectTransform CrearSegmento(string nombre, RectTransform padre, Sprite sprite, Vector2 pivot, Vector2 tam)
        {
            GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(padre, false);
            RectTransform r = go.transform as RectTransform;
            r.anchorMin = new Vector2(0.5f, 0.5f);
            r.anchorMax = new Vector2(0.5f, 0.5f);
            r.pivot = pivot;
            r.sizeDelta = tam;
            Image img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            return r;
        }

        private static RectTransform CrearMano(
            string nombre, RectTransform padre, Sprite sprite, Vector2 tam, bool espejoX, out Image imagen)
        {
            GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(padre, false);
            RectTransform r = go.transform as RectTransform;
            r.anchorMin = new Vector2(0.5f, 0.5f);
            r.anchorMax = new Vector2(0.5f, 0.5f);
            r.pivot = new Vector2(0.5f, 0.28f);
            r.sizeDelta = tam;
            r.localScale = new Vector3(espejoX ? -1f : 1f, 1f, 1f);
            imagen = go.GetComponent<Image>();
            imagen.sprite = sprite;
            imagen.preserveAspect = true;
            imagen.raycastTarget = false;
            return r;
        }
    }
}
