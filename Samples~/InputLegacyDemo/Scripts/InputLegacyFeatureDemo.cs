using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using MUD.Modules.SelectionBox;
using MUD.Modules.SelectionBox.Input.Legacy;

namespace MUD.Modules.SelectionBox.Samples.InputLegacy {
    [DisallowMultipleComponent]
    public sealed class InputLegacyFeatureDemo : MonoBehaviour {
        [SerializeField] SelectionBoxDriver driver;
        [SerializeField] MonoBehaviour rendererBehaviour;
        [SerializeField] TMP_Text status;
        [SerializeField] TMP_Text log;

        ISelectionBoxRenderer _renderer;
        ISelectionBoxInputSource _input;
        readonly List<string> _events = new List<string>(32);
        SelectionBoxController _sub;

        void OnEnable(){
            _renderer = rendererBehaviour as ISelectionBoxRenderer;
            _input = new LegacySelectionBoxInputSource();
            driver.SetInputSource(_input);
            driver.SetRenderer(_renderer);
            Hook();
        }
        void OnDisable(){ Unhook(); }
        void Update(){ Hook(); UpdateUI(); }

        void Hook(){ if(driver==null) return; var c=driver.Controller; if(c==null || ReferenceEquals(c,_sub)) return; Unhook(); _sub=c; _sub.Changed+=OnChanged; _sub.Confirmed+=OnConfirmed; _sub.Cancelled+=OnCancelled; }
        void Unhook(){ if(_sub==null) return; _sub.Changed-=OnChanged; _sub.Confirmed-=OnConfirmed; _sub.Cancelled-=OnCancelled; _sub=null; }
        void Push(string name, SelectionBoxRectData r){ var rect=r.Rect; _events.Add($"{DateTime.Now:HH:mm:ss.fff} {name} {r.State} ({rect.x:0},{rect.y:0},{rect.width:0},{rect.height:0})"); if(_events.Count>20) _events.RemoveAt(0); }
        void OnChanged(SelectionBoxRectData r)=>Push("Changed",r);
        void OnConfirmed(SelectionBoxRectData r)=>Push("Confirmed",r);
        void OnCancelled(SelectionBoxRectData r)=>Push("Cancelled",r);

        void UpdateUI(){
            var snap=driver.CurrentSnapshot; var r=snap.Rect.Rect; var ctrl=driver.Controller;
            Vector3 mp=UnityEngine.Input.mousePosition;
            status.text=$"Input: {_input.GetType().Name}\nRenderer: {_renderer.GetType().Name}\nPointer: {mp.x:0},{mp.y:0} LMB:{UnityEngine.Input.GetMouseButton(0)}\nState: {snap.Rect.State} Visible:{snap.Rect.IsVisible}\nRect: {r.x:0},{r.y:0},{r.width:0},{r.height:0}\nThreshold: {ctrl.DragThresholdPixels:0}px ActivePtr:{ctrl.ActivePointerId}\n\nLMB drag: select  RMB/Esc: cancel";
            var s=""; for(int i=_events.Count-1;i>=0 && i>=_events.Count-12;i--) s+=_events[i]+"\n";
            log.text=string.IsNullOrEmpty(s)?"(no events)":s;
        }
    }
}
