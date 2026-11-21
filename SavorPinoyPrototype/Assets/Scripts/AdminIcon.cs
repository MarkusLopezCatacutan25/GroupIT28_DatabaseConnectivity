using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Round main-menu badge for instructor access: a chef's toque with a small key,
// drawn in the same warm palette as the menu buttons (no image asset needed).
public sealed class AdminIcon : MaskableGraphic
{
    static readonly Color Outline=new Color(.30f,.16f,.07f), Fill=new Color(.88f,.65f,.32f), Glow=new Color(.96f,.79f,.48f),
        Hat=new Color(1f,.98f,.93f), HatShade=new Color(.86f,.82f,.76f), Badge=new Color(.70f,.20f,.14f), Gold=new Color(1f,.84f,.32f);

    public static Button Create(Transform parent,UnityAction onClick)
    {
        var rect=PrototypeUI.Rect("AdminButton",parent,0,0,96,96);var go=rect.gameObject;go.layer=parent.gameObject.layer;rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=new Vector2(28+48,-28-48);
        if(!go.GetComponent<CanvasRenderer>())go.AddComponent<CanvasRenderer>();var icon=go.AddComponent<AdminIcon>();
        var button=go.AddComponent<Button>();button.targetGraphic=icon;
        ColorBlock colors=button.colors;colors.highlightedColor=new Color(1,.95f,.85f);colors.pressedColor=new Color(.75f,.65f,.55f);button.colors=colors;
        var pill=PrototypeUI.Panel("AdminCaption",go.transform,0,-66,104,32,new Color(.30f,.16f,.07f,.88f));pill.raycastTarget=false;
        TMP_Text label=PrototypeUI.Text("AdminLabel",pill.transform,"Admin",0,0,100,30,22);label.color=new Color(1f,.94f,.80f);label.fontStyle=FontStyles.Bold;
        button.onClick.AddListener(SavorAudio.Click);button.onClick.AddListener(onClick);
        return button;
    }

    protected override void OnPopulateMesh(VertexHelper m)
    {
        m.Clear();
        Disc(m,Vector2.zero,48,Outline);Disc(m,Vector2.zero,44,Fill);Disc(m,new Vector2(-6,8),34,Glow);Disc(m,Vector2.zero,30,Fill);
        // Chef's toque: outline pass, then the white pass on top.
        for(int pass=0;pass<2;pass++)
        {
            float o=pass==0?3:0;Color c=pass==0?Outline:Hat;
            Disc(m,new Vector2(-14,12),12+o,c);Disc(m,new Vector2(14,12),12+o,c);Disc(m,new Vector2(0,19),14+o,c);
            Quad(m,-15-o,-8,15+o,12,c);
            Quad(m,-17-o,-21-o,17+o,-7+o,c);
        }
        Quad(m,-17,-10,17,-8,HatShade);Quad(m,-5,-8,-3,6,HatShade);Quad(m,4,-8,6,6,HatShade);
        // Key badge at the lower right.
        Vector2 b=new Vector2(27,-27);
        Disc(m,b,17,Outline);Disc(m,b,14,Badge);
        Ring(m,b+new Vector2(-4,4),5.5f,2.8f,Gold);
        Line(m,b+new Vector2(-0.5f,0.5f),b+new Vector2(8,-8),3f,Gold);
        Line(m,b+new Vector2(5,-5),b+new Vector2(8,-2),2.6f,Gold);
        Line(m,b+new Vector2(7.5f,-7.5f),b+new Vector2(10.5f,-4.5f),2.6f,Gold);
    }

    static void Disc(VertexHelper m,Vector2 c,float r,Color t)
    {int k=m.currentVertCount;m.AddVert(c,t,Vector2.zero);for(int i=0;i<=36;i++){float a=i*Mathf.PI*2/36;m.AddVert(c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r,t,Vector2.zero);}for(int i=0;i<36;i++)m.AddTriangle(k,k+1+i,k+2+i);}
    static void Quad(VertexHelper m,float x0,float y0,float x1,float y1,Color t)
    {int k=m.currentVertCount;m.AddVert(new Vector2(x0,y0),t,Vector2.zero);m.AddVert(new Vector2(x0,y1),t,Vector2.zero);m.AddVert(new Vector2(x1,y1),t,Vector2.zero);m.AddVert(new Vector2(x1,y0),t,Vector2.zero);m.AddTriangle(k,k+1,k+2);m.AddTriangle(k,k+2,k+3);}
    static void Line(VertexHelper m,Vector2 a,Vector2 b,float w,Color t)
    {Vector2 n=new Vector2(-(b-a).y,(b-a).x).normalized*(w*.5f);int k=m.currentVertCount;m.AddVert(a+n,t,Vector2.zero);m.AddVert(b+n,t,Vector2.zero);m.AddVert(b-n,t,Vector2.zero);m.AddVert(a-n,t,Vector2.zero);m.AddTriangle(k,k+1,k+2);m.AddTriangle(k,k+2,k+3);}
    static void Ring(VertexHelper m,Vector2 c,float r,float w,Color t)
    {for(int i=0;i<24;i++){float a0=i*Mathf.PI*2/24,a1=(i+1)*Mathf.PI*2/24;Vector2 d0=new Vector2(Mathf.Cos(a0),Mathf.Sin(a0)),d1=new Vector2(Mathf.Cos(a1),Mathf.Sin(a1));int k=m.currentVertCount;m.AddVert(c+d0*(r+w*.5f),t,Vector2.zero);m.AddVert(c+d1*(r+w*.5f),t,Vector2.zero);m.AddVert(c+d1*(r-w*.5f),t,Vector2.zero);m.AddVert(c+d0*(r-w*.5f),t,Vector2.zero);m.AddTriangle(k,k+1,k+2);m.AddTriangle(k,k+2,k+3);}}
}
