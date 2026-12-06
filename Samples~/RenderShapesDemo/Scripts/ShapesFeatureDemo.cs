using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using MUD.Modules.SelectionBox;

namespace MUD.Modules.SelectionBox.Samples.RenderShapes {
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class ShapesFeatureDemo : MonoBehaviour {
        static Color Bg=>ShapesDemoTheme.Background; static Color Panel=>ShapesDemoTheme.PanelBackground; static Color Panel2=>ShapesDemoTheme.PanelSubtle; static Color Border=>ShapesDemoTheme.Border; static Color TextMain=>ShapesDemoTheme.Text; static Color TextDim=>ShapesDemoTheme.TextMuted; static Color Accent=>ShapesDemoTheme.AccentText; static Color White=>Color.white;

        static readonly bool CapScreen=true; static readonly bool CapWorld=true; static readonly bool CapFill=true; static readonly bool CapDash=true; static readonly bool CapAnim=true; static readonly bool CapLayer=true;

        [SerializeField] Camera targetCamera;
        ISelectionBoxRenderer _renderer;
        GameObject _ui; RectTransform _controls; TMP_Text _stats;
        SelectionBoxSpace _space=SelectionBoxSpace.Screen;
        float _x=420,_y=240,_w=520,_h=320;
        float _strokeW=2f; float _fillA=0.12f; float _strokeA=1f; int _line=0; float _dash=8f; float _gap=4f; bool _anim=false; float _speed=24f; int _fillOrder=-1; int _outlineOrder=1; bool _fillOn=true;

        void OnEnable(){ Ensure(); EnsureUI(); BuildControls(); Apply(); }
        void Update(){ if(_renderer==null) Ensure(); Apply(); UpdateStats(); }

        void Ensure(){
            if(targetCamera==null) targetCamera=GetComponent<Camera>();
            var cam=targetCamera; cam.orthographic=true; if(cam.orthographicSize<=0.01f) cam.orthographicSize=8f; cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=Bg; if(cam.transform.position==Vector3.zero) cam.transform.position=new Vector3(0,0,-10);
            if(GetComponent<SimpleShapesDemoCamera>()==null) gameObject.AddComponent<SimpleShapesDemoCamera>();
            if(_renderer==null){
                var behaviours=GetComponents<MonoBehaviour>();
                foreach(var mb in behaviours){ if(mb is ISelectionBoxRenderer r){ _renderer=r; break; } }
            }
            if(_renderer==null){
                var t=Type.GetType("MUD.Modules.SelectionBox.Render.ShapesBackend.ShapesSelectionBoxRenderer, MUD.Modules.SelectionBox.Render.Shapes");
                if(t!=null && typeof(MonoBehaviour).IsAssignableFrom(t)) _renderer = gameObject.AddComponent(t) as ISelectionBoxRenderer;
            }
            if(_renderer is IWorldRectCapable wrc) wrc.ConfigureWorld(targetCamera,0f);
            if(!CapScreen && CapWorld) _space=SelectionBoxSpace.WorldXZ;
            if(!CapWorld && CapScreen) _space=SelectionBoxSpace.Screen;
            SetDefaultRect();
        }

        void Apply(){
            if(_renderer==null) return;
            var style = _space==SelectionBoxSpace.Screen?SelectionBoxStyle.DefaultScreen:SelectionBoxStyle.DefaultWorld;
            style.FillEnabled=CapFill && _fillOn && _fillA>0.001f;
            style.FillColor=new Color(0.27f,0.65f,0.35f,_fillA);
            style.StrokeColor=new Color(0.16f,0.49f,0.23f,_strokeA);
            style.StrokeWidth=_strokeW;
            style.StrokeSpace=_space==SelectionBoxSpace.Screen?StrokeSpace.ScreenPixels:StrokeSpace.WorldUnits;
            style.LineMode=CapDash ? (SelectionBoxLineMode)_line : SelectionBoxLineMode.Solid;
            style.DashLength=_dash; style.GapLength=_gap; style.DashAnimated=CapAnim && CapDash && _anim; style.DashSpeed=_speed; style.DashDirection=1f; style.DashTimeSource=DashTimeSource.UnscaledDeltaTime;
            var rect = new Rect(_x,_y,_w,_h);
            var snap = new SelectionBoxSnapshot{
                Rect = new SelectionBoxRectData{ Space=_space, Rect=rect, State=SelectionBoxState.Confirmed },
                Style = style,
                Layering = CapLayer ? SelectionBoxLayering.SplitByOrder(0,_fillOrder,_outlineOrder) : SelectionBoxLayering.Default,
            };
            _renderer.Apply(snap);
        }

        void UpdateStats(){
            if(_stats==null) return;
            _stats.text = $"Renderer: {(_renderer!=null?_renderer.GetType().Name:"(none)")}\nSpace: {_space}\nRect: {_x:0.#},{_y:0.#},{_w:0.#},{_h:0.#}\nLine: {(CapDash?(SelectionBoxLineMode)_line:SelectionBoxLineMode.Solid)} Anim:{(CapAnim&&_anim)}\n{(CapLayer?$"FillOrder:{_fillOrder} OutlineOrder:{_outlineOrder}":"Layering: n/a")}\n\nSupports: Supports: fill, dash, dash anim, screen/world, layering.";
        }

        void EnsureUI(){
            if(FindObjectOfType<EventSystem>()==null){ var es=new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule)); if(!Application.isPlaying) es.hideFlags=HideFlags.HideAndDontSave; }
            _ui = GameObject.Find("ShapesDemoUI"); if(_ui!=null){ BindUI(); BuildControls(); return; }
            var canvasGO=new GameObject("ShapesDemoUI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            _ui=canvasGO; var canvas=canvasGO.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=100;
            var scaler=canvasGO.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1920,1080); scaler.matchWidthOrHeight=0.5f;
            var root=canvasGO.GetComponent<RectTransform>(); root.anchorMin=Vector2.zero; root.anchorMax=Vector2.one; root.offsetMin=Vector2.zero; root.offsetMax=Vector2.zero;
            var right=new GameObject("Right",typeof(RectTransform),typeof(Image),typeof(Outline),typeof(VerticalLayoutGroup)); right.transform.SetParent(root,false);
            var rrt=right.GetComponent<RectTransform>(); rrt.anchorMin=new Vector2(1,0); rrt.anchorMax=new Vector2(1,1); rrt.pivot=new Vector2(1,1); rrt.offsetMin=new Vector2(-380,16); rrt.offsetMax=new Vector2(-16,-16);
            right.GetComponent<Image>().color=Panel; var ol=right.GetComponent<Outline>(); ol.effectColor=Border; ol.effectDistance=new Vector2(1,-1); ol.useGraphicAlpha=false;
            var vg=right.GetComponent<VerticalLayoutGroup>(); vg.padding=new RectOffset(14,14,14,14); vg.spacing=6; vg.childControlWidth=true; vg.childControlHeight=true; vg.childForceExpandWidth=true; vg.childForceExpandHeight=false;
            Txt(right.transform,"Title","Shapes Renderer Demo",22,FontStyles.Bold,TextMain,30);
            Txt(right.transform,"Desc","Renders SelectionBox via Shapes. Adjust rect and style params; no drag interaction.",13,FontStyles.Normal,TextDim,50).enableWordWrapping=true;
            Txt(right.transform,"Ctrl","Controls",15,FontStyles.Bold,TextMain,24);
            var scroll=new GameObject("CtrlScroll",typeof(RectTransform),typeof(ScrollRect),typeof(RectMask2D),typeof(Image),typeof(LayoutElement)); scroll.transform.SetParent(right.transform,false);
            scroll.GetComponent<LayoutElement>().flexibleHeight=1f; scroll.GetComponent<Image>().color=Color.clear;
            var vp=new GameObject("Viewport",typeof(RectTransform),typeof(RectMask2D)); vp.transform.SetParent(scroll.transform,false); var vrt=vp.GetComponent<RectTransform>(); vrt.anchorMin=Vector2.zero; vrt.anchorMax=Vector2.one; vrt.offsetMin=Vector2.zero; vrt.offsetMax=Vector2.zero;
            var content=new GameObject("Content",typeof(RectTransform),typeof(VerticalLayoutGroup),typeof(ContentSizeFitter)); content.transform.SetParent(vp.transform,false);
            var crt=content.GetComponent<RectTransform>(); crt.anchorMin=new Vector2(0,1); crt.anchorMax=new Vector2(1,1); crt.pivot=new Vector2(0.5f,1); crt.offsetMin=Vector2.zero; crt.offsetMax=Vector2.zero;
            var cvg=content.GetComponent<VerticalLayoutGroup>(); cvg.spacing=5; cvg.padding=new RectOffset(0,0,0,0); cvg.childControlWidth=true; cvg.childControlHeight=true; cvg.childForceExpandWidth=true; cvg.childForceExpandHeight=false;
            content.GetComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            var sr=scroll.GetComponent<ScrollRect>(); sr.viewport=vrt; sr.content=crt; sr.horizontal=false; sr.vertical=true; sr.movementType=ScrollRect.MovementType.Clamped;
            var sp=new GameObject("StatsPanel",typeof(RectTransform),typeof(LayoutElement)); sp.transform.SetParent(right.transform,false); sp.GetComponent<LayoutElement>().preferredHeight=120;
            _stats=Txt(sp.transform,"Stats","",12,FontStyles.Normal,Accent,120); var srt=_stats.GetComponent<RectTransform>(); srt.anchorMin=Vector2.zero; srt.anchorMax=Vector2.one; srt.offsetMin=Vector2.zero; srt.offsetMax=Vector2.zero; _stats.enableWordWrapping=true;
            BindUI(); BuildControls();
        }

        void BindUI(){ if(_ui==null) return; _controls=_ui.transform.Find("Right/CtrlScroll/Viewport/Content") as RectTransform; _stats=_ui.transform.Find("Right/StatsPanel/Stats")?.GetComponent<TMP_Text>(); }
        void BuildControls(){
            if(_controls==null) return; foreach(Transform c in _controls) DestroyObj(c.gameObject);
            if(CapScreen && CapWorld) EnumCtrl("Space",new[]{"Screen","WorldXZ"},()=> (int)_space, v=>{ _space=(SelectionBoxSpace)v; SetDefaultRect(); BuildControls(); Apply(); });
            FloatCtrl("X",()=>_x,v=>_x=v,_space==SelectionBoxSpace.Screen?10f:0.2f); FloatCtrl("Y",()=>_y,v=>_y=v,_space==SelectionBoxSpace.Screen?10f:0.2f);
            FloatCtrl("W",()=>_w,v=>_w=Mathf.Max(1f,v),_space==SelectionBoxSpace.Screen?10f:0.2f); FloatCtrl("H",()=>_h,v=>_h=Mathf.Max(1f,v),_space==SelectionBoxSpace.Screen?10f:0.2f);
            if(CapFill){ EnumCtrl("Fill",new[]{"Off","On"},()=>_fillOn?1:0,v=>_fillOn=v==1); FloatCtrl("FillA",()=>_fillA,v=>_fillA=Mathf.Clamp01(v),0.02f); }
            FloatCtrl("StrokeA",()=>_strokeA,v=>_strokeA=Mathf.Clamp01(v),0.02f);
            FloatCtrl("StrokeW",()=>_strokeW,v=>_strokeW=Mathf.Max(0.001f,v),_space==SelectionBoxSpace.Screen?0.5f:0.01f);
            if(CapDash){
                EnumCtrl("Line",new[]{"Solid","Dashed","Dotted"},()=>_line,v=>_line=v);
                FloatCtrl("Dash",()=>_dash,v=>_dash=Mathf.Max(0.001f,v),_space==SelectionBoxSpace.Screen?1f:0.05f);
                FloatCtrl("Gap",()=>_gap,v=>_gap=Mathf.Max(0.001f,v),_space==SelectionBoxSpace.Screen?1f:0.05f);
                if(CapAnim){ EnumCtrl("Anim",new[]{"Off","On"},()=>_anim?1:0,v=>_anim=v==1); FloatCtrl("Speed",()=>_speed,v=>_speed=Mathf.Max(0f,v),_space==SelectionBoxSpace.Screen?1f:0.1f); }
            }
            if(CapLayer){ IntCtrl("FillOrd",()=>_fillOrder,v=>_fillOrder=v,1); IntCtrl("OutOrd",()=>_outlineOrder,v=>_outlineOrder=v,1); }
            var row=Row("Preset"); Btn(row,"Reset",()=>{ ResetDefaults(); BuildControls(); Apply(); });
        }

        void SetDefaultRect(){ if(_space==SelectionBoxSpace.Screen){ _x=420;_y=240;_w=520;_h=320; if(_strokeW<0.5f)_strokeW=2f; if(_dash<1f)_dash=8f; if(_gap<1f)_gap=4f; if(_speed<5f)_speed=24f; } else { _x=-2f;_y=-1.5f;_w=4f;_h=3f; if(_strokeW>1f)_strokeW=0.05f; if(_dash>2f)_dash=0.3f; if(_gap>2f)_gap=0.15f; if(_speed>5f)_speed=0.8f; } }
        void ResetDefaults(){ _space=SelectionBoxSpace.Screen; _fillOn=true; _fillA=0.12f; _strokeA=1f; _line=0; _anim=false; _fillOrder=-1; _outlineOrder=1; SetDefaultRect(); }

        RectTransform Row(string label){ var go=new GameObject(label,typeof(RectTransform),typeof(LayoutElement),typeof(HorizontalLayoutGroup)); go.transform.SetParent(_controls,false); go.GetComponent<LayoutElement>().preferredHeight=28; var h=go.GetComponent<HorizontalLayoutGroup>(); h.spacing=4; h.childControlWidth=true; h.childControlHeight=true; h.childForceExpandWidth=false; h.childForceExpandHeight=false; h.childAlignment=TextAnchor.MiddleLeft; var l=new GameObject("L",typeof(RectTransform),typeof(TextMeshProUGUI),typeof(LayoutElement)); l.transform.SetParent(go.transform,false); var t=l.GetComponent<TextMeshProUGUI>(); t.text=label; t.fontSize=12; t.color=TextDim; t.alignment=TextAlignmentOptions.MidlineLeft; t.raycastTarget=false; l.GetComponent<LayoutElement>().preferredWidth=62; return go.GetComponent<RectTransform>(); }
        void EnumCtrl(string label,string[] opts,Func<int> get,Action<int> set){ var row=Row(label); for(int i=0;i<opts.Length;i++){ int v=i; var b=Btn(row,opts[i],()=>{ set(v); BuildControls(); Apply(); }); bool active=get()==i; b.GetComponent<Image>().color=active?ShapesDemoTheme.Accent:Panel2; var t=b.GetComponentInChildren<TMP_Text>(); if(t) t.color=active?White:TextMain; } }
        void FloatCtrl(string label,Func<float> get,Action<float> set,float step){ var row=Row(label); Btn(row,"-",()=>{ set(get()-step); BuildControls(); Apply(); }); var val=new GameObject("V",typeof(RectTransform),typeof(TextMeshProUGUI),typeof(LayoutElement)); val.transform.SetParent(row,false); var t=val.GetComponent<TextMeshProUGUI>(); t.text=get().ToString("0.###"); t.fontSize=12; t.color=TextMain; t.alignment=TextAlignmentOptions.Center; t.raycastTarget=false; val.GetComponent<LayoutElement>().preferredWidth=58; Btn(row,"+",()=>{ set(get()+step); BuildControls(); Apply(); }); }
        void IntCtrl(string label,Func<int> get,Action<int> set,int step){ var row=Row(label); Btn(row,"-",()=>{ set(get()-step); BuildControls(); Apply(); }); var val=new GameObject("V",typeof(RectTransform),typeof(TextMeshProUGUI),typeof(LayoutElement)); val.transform.SetParent(row,false); var t=val.GetComponent<TextMeshProUGUI>(); t.text=get().ToString(); t.fontSize=12; t.color=TextMain; t.alignment=TextAlignmentOptions.Center; t.raycastTarget=false; val.GetComponent<LayoutElement>().preferredWidth=58; Btn(row,"+",()=>{ set(get()+step); BuildControls(); Apply(); }); }
        Button Btn(RectTransform p,string label,Action onClick){ var go=new GameObject(label,typeof(RectTransform),typeof(Image),typeof(Button),typeof(LayoutElement),typeof(Outline)); go.transform.SetParent(p,false); var le=go.GetComponent<LayoutElement>(); le.preferredHeight=24; le.preferredWidth=Mathf.Max(40,label.Length*9+14); var img=go.GetComponent<Image>(); img.color=Panel2; var o=go.GetComponent<Outline>(); o.effectColor=Border; o.effectDistance=new Vector2(1,-1); o.useGraphicAlpha=false; var b=go.GetComponent<Button>(); b.targetGraphic=img; b.onClick.AddListener(()=>onClick?.Invoke()); var txt=new GameObject("T",typeof(RectTransform),typeof(TextMeshProUGUI)); txt.transform.SetParent(go.transform,false); var t=txt.GetComponent<TextMeshProUGUI>(); t.text=label; t.fontSize=11; t.color=TextMain; t.alignment=TextAlignmentOptions.Center; t.raycastTarget=false; var rt=txt.GetComponent<RectTransform>(); rt.anchorMin=Vector2.zero; rt.anchorMax=Vector2.one; rt.offsetMin=Vector2.zero; rt.offsetMax=Vector2.zero; return b; }
        TMP_Text Txt(Transform p,string name,string text,int size,FontStyles style,Color color,float h){ var go=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI),typeof(LayoutElement)); go.transform.SetParent(p,false); var t=go.GetComponent<TextMeshProUGUI>(); t.text=text; t.fontSize=size; t.fontStyle=style; t.color=color; t.alignment=TextAlignmentOptions.TopLeft; t.raycastTarget=false; go.GetComponent<LayoutElement>().preferredHeight=h; return t; }
        static void DestroyObj(UnityEngine.Object o){ if(o==null) return; if(Application.isPlaying) Destroy(o); else DestroyImmediate(o); }
    }
}

