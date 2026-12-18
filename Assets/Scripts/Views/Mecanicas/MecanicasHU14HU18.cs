using System.Collections.Generic;
using GuardianesAmazonicos.Presenters;
using GuardianesAmazonicos.Views;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GuardianesAmazonicos.Views.Mecanicas
{
    /// Interacciones específicas de Dilan para las escenas 2 y 6 del Nivel 2.
    /// La mecánica conserva el presenter para que la resolución registre progreso.
    public sealed class MecanicaHU14UnirHogar : MonoBehaviour
    {
        private PresenterRetoBase _presenter;
        private RetoSeleccionView _vista;
        private Button _origen;
        private Image _linea;
        private bool _resuelto;

        private void Start()
        {
            _presenter = GetComponent<PresenterRetoBase>() ?? FindAnyObjectByType<PresenterRetoBase>();
            _vista = GetComponent<RetoSeleccionView>() ?? FindAnyObjectByType<RetoSeleccionView>();
            if (_presenter == null || _vista == null) return;
            _vista.OcultarTarjetasTradicionales(true);
            RectTransform capa = _vista.ObtenerCapaActividad();
            CrearInterfaz(capa);
        }

        private void CrearInterfaz(RectTransform capa)
        {
            CrearTexto(capa, "InstruccionMecanica", "Une el Guacamayo con su hogar: toca el Guacamayo y luego el árbol.", new Vector2(0, 310), new Vector2(850, 70), 28);
            Button ave = CrearBoton(capa, "Guacamayo", new Vector2(-280, 40), new Vector2(250, 210));
            Button arbol = CrearBoton(capa, "Árbol: su hogar", new Vector2(280, 40), new Vector2(310, 210));
            ave.onClick.AddListener(() => Seleccionar(ave));
            arbol.onClick.AddListener(() =>
            {
                if (_origen == ave) Resolver(ave, arbol);
                else MostrarAviso("Primero toca el Guacamayo.");
            });
        }

        private void Seleccionar(Button boton)
        {
            _origen = boton;
            boton.GetComponent<Image>().color = new Color(1f, .82f, .25f, 1f);
            MostrarAviso("Ahora toca el árbol donde vive.");
        }

        private void Resolver(Button origen, Button destino)
        {
            if (_resuelto) return;
            _resuelto = true;
            DibujarLinea(origen.transform as RectTransform, destino.transform as RectTransform);
            MostrarAviso("¡Muy bien! El Guacamayo vive entre las ramas de los árboles.");
            _presenter.ResolverPorMecanica(0);
        }

        private void DibujarLinea(RectTransform a, RectTransform b)
        {
            GameObject go = new GameObject("LineaGuacamayo", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(a.parent, false);
            RectTransform r = go.GetComponent<RectTransform>();
            Vector2 p1 = a.anchoredPosition, p2 = b.anchoredPosition, d = p2 - p1;
            r.anchoredPosition = (p1 + p2) / 2f; r.sizeDelta = new Vector2(d.magnitude, 10f);
            r.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            go.GetComponent<Image>().color = new Color(.18f, .75f, .25f, .95f);
            go.transform.SetAsFirstSibling();
        }

        private Button CrearBoton(RectTransform padre, string texto, Vector2 pos, Vector2 tam)
        {
            GameObject go = new GameObject(texto, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(padre, false); RectTransform r = go.GetComponent<RectTransform>();
            r.anchoredPosition = pos; r.sizeDelta = tam; go.GetComponent<Image>().color = new Color(1f, .97f, .84f, .98f);
            Button b = go.GetComponent<Button>(); b.targetGraphic = go.GetComponent<Image>();
            CrearTexto(r, "Texto", texto, Vector2.zero, tam, 25);
            return b;
        }

        private void MostrarAviso(string texto)
        {
            if (_vista != null) _vista.MostrarReaccionErrorMecanica(texto, 2.4f);
        }

        private static void CrearTexto(RectTransform padre, string nombre, string texto, Vector2 pos, Vector2 tam, float size)
        {
            GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI)); go.transform.SetParent(padre, false);
            RectTransform r = go.GetComponent<RectTransform>(); r.anchoredPosition = pos; r.sizeDelta = tam;
            TMP_Text t = go.GetComponent<TMP_Text>(); t.text = texto; t.fontSize = size; t.alignment = TextAlignmentOptions.Center; t.color = new Color(.05f,.15f,.12f);
        }
    }

    public sealed class MecanicaHU18ClasificarBasura : MonoBehaviour
    {
        private PresenterRetoBase _presenter;
        private RetoSeleccionView _vista;
        private int _correctas;
        private readonly List<Draggable> _items = new List<Draggable>();

        private void Start()
        {
            _presenter = GetComponent<PresenterRetoBase>() ?? FindAnyObjectByType<PresenterRetoBase>();
            _vista = GetComponent<RetoSeleccionView>() ?? FindAnyObjectByType<RetoSeleccionView>();
            if (_presenter == null || _vista == null) return;
            _vista.OcultarTarjetasTradicionales(true);
            RectTransform capa = _vista.ObtenerCapaActividad();
            Texto(capa, "Arrastra cada residuo al recipiente correcto.", new Vector2(0, 320), new Vector2(900, 60), 28);
            CrearDestino(capa, "Orgánico", new Vector2(-250, -220), new Color(.3f,.72f,.3f));
            CrearDestino(capa, "Reciclable", new Vector2(250, -220), new Color(.2f,.55f,.9f));
            CrearItem(capa, "Botella", new Vector2(-250, 100), 1, new Color(.55f,.8f,1));
            CrearItem(capa, "Hoja", new Vector2(0, 100), 0, new Color(.55f,.9f,.45f));
            CrearItem(capa, "Lata", new Vector2(250, 100), 1, new Color(.8f,.8f,.85f));
        }

        private void CrearDestino(RectTransform p, string txt, Vector2 pos, Color color)
        {
            GameObject go = new GameObject("Destino_"+txt, typeof(RectTransform), typeof(Image)); go.transform.SetParent(p,false);
            RectTransform r=go.GetComponent<RectTransform>(); r.anchoredPosition=pos; r.sizeDelta=new Vector2(260,130); go.GetComponent<Image>().color=color;
            Texto(r, txt, Vector2.zero, r.sizeDelta, 25);
            go.AddComponent<DropZone>().Tipo = txt == "Orgánico" ? 0 : 1;
        }

        private void CrearItem(RectTransform p, string txt, Vector2 pos, int tipo, Color color)
        {
            GameObject go=new GameObject("Residuo_"+txt,typeof(RectTransform),typeof(Image),typeof(CanvasGroup)); go.transform.SetParent(p,false);
            RectTransform r=go.GetComponent<RectTransform>(); r.anchoredPosition=pos; r.sizeDelta=new Vector2(190,110); go.GetComponent<Image>().color=color; Texto(r,txt,Vector2.zero,r.sizeDelta,24);
            Draggable d=go.AddComponent<Draggable>(); d.Tipo=tipo; d.Owner=this; _items.Add(d);
        }

        private void Soltar(Draggable item, int tipo)
        {
            if (item.Tipo != tipo) { item.ResetPosition(); _vista.MostrarReaccionErrorMecanica("Ese residuo va en otro recipiente. Intenta de nuevo.", 2.2f); return; }
            item.gameObject.SetActive(false); _correctas++;
            if (_correctas >= 3) { _vista.MostrarReaccionErrorMecanica("¡Excelente! Dejaste la selva limpia.", 2.4f); _presenter.ResolverPorMecanica(0); }
        }

        private static void Texto(RectTransform p,string txt,Vector2 pos,Vector2 tam,float size){GameObject g=new GameObject("Texto",typeof(RectTransform),typeof(TextMeshProUGUI));g.transform.SetParent(p,false);var r=g.GetComponent<RectTransform>();r.anchoredPosition=pos;r.sizeDelta=tam;var t=g.GetComponent<TMP_Text>();t.text=txt;t.fontSize=size;t.alignment=TextAlignmentOptions.Center;t.color=new Color(.05f,.15f,.12f);}

        private sealed class Draggable : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
        { public int Tipo; public MecanicaHU18ClasificarBasura Owner; private Vector2 _origin; private RectTransform _r; void Awake(){_r=transform as RectTransform;_origin=_r.anchoredPosition;} public void OnBeginDrag(PointerEventData e){} public void OnDrag(PointerEventData e){if(RectTransformUtility.ScreenPointToLocalPointInRectangle(_r.parent as RectTransform,e.position,e.pressEventCamera,out var p))_r.anchoredPosition=p;} public void OnEndDrag(PointerEventData e){var hit=e.pointerCurrentRaycast.gameObject;var z=hit?hit.GetComponent<DropZone>():null;if(z!=null)Owner.Soltar(this,z.Tipo);else ResetPosition();} public void ResetPosition(){_r.anchoredPosition=_origin;} }
        private sealed class DropZone : MonoBehaviour { public int Tipo; }
    }
}
