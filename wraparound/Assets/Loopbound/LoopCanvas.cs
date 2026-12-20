using UnityEngine;
using UnityEngine.UI;
using TMPro;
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
        canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1
            | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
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
        Rect rect=new Rect((Mathf.Round(ox+x*scale)-ox)/scale,
            (Mathf.Round(oy+(y-26)*scale)-oy)/scale,Mathf.Round(w*scale),Mathf.Round(52*scale));
        size=Mathf.Max(1,Mathf.RoundToInt(size*scale));
        if(page==ScreenMode.Play){
            var hud=Element<TextMeshProUGUI>(rect);
            hud.rectTransform.localScale=Vector3.one/scale;
            hud.font=TMP_Settings.defaultFontAsset;
            hud.enableWordWrapping=false;
            hud.richText=false;
            hud.alignment=align==TextAnchor.MiddleLeft?TextAlignmentOptions.Left:TextAlignmentOptions.Center;
            hud.fontStyle=bold?FontStyles.Bold:FontStyles.Normal;
            hud.fontSize=size;
            hud.color=color;
            hud.text=text;
            return;
        }
        var g=Element<UnityEngine.UI.Text>(rect);
        g.rectTransform.localScale=Vector3.one/scale;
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
    int creditPage;
    string[][] creditPages;
    void Credits()
    {
        Instrument("L O O P B O U N D    /    T H E   L A S T   I N S P E C T O R","RouteCredits",true);
        if(creditPages==null){
            var pages=new List<string[]>();
            var rows=new List<string>();
            var raw=Resources.Load<TextAsset>("Loopbound/Credits").text.Replace("\r","").Trim();
            foreach(var block in raw.Split(new[]{"\n\n"},System.StringSplitOptions.RemoveEmptyEntries)){
                var group=block.Trim().Split('\n');
                if(rows.Count>0 && rows.Count+1+group.Length>15){
                    pages.Add(rows.ToArray());rows.Clear();
                }
                if(rows.Count>0)rows.Add("");
                rows.AddRange(group);
            }
            if(rows.Count>0)pages.Add(rows.ToArray());
            creditPages=pages.ToArray();
        }
        int last=creditPages.Length-1;
        float scroll=Input.mouseScrollDelta.y;
        bool prev=Link("Previous",430,653,158) || Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.UpArrow) || scroll>0;
        bool nextPage=Link("Next",850,653,158) || Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.DownArrow) || scroll<0;
        if(prev)creditPage=creditPage==0?last:creditPage-1;
        if(nextPage)creditPage=creditPage==last?0:creditPage+1;
        Text((creditPage+1)+"    /    "+(last+1),560,653,160,18,Gold,true);
        var pageRows=creditPages[creditPage];
        float y=421-(pageRows.Length-1)*13;
        for(int i=0;i<pageRows.Length;i++,y+=26){
            string line=pageRows[i];
            if(line.Length==0)continue;
            bool title=i==0 || pageRows[i-1]=="" || line==line.ToUpperInvariant();
            bool url=line.StartsWith("https://");
            Text(line,125,y,1030,url?16:18,url?Teal:title?Gold:Cream,title);
        }
        if(back==ScreenMode.Ending){
            if(Link("Back to Ending",640,736,250))Show(back);
        }else if(BrassAction("RouteMenu",640,736,.86f))Show(back);
    }
}
