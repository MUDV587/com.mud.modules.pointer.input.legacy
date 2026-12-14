using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using MUD.Modules.SelectionBox;

namespace MUD.Modules.SelectionBox.Samples.InputLegacy {
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class InputLegacyFeatureDemo : MonoBehaviour {
        static Color Bg=>InputLegacyDemoTheme.Background; static Color Panel=>InputLegacyDemoTheme.PanelBackground; static Color Panel2=>InputLegacyDemoTheme.PanelSubtle; static Color Border=>InputLegacyDemoTheme.Border; static Color TextMain=>InputLegacyDemoTheme.Text; static Color TextDim=>InputLegacyDemoTheme.TextMuted; static Color Accent=>InputLegacyDemoTheme.AccentText;

        [SerializeField] Camera targetCamera;
        SelectionBoxDriver _driver; ISelectionBoxInputSource _input; ISelectionBoxRenderer _renderer;
        readonly List<string> _events = new List<string>(32);
        SelectionBoxController _sub;
        TMP_Text _status, _log;
        GameObject _ui;

        void OnEnable(){ Ensure(); EnsureUI(); Hook(); }
        void OnDisable(){ Unhook(); }
        void Update(){ if(_driver==null) Ensure(); Hook(); UpdateUI(); }

        void Ensure(){
            if(targetCamera==null) targetCamera=GetComponent<Camera>();
            var cam=targetCamera; cam.orthographic=true; if(cam.orthographicSize<=0.01f) cam.orthographicSize=8f; cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=Bg; if(cam.transform.position==Vector3.zero) cam.transform.position=new Vector3(0,0,-10);
            if(GetComponent<SimpleInputLegacyDemoCamera>()==null) gameObject.AddComponent<SimpleInputLegacyDemoCamera>();
            if(_driver==null) _driver=GetComponent<SelectionBoxDriver>()??gameObject.AddComponent<SelectionBoxDriver>();
            var behaviours=GetComponents<MonoBehaviour>();
            foreach(var mb in behaviours){ if(_input==null && mb is ISelectionBoxInputSource s) _input=s; if(_renderer==null && mb is ISelectionBoxRenderer r) _renderer=r; }
            if(_input==null){ var t=Type.GetType("MUD.Modules.SelectionBox.Input.Legacy.LegacySelectionBoxInputSource, MUD.Modules.SelectionBox.Input.Legacy"); if(t!=null) _input = System.Activator.CreateInstance(t) as ISelectionBoxInputSource; }
            if(_renderer==null){ var t=Type.GetType("MUD.Modules.SelectionBox.Render.Shader.ShaderSelectionBoxRenderer, MUD.Modules.SelectionBox.Render.Shader"); if(t!=null) _renderer = gameObject.AddComponent(t) as ISelectionBoxRenderer; }
            if(_input!=null) _driver.SetInputSource(_input);
            if(_renderer!=null) _driver.SetRenderer(_renderer);
            _driver.ApplyStyle(SelectionBoxStyle.DefaultScreen);
        }

        void Hook(){ if(_driver==null) return; var c=_driver.Controller; if(c==null || ReferenceEquals(c,_sub)) return; Unhook(); _sub=c; _sub.Changed+=OnChanged; _sub.Confirmed+=OnConfirmed; _sub.Cancelled+=OnCancelled; }
        void Unhook(){ if(_sub==null) return; _sub.Changed-=OnChanged; _sub.Confirmed-=OnConfirmed; _sub.Cancelled-=OnCancelled; _sub=null; }
        void Push(string name, SelectionBoxRectData r){ var rect=r.Rect; _events.Add($"{DateTime.Now:HH:mm:ss.fff} {name} {r.State} ({rect.x:0},{rect.y:0},{rect.width:0},{rect.height:0})"); if(_events.Count>20) _events.RemoveAt(0); }
        void OnChanged(SelectionBoxRectData r)=>Push("Changed",r);
        void OnConfirmed(SelectionBoxRectData r)=>Push("Confirmed",r);
        void OnCancelled(SelectionBoxRectData r)=>Push("Cancelled",r);

        void UpdateUI(){
            if(_status==null) return;
            var snap=_driver!=null?_driver.CurrentSnapshot:default; var r=snap.Rect.Rect; var ctrl=_driver!=null?_driver.Controller:null;
            Vector3 mp=UnityEngine.Input.mousePosition;
            _status.text=$"Input: {(_input!=null?_input.GetType().Name:"(none)")}\nRenderer: {(_renderer!=null?_renderer.GetType().Name:"(none)")}\nPointer: {mp.x:0},{mp.y:0} LMB:{UnityEngine.Input.GetMouseButton(0)}\nState: {snap.Rect.State} Visible:{snap.Rect.IsVisible}\nRect: {r.x:0},{r.y:0},{r.width:0},{r.height:0}\nThreshold: {(ctrl!=null?ctrl.DragThresholdPixels:0):0}px ActivePtr:{(ctrl!=null?ctrl.ActivePointerId:0)}\n\nLMB drag: select  RMB/Esc: cancel";
            if(_log!=null){ var s=""; for(int i=_events.Count-1;i>=0 && i>=_events.Count-12;i--) s+=_events[i]+"\n"; _log.text=string.IsNullOrEmpty(s)?"(no events)":s; }
        }

        void EnsureUI(){
            if(FindObjectOfType<EventSystem>()==null){ var es=new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule)); if(!Application.isPlaying) es.hideFlags=HideFlags.HideAndDontSave; }
            _ui = GameObject.Find("InputLegacyDemoUI"); if(_ui!=null){ BindUI(_ui); return; }
            var canvasGO=new GameObject("InputLegacyDemoUI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            _ui=canvasGO; var canvas=canvasGO.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=100;
            var scaler=canvasGO.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1920,1080); scaler.matchWidthOrHeight=0.5f;
            var root=canvasGO.GetComponent<RectTransform>(); root.anchorMin=Vector2.zero; root.anchorMax=Vector2.one; root.offsetMin=Vector2.zero; root.offsetMax=Vector2.zero;
            var panel=new GameObject("Panel",typeof(RectTransform),typeof(Image),typeof(Outline),typeof(VerticalLayoutGroup)); panel.transform.SetParent(root,false);
            var prt=panel.GetComponent<RectTransform>(); prt.anchorMin=new Vector2(1,0); prt.anchorMax=new Vector2(1,1); prt.pivot=new Vector2(1,1); prt.anchoredPosition=new Vector2(-16,-16); prt.sizeDelta=new Vector2(360,-32);
            panel.GetComponent<Image>().color=Panel; var ol=panel.GetComponent<Outline>(); ol.effectColor=Border; ol.effectDistance=new Vector2(1,-1); ol.useGraphicAlpha=false;
            var v=panel.GetComponent<VerticalLayoutGroup>(); v.padding=new RectOffset(14,14,14,14); v.spacing=8; v.childControlWidth=true; v.childControlHeight=true; v.childForceExpandWidth=true; v.childForceExpandHeight=false;
            MakeText(panel.transform,"Title","Input Legacy Demo",22,FontStyles.Bold,TextMain,30);
            MakeText(panel.transform,"Desc","Demonstrates Legacy Input Manager selection interaction.\nDrag to create selection box, RMB/Esc to cancel.",13,FontStyles.Normal,TextDim,54).enableWordWrapping=true;
            MakeText(panel.transform,"StatusTitle","Status",15,FontStyles.Bold,TextMain,24);
            _status=MakeText(panel.transform,"Status","",13,FontStyles.Normal,Accent,180); _status.enableWordWrapping=true;
            MakeText(panel.transform,"LogTitle","Events",15,FontStyles.Bold,TextMain,24);
            _log=MakeText(panel.transform,"Log","(no events)",12,FontStyles.Normal,TextDim,260); _log.enableWordWrapping=true;
        }
        void BindUI(GameObject root){ _status=root.transform.Find("Panel/Status")?.GetComponent<TMP_Text>(); _log=root.transform.Find("Panel/Log")?.GetComponent<TMP_Text>(); }
        TMP_Text MakeText(Transform parent,string name,string text,int size,FontStyles style,Color color,float h){ var go=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI),typeof(LayoutElement)); go.transform.SetParent(parent,false); var t=go.GetComponent<TextMeshProUGUI>(); t.text=text; t.fontSize=size; t.fontStyle=style; t.color=color; t.alignment=TextAlignmentOptions.TopLeft; t.raycastTarget=false; go.GetComponent<LayoutElement>().preferredHeight=h; return t; }
    }
}

