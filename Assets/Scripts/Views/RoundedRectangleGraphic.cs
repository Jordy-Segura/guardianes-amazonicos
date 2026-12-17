using UnityEngine;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views
{
    [RequireComponent(typeof(CanvasRenderer))]
    [AddComponentMenu("UI/Guardianes/Rounded Rectangle Graphic")]
    public sealed class RoundedRectangleGraphic : MaskableGraphic
    {
        [SerializeField, Min(0f)] private float _radioEsquina = 24f;
        [SerializeField, Range(2, 16)] private int _segmentosPorEsquina = 8;

        public float RadioEsquina
        {
            get => _radioEsquina;
            set
            {
                _radioEsquina = Mathf.Max(0f, value);
                SetVerticesDirty();
            }
        }

        /// <summary>
        /// Crea un panel vectorial con esquinas redondeadas limpias y borde uniforme (sin
        /// deformar sprites al cambiar de tamaño ni tapar el texto con adornos laterales).
        /// </summary>
        public static RectTransform CrearPanelConBorde(
            RectTransform padre,
            string nombre,
            Vector2 posTopLeft,
            Vector2 tamano,
            Color colorRelleno,
            Color colorBorde,
            float radio = 22f,
            float grosorBorde = 5f)
        {
            GameObject extGo = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer), typeof(RoundedRectangleGraphic));
            extGo.transform.SetParent(padre, false);
            RectTransform extRt = extGo.transform as RectTransform;
            extRt.anchorMin = new Vector2(0f, 1f);
            extRt.anchorMax = new Vector2(0f, 1f);
            extRt.pivot = new Vector2(0f, 1f);
            extRt.anchoredPosition = posTopLeft;
            extRt.sizeDelta = tamano;

            RoundedRectangleGraphic gBorde = extGo.GetComponent<RoundedRectangleGraphic>();
            gBorde.color = colorBorde;
            gBorde.RadioEsquina = radio;
            gBorde.raycastTarget = false;

            GameObject intGo = new GameObject("Relleno", typeof(RectTransform), typeof(CanvasRenderer), typeof(RoundedRectangleGraphic));
            intGo.transform.SetParent(extRt, false);
            RectTransform intRt = intGo.transform as RectTransform;
            intRt.anchorMin = Vector2.zero;
            intRt.anchorMax = Vector2.one;
            intRt.offsetMin = new Vector2(grosorBorde, grosorBorde);
            intRt.offsetMax = new Vector2(-grosorBorde, -grosorBorde);

            RoundedRectangleGraphic gRelleno = intGo.GetComponent<RoundedRectangleGraphic>();
            gRelleno.color = colorRelleno;
            gRelleno.RadioEsquina = Mathf.Max(4f, radio - grosorBorde);
            gRelleno.raycastTarget = false;

            return extRt;
        }

        protected override void OnPopulateMesh(VertexHelper vertexHelper)
        {
            vertexHelper.Clear();
            Rect rectangulo = rectTransform.rect;
            float radio = Mathf.Min(_radioEsquina, Mathf.Min(rectangulo.width, rectangulo.height) * 0.5f);
            Vector2 centro = rectangulo.center;

            var verticeCentro = UIVertex.simpleVert;
            verticeCentro.color = color;
            verticeCentro.position = centro;
            vertexHelper.AddVert(verticeCentro);

            Vector2[] centrosEsquina =
            {
                new Vector2(rectangulo.xMax - radio, rectangulo.yMin + radio),
                new Vector2(rectangulo.xMax - radio, rectangulo.yMax - radio),
                new Vector2(rectangulo.xMin + radio, rectangulo.yMax - radio),
                new Vector2(rectangulo.xMin + radio, rectangulo.yMin + radio)
            };
            float[] angulosInicio = { -90f, 0f, 90f, 180f };
            int indiceAnterior = -1;

            for (int esquina = 0; esquina < centrosEsquina.Length; esquina++)
            {
                for (int segmento = 0; segmento <= _segmentosPorEsquina; segmento++)
                {
                    float angulo = (angulosInicio[esquina] + 90f * segmento / _segmentosPorEsquina) * Mathf.Deg2Rad;
                    Vector2 punto = centrosEsquina[esquina] + new Vector2(Mathf.Cos(angulo), Mathf.Sin(angulo)) * radio;
                    var vertice = UIVertex.simpleVert;
                    vertice.color = color;
                    vertice.position = punto;
                    int indiceActual = vertexHelper.currentVertCount;
                    vertexHelper.AddVert(vertice);

                    if (indiceAnterior >= 0)
                    {
                        vertexHelper.AddTriangle(0, indiceAnterior, indiceActual);
                    }

                    indiceAnterior = indiceActual;
                }
            }

            if (vertexHelper.currentVertCount > 2)
            {
                vertexHelper.AddTriangle(0, indiceAnterior, 1);
            }
        }
    }
}
