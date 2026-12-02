using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Draws everything added to the vessel so far: a liquid pool, the solid ingredients together, and seasoning specks.
// Presentation only; the order and the grading stay in CookingAttempt.
public sealed class VesselContents
{
    private readonly RectTransform root;
    private readonly LiquidPoolGraphic pool;
    private readonly SpeckGraphic specks;
    private readonly Image cooked;
    private readonly List<Image> solids=new List<Image>();
    private readonly KitchenArt art;
    private int shown=-1;
    private Color liquidBase,foodTint=Color.white;
    private bool readyToServe,hasLiquid;
    private float cookedFade;
    private static readonly Vector2[] Slots={new Vector2(0,0),new Vector2(-.12f,.05f),new Vector2(.12f,.04f),new Vector2(-.05f,-.08f),new Vector2(.07f,.09f),new Vector2(.15f,-.05f)};
    public RectTransform Root=>root;
    public VesselContents(Transform parent,string name,KitchenArt art,float x,float y,float w,float h)
    {
        this.art=art;root=PrototypeUI.Rect(name,parent,x,y,w,h);
        pool=PrototypeUI.Rect("LiquidPool",root,0,0,w,h).gameObject.AddComponent<LiquidPoolGraphic>();pool.raycastTarget=false;
        StretchToRoot(pool.rectTransform);
        specks=PrototypeUI.Rect("Seasoning",root,0,0,w,h).gameObject.AddComponent<SpeckGraphic>();specks.raycastTarget=false;StretchToRoot(specks.rectTransform);
        cooked=art.Draw("CookedLayer",root,null,0,0,w,h);cooked.raycastTarget=false;StretchToRoot(cooked.rectTransform);cooked.gameObject.SetActive(false);
    }
    private static void StretchToRoot(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
    public void Place(float x,float y,float w,float h){root.anchoredPosition=new Vector2(x,y);root.sizeDelta=new Vector2(w,h);shown=-1;}
    public static bool IsLiquid(string id)=>id=="oil"||id=="broth"||id=="vinegar"||id=="tomato_sauce"||id=="soy";
    public static bool IsSeasoning(string id)=>id=="salt"||id=="pepper"||id=="msg"||id=="egg";
    public static Color LiquidColor(string id)
    {
        switch(id){case "oil":return new Color(.96f,.80f,.30f,.55f);case "broth":return new Color(.62f,.40f,.18f,.90f);case "vinegar":return new Color(.93f,.86f,.58f,.75f);
            case "tomato_sauce":return new Color(.78f,.20f,.12f,.95f);default:return new Color(.30f,.15f,.07f,.92f);}
    }
    public void Render(CookingAttempt attempt)
    {
        root.gameObject.SetActive(attempt.AdditionIndex>0);
        foodTint=CookingVesselPresentation.FoodTint(attempt);
        readyToServe=(attempt.Phase==CookingPhase.Plate||attempt.Phase==CookingPhase.Success)&&art.CookedSprite(attempt.Recipe)!=null;
        if(!readyToServe)cookedFade=0;
        if(shown!=attempt.AdditionIndex)
        {
            shown=attempt.AdditionIndex;string liquid=null;var seasonings=new List<string>();var items=new List<string>();
            for(int i=0;i<attempt.AdditionIndex&&i<attempt.Recipe.Additions.Length;i++)
            {
                string id=attempt.Recipe.Additions[i];
                if(IsLiquid(id)){if(liquid==null||id!="oil")liquid=id;}else if(IsSeasoning(id))seasonings.Add(id);else items.Add(id);
            }
            hasLiquid=liquid!=null;
            pool.gameObject.SetActive(hasLiquid);if(hasLiquid){liquidBase=LiquidColor(liquid);pool.color=liquidBase;pool.SetVerticesDirty();}
            specks.Kinds=seasonings.ToArray();specks.SetVerticesDirty();
            float w=root.sizeDelta.x,h=root.sizeDelta.y;activeCount=items.Count;
            while(solids.Count<items.Count){var img=art.Draw("Solid"+solids.Count,root,null,0,0,10,10);img.raycastTarget=false;solids.Add(img);}
            for(int i=0;i<solids.Count;i++)
            {
                bool on=i<items.Count;solids[i].gameObject.SetActive(on);if(!on)continue;
                Vector2 slot=Slots[i%Slots.Length];solids[i].sprite=art.IngredientSprite(items[i],true);
                // Newer items sit on top and slightly larger, like food piled in a pot.
                float size=Mathf.Lerp(.42f,.55f,items.Count<=1?1:i/(float)(items.Count-1));
                solids[i].rectTransform.anchoredPosition=new Vector2(slot.x*w,slot.y*h);solids[i].rectTransform.sizeDelta=new Vector2(w*size,h*size*1.4f);
                solids[i].rectTransform.localRotation=Quaternion.identity;
                solids[i].transform.SetSiblingIndex(1+i);
            }
            specks.transform.SetAsLastSibling();
            cooked.sprite=art.CookedSprite(attempt.Recipe);
            cooked.rectTransform.localScale=Vector3.one*1.18f;
            cooked.transform.SetAsLastSibling();
        }
        ApplyFade();
    }
    public void TickFade(float dt)
    {
        if(!readyToServe||cookedFade>=1)return;
        cookedFade=Mathf.Min(1,cookedFade+Mathf.Max(0,dt));
        ApplyFade();
    }
    private void ApplyFade()
    {
        float f=readyToServe?cookedFade:0;
        if(cooked){cooked.gameObject.SetActive(readyToServe&&cooked.sprite&&f>.01f);cooked.color=new Color(foodTint.r,foodTint.g,foodTint.b,f);}
        float rawAlpha=1f-f;
        if(hasLiquid){pool.color=new Color(liquidBase.r,liquidBase.g,liquidBase.b,liquidBase.a*rawAlpha);pool.SetVerticesDirty();}
        specks.gameObject.SetActive(specks.Kinds!=null&&specks.Kinds.Length>0&&rawAlpha>.02f);
        if(specks.gameObject.activeSelf){specks.color=new Color(1,1,1,rawAlpha);specks.SetVerticesDirty();}
        for(int i=0;i<solids.Count;i++)if(solids[i].gameObject.activeSelf)solids[i].color=new Color(foodTint.r,foodTint.g,foodTint.b,rawAlpha);
    }
    private int activeCount;
    public void Stir(float t)
    {
        if(activeCount<=0)return;float w=root.sizeDelta.x,h=root.sizeDelta.y;
        for(int i=0;i<activeCount&&i<solids.Count;i++)
        {
            float ring=.55f+.45f*(i%2==0?1f:.68f);
            float a=(i*(360f/Mathf.Max(1,activeCount))+t*240f)*Mathf.Deg2Rad;
            float rx=w*.28f*ring,ry=h*.22f*ring;
            solids[i].rectTransform.anchoredPosition=new Vector2(Mathf.Cos(a)*rx,Mathf.Sin(a)*ry);
            solids[i].rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Sin(t*7f+i*1.3f)*22f);
        }
    }
    public void ResetStir()
    {
        if(activeCount<=0)return;float w=root.sizeDelta.x,h=root.sizeDelta.y;
        for(int i=0;i<activeCount&&i<solids.Count;i++)
        {
            Vector2 slot=Slots[i%Slots.Length];
            solids[i].rectTransform.anchoredPosition=new Vector2(slot.x*w,slot.y*h);
            solids[i].rectTransform.localRotation=Quaternion.identity;
        }
    }
}
[RequireComponent(typeof(CanvasRenderer))]
public sealed class LiquidPoolGraphic : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper m)
    {
        m.Clear();Rect r=rectTransform.rect;Vector2 c=r.center;float rx=r.width*.46f,ry=r.height*.38f;int k=m.currentVertCount;
        Color edge=new Color(color.r*.8f,color.g*.8f,color.b*.8f,color.a);m.AddVert(c,color,Vector2.zero);
        for(int i=0;i<=48;i++){float a=i*Mathf.PI*2/48;m.AddVert(c+new Vector2(Mathf.Cos(a)*rx,Mathf.Sin(a)*ry),edge,Vector2.zero);}
        for(int i=0;i<48;i++)m.AddTriangle(k,k+1+i,k+2+i);
    }
}
[RequireComponent(typeof(CanvasRenderer))]
public sealed class SpeckGraphic : MaskableGraphic
{
    public string[] Kinds=new string[0];
    protected override void OnPopulateMesh(VertexHelper m)
    {
        m.Clear();Rect r=rectTransform.rect;var rng=new System.Random(7);
        foreach(string kind in Kinds)
        {
            bool egg=kind=="egg";Color c=egg?new Color(1,.86f,.32f,color.a):kind=="pepper"?new Color(.12f,.09f,.07f,color.a):new Color(1,1,1,.95f*color.a);
            for(int i=0;i<(egg?16:34);i++)
            {
                float a=(float)rng.NextDouble()*Mathf.PI*2,d=Mathf.Sqrt((float)rng.NextDouble());
                Vector2 p=r.center+new Vector2(Mathf.Cos(a)*r.width*.40f*d,Mathf.Sin(a)*r.height*.32f*d);float s=egg?r.width*.025f:kind=="pepper"?2.6f:2.2f;int k=m.currentVertCount;
                m.AddVert(p+new Vector2(-s,-s),c,Vector2.zero);m.AddVert(p+new Vector2(s,-s),c,Vector2.zero);m.AddVert(p+new Vector2(s,s),c,Vector2.zero);m.AddVert(p+new Vector2(-s,s),c,Vector2.zero);
                m.AddTriangle(k,k+1,k+2);m.AddTriangle(k,k+2,k+3);
            }
        }
    }
}
