using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views.Mecanicas
{
    /// <summary>
    /// Aporta vida sutil al entorno amazónico (luciérnagas/motas solares flotando suavemente)
    /// y ráfagas de estrellas/destellos al completar una acción. Respeta automáticamente
    /// la preferencia de accesibilidad «Movimiento reducido».
    /// </summary>
    public sealed class EfectosAmbienteSelva : MonoBehaviour
    {
        private const string RUTA_DESTELLO = "Mecanicas/prop_destello";
        private const string RUTA_ESTRELLA = "Mecanicas/prop_estrella";

        private struct MotaAmbiente
        {
            public RectTransform rect;
            public Image imagen;
            public Vector2 origen;
            public float fase;
            public float velocidad;
            public float amplitudX;
            public float amplitudY;
            public float alphaBase;
        }

        private readonly List<MotaAmbiente> _motas = new List<MotaAmbiente>();
        private RectTransform _capaMotas;
        private static Sprite _spriteDestello;
        private static Sprite _spriteEstrella;

        public static EfectosAmbienteSelva Adjuntar(RectTransform contenedorFondo, int cantidadMotas = 12)
        {
            if (contenedorFondo == null) return null;
            EfectosAmbienteSelva existente = contenedorFondo.GetComponentInChildren<EfectosAmbienteSelva>(true);
            if (existente != null) return existente;

            GameObject go = new GameObject("EfectosAmbienteSelva", typeof(RectTransform), typeof(EfectosAmbienteSelva));
            go.transform.SetParent(contenedorFondo, false);
            // Colocar justo encima del fondo pero detrás de personajes y botones
            go.transform.SetSiblingIndex(Mathf.Min(1, contenedorFondo.childCount - 1));

            RectTransform rt = go.transform as RectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            EfectosAmbienteSelva fx = go.GetComponent<EfectosAmbienteSelva>();
            fx.Inicializar(rt, cantidadMotas);
            return fx;
        }

        private void Inicializar(RectTransform capa, int cantidad)
        {
            _capaMotas = capa;
            Sprite destello = ObtenerSpriteDestello();

            for (int i = 0; i < cantidad; i++)
            {
                GameObject go = new GameObject("MotaSelva_" + i, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(_capaMotas, false);
                RectTransform rt = go.transform as RectTransform;
                float x = Random.Range(0.06f, 0.94f);
                float y = Random.Range(0.14f, 0.84f);
                rt.anchorMin = new Vector2(x, y);
                rt.anchorMax = new Vector2(x, y);
                rt.anchoredPosition = Vector2.zero;
                float tam = Random.Range(18f, 44f);
                rt.sizeDelta = new Vector2(tam, tam);

                Image img = go.GetComponent<Image>();
                img.sprite = destello;
                img.raycastTarget = false;
                Color tono = i % 3 == 0
                    ? new Color(1f, 0.96f, 0.62f, 0.42f)
                    : new Color(0.84f, 1f, 0.72f, 0.34f);
                img.color = tono;

                _motas.Add(new MotaAmbiente
                {
                    rect = rt,
                    imagen = img,
                    origen = Vector2.zero,
                    fase = Random.Range(0f, Mathf.PI * 2f),
                    velocidad = Random.Range(0.45f, 1.05f),
                    amplitudX = Random.Range(14f, 34f),
                    amplitudY = Random.Range(12f, 28f),
                    alphaBase = tono.a
                });
            }
        }

        private void Update()
        {
            if (_motas.Count == 0) return;

            bool reducido = PanelConfiguracionAccesibilidad.MovimientoReducidoActivo;
            if (_capaMotas != null && _capaMotas.gameObject.activeSelf == reducido)
            {
                // En modo movimiento reducido, dejar las motas muy tenues y estáticas
                for (int i = 0; i < _motas.Count; i++)
                {
                    MotaAmbiente m = _motas[i];
                    if (m.imagen == null) continue;
                    Color c = m.imagen.color;
                    c.a = reducido ? 0.12f : m.alphaBase;
                    m.imagen.color = c;
                }
            }

            if (reducido) return;

            float t = Time.unscaledTime;
            for (int i = 0; i < _motas.Count; i++)
            {
                MotaAmbiente m = _motas[i];
                if (m.rect == null || m.imagen == null) continue;

                float p = t * m.velocidad + m.fase;
                m.rect.anchoredPosition = m.origen + new Vector2(
                    Mathf.Sin(p) * m.amplitudX,
                    Mathf.Cos(p * 0.8f) * m.amplitudY);

                float parpadeo = 0.55f + 0.45f * Mathf.Sin(p * 1.7f);
                Color c = m.imagen.color;
                c.a = m.alphaBase * parpadeo;
                m.imagen.color = c;
            }
        }

        /// <summary>Lanza una ráfaga alegre de estrellas y destellos en el punto indicado.</summary>
        public void LanzarDestellos(RectTransform contenedor, Vector2 posicionLocal, Color colorPrincipal, int cantidad = 12)
        {
            if (contenedor == null || !Application.isPlaying) return;
            if (PanelConfiguracionAccesibilidad.MovimientoReducidoActivo) cantidad = Mathf.Min(cantidad, 4);
            StartCoroutine(AnimarRafaga(contenedor, posicionLocal, colorPrincipal, cantidad));
        }

        private IEnumerator AnimarRafaga(RectTransform contenedor, Vector2 origen, Color colorPrincipal, int cantidad)
        {
            Sprite estrella = ObtenerSpriteEstrella();
            Sprite destello = ObtenerSpriteDestello();

            RectTransform[] particulas = new RectTransform[cantidad];
            Image[] imagenes = new Image[cantidad];
            Vector2[] velocidades = new Vector2[cantidad];
            float[] rotaciones = new float[cantidad];

            for (int i = 0; i < cantidad; i++)
            {
                GameObject go = new GameObject("DestelloAccion_" + i, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(contenedor, false);
                RectTransform rt = go.transform as RectTransform;
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = origen;
                float tam = i % 2 == 0 ? Random.Range(28f, 44f) : Random.Range(20f, 34f);
                rt.sizeDelta = new Vector2(tam, tam);

                Image img = go.GetComponent<Image>();
                img.sprite = i % 2 == 0 && estrella != null ? estrella : destello;
                img.color = i % 2 == 0 ? Color.white : colorPrincipal;
                img.raycastTarget = false;

                float ang = (Mathf.PI * 2f * i / cantidad) + Random.Range(-0.22f, 0.22f);
                float vel = Random.Range(95f, 210f);
                velocidades[i] = new Vector2(Mathf.Cos(ang) * vel, Mathf.Sin(ang) * vel + 40f);
                rotaciones[i] = Random.Range(-220f, 220f);
                particulas[i] = rt;
                imagenes[i] = img;
            }

            const float duracion = 0.72f;
            float t = 0f;
            while (t < duracion)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / duracion);
                float eased = 1f - (1f - u) * (1f - u);

                for (int i = 0; i < cantidad; i++)
                {
                    if (particulas[i] == null) continue;
                    particulas[i].anchoredPosition = origen + velocidades[i] * eased + new Vector2(0f, -60f * u * u);
                    particulas[i].localScale = Vector3.one * Mathf.Lerp(0.4f, 1.1f, Mathf.Sin(u * Mathf.PI));
                    particulas[i].localEulerAngles = new Vector3(0f, 0f, rotaciones[i] * u);

                    Color c = imagenes[i].color;
                    c.a = 1f - u;
                    imagenes[i].color = c;
                }

                yield return null;
            }

            for (int i = 0; i < cantidad; i++)
            {
                if (particulas[i] != null) Destroy(particulas[i].gameObject);
            }
        }

        public static Sprite ObtenerSpriteDestello()
        {
            if (_spriteDestello == null) _spriteDestello = Resources.Load<Sprite>(RUTA_DESTELLO);
            return _spriteDestello;
        }

        public static Sprite ObtenerSpriteEstrella()
        {
            if (_spriteEstrella == null) _spriteEstrella = Resources.Load<Sprite>(RUTA_ESTRELLA);
            return _spriteEstrella;
        }
    }
}
