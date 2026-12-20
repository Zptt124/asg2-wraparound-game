using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

// Render the same layout on the screen and in the command-line playthrough.
public sealed partial class Loopbound
{
    readonly List<Graphic> pool = new List<Graphic>();
    RectTransform surface;
    Camera interfaceView;
    RawImage gameView;
    Font typeface;
    int cursor;
    Vector2 pointer,pressPoint;
    bool clicked,pressValid;
    void OnDisable(){pressValid=false;}
    string activeSlider;
    const int UILayer=5;
    void CreateCanvas()
    {
        view.cullingMask &= ~(1<<UILayer);
        interfaceView=new GameObject("Interface Camera").AddComponent<Camera>();
        interfaceView.orthographic=true;
        interfaceView.clearFlags=CameraClearFlags.Depth;
        interfaceView.cullingMask=1<<UILayer;
        interfaceView.depth=view.depth+1;
        interfaceView.allowHDR=false;
        interfaceView.allowMSAA=false;
        interfaceView.transform.position=new Vector3(0,0,-20);
        Canvas canvas=new GameObject("LOOPBOUND UI",typeof(Canvas)).GetComponent<Canvas>();
        canvas.gameObject.layer=UILayer;
        canvas.renderMode=RenderMode.ScreenSpaceCamera;
        canvas.worldCamera=interfaceView;
        canvas.planeDistance=2;
        surface=new GameObject("Layout",typeof(RectTransform)).GetComponent<RectTransform>();
        surface.SetParent(canvas.transform,false);
        surface.sizeDelta=new Vector2(1280,818);
        surface.anchoredPosition=Vector2.zero;
        surface.gameObject.layer=UILayer;
        typeface=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if(checking && sector>0 && sector<4){
            gameView=CreateGraphic<RawImage>("Captured playfield");
            Position(gameView,new Rect(0,48,1280,720));
            gameView.enabled=false;
        }
    }
    T CreateGraphic<T>(string id) where T:Graphic
    {
        var g=new GameObject(id,typeof(RectTransform)).AddComponent<T>();
        g.transform.SetParent(surface,false);
        g.gameObject.layer=UILayer;
        g.raycastTarget=false;
        var t=g.rectTransform;
        t.anchorMin=t.anchorMax=t.pivot=Vector2.up;
        return g;
    }
    static void Position(Graphic g, Rect r)
    {
        g.rectTransform.anchoredPosition=new Vector2(r.x,-r.y);
        g.rectTransform.sizeDelta=r.size;
    }
    T Element<T>(Rect r) where T:Graphic
    {
        if(cursor==pool.Count)pool.Add(null);
        if(!(pool[cursor] is T)){
            if(pool[cursor]){
                pool[cursor].enabled=false;
                pool[cursor].transform.SetParent(null,false);
                Destroy(pool[cursor].gameObject);
            }
            pool[cursor]=CreateGraphic<T>(typeof(T)==typeof(RawImage)?"Art":"Label");
            pool[cursor].transform.SetSiblingIndex(cursor+(gameView?1:0));
        }
        T g=(T)pool[cursor++];
        if(pipIdle && page!=ScreenMode.Menu && g.material==pipIdle){
            g.material=null;
            g.rectTransform.localRotation=Quaternion.identity;
        }
        g.enabled=true;
        Position(g,r);
        return g;
    }
    void Picture(string id,float x,float y,float w,float h)
    {
        var g=Element<RawImage>(new Rect(x,y,w,h));
        g.texture=Art(id);g.color=Color.white;
    }
    void Box(float x,float y,float w,float h,Color color)
    {
        if(w<=0||h<=0)return;
        var g=Element<RawImage>(new Rect(x,y,w,h));
        g.texture=Texture2D.whiteTexture;g.color=color;
    }
    void Text(string text,float x,float y,float w,int size,Color color,bool bold=false,TextAnchor align=TextAnchor.MiddleCenter)
    {
        // Rasterize interface labels at their final screen resolution, not 17px enlarged
        // by the layout transform. Snap the origin and keep the original hit areas.
        bool title=page!=ScreenMode.Play;
        float density=title?scale:1f;
        Rect rect=new Rect(x,y-26,w,52);
        if(title){
            rect.x=(Mathf.Round(ox+x*scale)-ox)/scale;
            rect.y=(Mathf.Round(oy+rect.y*scale)-oy)/scale;
            rect.size=new Vector2(Mathf.Round(w*scale),Mathf.Round(52*scale));
            size=Mathf.Max(1,Mathf.RoundToInt(size*scale));
        }
        var g=Element<UnityEngine.UI.Text>(rect);
        g.rectTransform.localScale=Vector3.one/density;
        g.font=typeface;g.text=text;g.fontSize=size;g.color=color;
        g.alignment=align;g.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
        g.horizontalOverflow=HorizontalWrapMode.Overflow;
        g.verticalOverflow=VerticalWrapMode.Overflow;
    }
    bool Hit(Rect r)
    {
        if(!clicked||!r.Contains(pointer)||!r.Contains(pressPoint))return false;
        clicked=false;
        return true;
    }
    void ReadSlider(string name,ref float value,Rect r)
    {
        if(Input.GetMouseButtonDown(0)&&r.Contains(pointer))activeSlider=name;
        if(activeSlider!=name)return;
        value=Mathf.Clamp01((pointer.x-435)/410);
        if(!Input.GetMouseButton(0)){
            activeSlider=null;
            sound.Save();
            if(name=="Sound Effects")sound.Fx("confirmation",.25f);
        }
    }
    void ReadPointer()
    {
        Vector3 mouse=Input.mousePosition;
        pointer=new Vector2((mouse.x-ox)/scale,(Screen.height-mouse.y-oy)/scale);
        if(checking){
            pointer=checkPointer;
            clicked=checkClick;
            if(clicked)pressPoint=pointer;
            checkClick=false;
            return;
        }
        if(Input.GetMouseButtonDown(0)){
            pressPoint=pointer;
            pressValid=true;
        }
        clicked=pressValid && Input.GetMouseButtonUp(0) && activeSlider==null;
        if(!Input.GetMouseButton(0))pressValid=false;
    }
    float firstLine;
    string[] lines;
    void Credits()
    {
        if(lines==null)lines=Resources.Load<TextAsset>("Loopbound/Credits").text.Replace("\r","").Split('\n');
        float delta=-Input.mouseScrollDelta.y*3;
        if(Input.GetKey(KeyCode.DownArrow))delta+=20*Time.unscaledDeltaTime;
        if(Input.GetKey(KeyCode.UpArrow))delta-=20*Time.unscaledDeltaTime;
        if(Button("Up",985,208,75,44,false,16))delta-=16;
        if(Button("Down",985,589,75,44,false,16))delta+=16;
        firstLine=Mathf.Clamp(firstLine+delta,0,Mathf.Max(0,lines.Length-18));
        for(int i=0;i<18 && i+(int)firstLine<lines.Length;i++){
            string line=lines[(int)firstLine+i];
            Text(line,219,206+i*25,764,16,line.StartsWith("http")?Teal:Gray,false,TextAnchor.MiddleLeft);
        }
    }
}
