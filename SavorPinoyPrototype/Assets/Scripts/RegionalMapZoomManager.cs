using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// One scene, one guarded transition owner. Existing trivia art is supplied by its manager.
public sealed class RegionalMapZoomManager : MonoBehaviour
{
    public enum ViewState { Overview, Zooming, Preview, Splitting, Trivia }
    [SerializeField] private Sprite archipelagoMap, calabarzonMap, recipePreviewCard, regionPin;
    [SerializeField, Range(.2f,2f)] private float transitionSeconds=.65f;
    [SerializeField] private Vector2 calabarzonNormalizedPoint=new Vector2(.43f,.72f);
    public ViewState State { get; private set; }
    private RegionalTriviaManager trivia;
    private RectTransform root, left, right, map, recipe;
    private Image mapImage;
    private Button calabarzonPinBtn, selectRecipeBtn, backToOverviewBtn;
    private CanvasGroup recipeGroup, rightGroup;
    private Coroutine transition;
    private Vector2 focusPosition;
    private Sprite overviewSprite;
    private bool initialized, suspended;
    private Sprite croppedRecipe;
    private RectTransform cloud;
    private CanvasGroup cloudGroup;
    private TMPro.TMP_Text recipeTitle,recipeRegion;

    public void Initialize(RegionalTriviaManager owner,RectTransform safeRoot,RectTransform authoredModal,Sprite fallback)
    {
        if(initialized)return;initialized=true;trivia=owner;root=safeRoot;
        PrototypeUI.Font=owner.Font;
        RectTransform split=PrototypeUI.Rect("SplitContainer",root,0,-35,1760,880);
        // Border strips only, so nothing is painted behind the map or the trivia card.
        for(int edge=0;edge<4;edge++)
        {
            bool horizontal=edge<2;float sign=edge%2==0?1:-1;
            PrototypeUI.Panel("MapFrameWood"+edge,split,horizontal?0:sign*887,horizontal?sign*447:0,horizontal?1788:14,horizontal?14:908,new Color(.24f,.115f,.055f)).raycastTarget=false;
            PrototypeUI.Panel("MapFrameGold"+edge,split,horizontal?0:sign*882,horizontal?sign*442:0,horizontal?1768:4,horizontal?4:888,new Color(.93f,.74f,.38f)).raycastTarget=false;
        }
        // Manual anchors own the animated split; a LayoutGroup would override the tween.
        left=PrototypeUI.Panel("LeftMapPanel",split,0,0,1760,880,new Color(.20f,.32f,.28f)).rectTransform;
        left.gameObject.AddComponent<RectMask2D>();
        map=PrototypeUI.Rect("MapContent",left,0,0,1760,880);
        mapImage=map.gameObject.AddComponent<Image>();overviewSprite=archipelagoMap?archipelagoMap:fallback;
        mapImage.sprite=overviewSprite;mapImage.preserveAspect=false;mapImage.raycastTarget=false;
        Vector2 point=MapPoint();
        calabarzonPinBtn=PrototypeUI.Button("CalabarzonPin",map,"IV-A",point.x,point.y,150,70,FocusRegion);
        calabarzonPinBtn.image.color=Color.clear;
        ((RectTransform)calabarzonPinBtn.transform).sizeDelta=new Vector2(230,300);
        if(regionPin){Image pin=PrototypeUI.Panel("PinArtwork",calabarzonPinBtn.transform,0,65,190,150,Color.white);pin.sprite=regionPin;pin.preserveAspect=true;pin.raycastTarget=false;calabarzonPinBtn.targetGraphic=pin;}
        var pinLabel=calabarzonPinBtn.GetComponentInChildren<TMPro.TMP_Text>();pinLabel.text="CALABARZON";pinLabel.fontSize=26;pinLabel.rectTransform.anchoredPosition=new Vector2(0,-35);pinLabel.rectTransform.sizeDelta=new Vector2(230,44);pinLabel.fontStyle=TMPro.FontStyles.Bold;pinLabel.color=new Color(.42f,.12f,.04f);pinLabel.characterSpacing=4;
        pinLabel.color=new Color(.36f,.12f,.03f);pinLabel.fontSize=30;pinLabel.rectTransform.sizeDelta=new Vector2(300,50);
        // Cream halo made of offset copies behind the text: readable on the map without a box.
        // Cream halo made of offset copies behind the text: readable on the map without a box (material underlay gets replaced by the scene text style).
        foreach(Vector2 o in new[]{new Vector2(-3,0),new Vector2(3,0),new Vector2(0,3),new Vector2(0,-3),new Vector2(-2.2f,-2.2f),new Vector2(2.2f,2.2f),new Vector2(2.2f,-2.2f),new Vector2(-2.2f,2.2f)}){var halo=Instantiate(pinLabel.gameObject,pinLabel.transform.parent).GetComponent<TMPro.TMP_Text>();halo.name="PinLabelHalo";halo.color=new Color(1f,.96f,.84f);halo.raycastTarget=false;halo.rectTransform.anchoredPosition=pinLabel.rectTransform.anchoredPosition+o;halo.transform.SetSiblingIndex(pinLabel.transform.GetSiblingIndex());}
        KitchenCueGraphic regionGlow=PrototypeUI.Rect("RegionGlow",calabarzonPinBtn.transform,0,-5,230,170).gameObject.AddComponent<KitchenCueGraphic>();regionGlow.color=new Color(1,.86f,.30f);regionGlow.raycastTarget=false;regionGlow.transform.SetAsFirstSibling();regionGlow.enabled=false;
        HoverHighlight pinHover=calabarzonPinBtn.gameObject.AddComponent<HoverHighlight>();Transform pinArt=calabarzonPinBtn.transform.Find("PinArtwork");pinHover.Target=pinArt?(RectTransform)pinArt:null;pinHover.Glow=regionGlow;pinHover.Scale=1.18f;
        right=PrototypeUI.Rect("RightTriviaPanel",split,440,0,880,880);
        authoredModal.SetParent(right,false);owner.PlaceSplitModal(authoredModal);
        rightGroup=right.gameObject.AddComponent<CanvasGroup>();
        recipe=PrototypeUI.Panel("RecipePreviewCard",root,525,-35,540,720,Color.white).rectTransform;
        // Keep the supplied PNG intact; a sprite rectangle excludes its white outer margin.
        if(recipePreviewCard){recipe.GetComponent<Image>().sprite=recipePreviewCard;recipe.GetComponent<Image>().preserveAspect=true;}
        recipeGroup=recipe.gameObject.AddComponent<CanvasGroup>();
        if(!recipePreviewCard)PrototypeUI.Text("RecipeDescription",recipe,"Prepare luyang dilaw and follow the recipe.",0,100,410,200,28);
        recipeTitle=PrototypeUI.Text("RecipeTitle",recipe,"Adobo sa Dilaw",0,-100,340,72,34);recipeTitle.fontStyle=TMPro.FontStyles.Bold;recipeTitle.enableAutoSizing=true;recipeTitle.fontSizeMin=20;recipeTitle.fontSizeMax=34;recipeTitle.margin=new Vector4(24,0,24,0);
        recipeRegion=PrototypeUI.Text("RecipeRegion",recipe,"Batangas / Region IV-A",0,-170,340,54,23);recipeRegion.enableAutoSizing=true;recipeRegion.fontSizeMin=16;recipeRegion.fontSizeMax=23;recipeRegion.margin=new Vector4(24,0,24,0);
        selectRecipeBtn=PrototypeUI.Button("ChooseBatangas",recipe,"Answer trivia to unlock",0,-255,340,70,SelectRecipe);

        var unlockLbl=selectRecipeBtn.GetComponentInChildren<TMPro.TMP_Text>();unlockLbl.rectTransform.sizeDelta=new Vector2(304,58);unlockLbl.enableAutoSizing=true;unlockLbl.fontSizeMin=17;unlockLbl.fontSizeMax=25;unlockLbl.margin=new Vector4(12,0,12,0);
        HoverHighlight unlockHover=selectRecipeBtn.gameObject.AddComponent<HoverHighlight>();unlockHover.Target=(RectTransform)selectRecipeBtn.transform;unlockHover.Scale=1.07f;
        backToOverviewBtn=PrototypeUI.Button("BackToOverview",root,"Back to Overview",-670,465,350,65,ResetMapZoom);
        cloud=PrototypeUI.Rect("TravelCloudCurtain",root,0,-35,1840,900);
        cloud.gameObject.AddComponent<TravelCloudGraphic>().raycastTarget=false;cloudGroup=cloud.gameObject.AddComponent<CanvasGroup>();cloud.gameObject.SetActive(false);
        ResetMapZoom();
    }
    private Vector2 MapPoint()
    {
        // Convert normalized sprite coordinates to the aspect-fitted image rectangle.
        Vector2 size=map.rect.size;
        if(overviewSprite){float ratio=overviewSprite.rect.width/overviewSprite.rect.height;if(size.x/size.y>ratio)size.x=size.y*ratio;else size.y=size.x/ratio;}
        Vector2 normalized=archipelagoMap?calabarzonNormalizedPoint:new Vector2(.42f,.46f);
        return Vector2.Scale(normalized-Vector2.one*.5f,size);
    }
    public void FocusRegion()
    {
        if(!initialized||State!=ViewState.Overview)return;
        suspended=false;
        State=ViewState.Zooming;calabarzonPinBtn.interactable=false;
        trivia.SelectProvince(GameSessionState.ChooseProvince());
        RecipePlan dish=GameSessionState.SelectedRecipe;
        recipeTitle.text=dish.Dish;recipeRegion.text=trivia.SelectedProvince+" / CALABARZON";
        // The supplied Adobo card art is used as-is; every other dish gets a framed card with its own dish art.
        bool authoredCard=dish==RecipePlan.Batangas&&recipePreviewCard;
        Image cardImage=recipe.GetComponent<Image>();cardImage.enabled=authoredCard;
        var old=recipe.Find("DishRecipePaper");if(old)Destroy(old.gameObject);
        if(!authoredCard){
            var paper=PrototypeUI.Panel("DishRecipePaper",recipe,0,0,450,650,Color.clear);paper.raycastTarget=false;paper.transform.SetAsFirstSibling();
            var kitchenArt=gameObject.GetComponent<KitchenArt>();if(!kitchenArt)kitchenArt=gameObject.AddComponent<KitchenArt>();
            kitchenArt.Draw("DishPreview",paper.transform,kitchenArt.DishSprite(dish),0,150,410,270);
        }
        Transform cardFrame=recipe.Find("DishCardFrame");
        if(!cardFrame){cardFrame=PrototypeUI.Rect("DishCardFrame",recipe,0,0,540,720);cardFrame.gameObject.AddComponent<RecipeCardFrameGraphic>().raycastTarget=false;}
        cardFrame.SetAsFirstSibling();cardFrame.gameObject.SetActive(!authoredCard);
        focusPosition=-MapPoint()*2.2f;transition=StartCoroutine(Zoom());
    }
    private IEnumerator Zoom()
    {
        backToOverviewBtn.gameObject.SetActive(true);
        cloud.gameObject.SetActive(true);cloudGroup.alpha=0;cloud.SetAsLastSibling();
        yield return Tween(()=>{ },t=>{cloudGroup.alpha=t;cloud.localScale=Vector3.one*Mathf.Lerp(.7f,1.3f,t);map.localScale=Vector3.one*Mathf.Lerp(1,2.2f,t);map.anchoredPosition=Vector2.Lerp(Vector2.zero,focusPosition,t);});
        if(calabarzonMap){mapImage.sprite=calabarzonMap;map.localScale=Vector3.one;map.anchoredPosition=Vector2.zero;focusPosition=Vector2.zero;ShowProvincePin(trivia.SelectedProvince);}
        FitMap();
        calabarzonPinBtn.gameObject.SetActive(false);recipe.gameObject.SetActive(true);
        yield return Tween(()=>{},t=>{cloudGroup.alpha=1-t;recipeGroup.alpha=t;recipe.anchoredPosition=new Vector2(Mathf.Lerp(650,525,t),-35);});
        cloud.gameObject.SetActive(false);State=ViewState.Preview;selectRecipeBtn.interactable=true;transition=null;
    }
    private void SelectRecipe()
    {
        Debug.Log("[SavorPinoy] Answer trivia pressed in state "+State);
        // Accept the press even if the zoom animation has not reported Preview yet (it can stall while the window is unfocused).
        if(State==ViewState.Splitting||State==ViewState.Trivia||State==ViewState.Overview)return;
        if(transition!=null)StopCoroutine(transition);transition=null;if(cloud)cloud.gameObject.SetActive(false);recipeGroup.alpha=1;suspended=false;State=ViewState.Splitting;selectRecipeBtn.interactable=false;transition=StartCoroutine(Split());
    }
    private IEnumerator Split()
    {
        yield return Tween(()=>{},t=>{recipeGroup.alpha=1-t;recipe.anchoredPosition=new Vector2(Mathf.Lerp(525,650,t),-35);});
        recipe.gameObject.SetActive(false);right.gameObject.SetActive(true);trivia.Modal.gameObject.SetActive(true);
        yield return Tween(()=>{},t=>{left.sizeDelta=new Vector2(Mathf.Lerp(1760,880,t),880);FitMap();left.anchoredPosition=new Vector2(Mathf.Lerp(0,-440,t),0);rightGroup.alpha=t;});
        State=ViewState.Trivia;rightGroup.interactable=rightGroup.blocksRaycasts=true;
        trivia.LoadTriviaForRegion("CALABARZON");transition=null;
    }
    private IEnumerator Tween(System.Action begin,System.Action<float> apply)
    {
        begin();float elapsed=0;apply(0);
        while(elapsed<transitionSeconds){yield return null;elapsed+=Mathf.Min(Time.unscaledDeltaTime,.1f);apply(Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/transitionSeconds)));}
        apply(1);
    }
    public void ResetMapZoom()
    {
        if(!initialized)return;if(transition!=null)StopCoroutine(transition);transition=null;
        trivia.CancelTrivia();suspended=false;State=ViewState.Overview;
        mapImage.sprite=overviewSprite;map.anchoredPosition=Vector2.zero;map.localScale=Vector3.one;
        left.sizeDelta=new Vector2(1760,880);left.anchoredPosition=Vector2.zero;
        FitMap();if(cloud)cloud.gameObject.SetActive(false);
        recipe.gameObject.SetActive(false);recipeGroup.alpha=0;selectRecipeBtn.interactable=false;
        right.gameObject.SetActive(false);rightGroup.alpha=0;rightGroup.interactable=rightGroup.blocksRaycasts=false;
        calabarzonPinBtn.gameObject.SetActive(true);calabarzonPinBtn.interactable=true;backToOverviewBtn.gameObject.SetActive(false);if(provincePin)provincePin.gameObject.SetActive(false);
    }
    private HandGuide mapHand;
    // Idle hand guide: points at the CALABARZON pin, then "Answer trivia to unlock", then "Start".
    private void Update()
    {
        if(!initialized||root==null)return;
        if(!mapHand){mapHand=HandGuide.Create("MapHandGuide",root);mapHand.IdleDelay=1.5f;}
        RectTransform target=null;
        if(State==ViewState.Overview&&calabarzonPinBtn&&calabarzonPinBtn.gameObject.activeInHierarchy){var art=calabarzonPinBtn.transform.Find("PinArtwork");target=(RectTransform)(art?art:calabarzonPinBtn.transform);}
        else if(State==ViewState.Preview&&selectRecipeBtn&&selectRecipeBtn.gameObject.activeInHierarchy)target=(RectTransform)selectRecipeBtn.transform;
        else if(State==ViewState.Trivia&&trivia&&trivia.ProceedButton&&trivia.ProceedButton.gameObject.activeInHierarchy)target=(RectTransform)trivia.ProceedButton.transform;
        if(target==null){mapHand.Hide();return;}
        Vector2 handAt=(Vector2)root.InverseTransformPoint(target.position)+(State==ViewState.Preview?new Vector2(96,-18):Vector2.zero);
        mapHand.Show(HandGuide.Motion.Tap,handAt);
    }
    private RectTransform provincePin;
    // Points at the chosen province on the CALABARZON map (positions are fractions of the map art) and bobs up and down.
    private void ShowProvincePin(string province)
    {
        if(!provincePin)
        {
            provincePin=PrototypeUI.Rect("ProvincePin",map,0,0,150,190);provincePin.pivot=new Vector2(.5f,0);
            if(regionPin){Image art=provincePin.gameObject.AddComponent<Image>();art.sprite=regionPin;art.preserveAspect=true;art.raycastTarget=false;}
            provincePin.gameObject.AddComponent<PinBounce>();
        }
        Vector2 at=province=="Quezon"?new Vector2(.70f,.38f):new Vector2(.305f,.43f);
        provincePin.anchorMin=provincePin.anchorMax=at;provincePin.anchoredPosition=Vector2.zero;provincePin.gameObject.SetActive(true);provincePin.SetAsLastSibling();
    }
    private void FitMap()
    {
        if(!mapImage.sprite)return;
        float ratio=mapImage.sprite.rect.width/mapImage.sprite.rect.height;
        float width=Mathf.Max(left.sizeDelta.x,left.sizeDelta.y*ratio);
        map.sizeDelta=new Vector2(width,width/ratio);
        float overflow=width-left.sizeDelta.x;
        map.anchoredPosition=new Vector2(overflow*(trivia.SelectedProvince=="Quezon"?-.5f:.3f),0);
    }
    private void OnApplicationPause(bool value){suspended=value;}
    private void OnApplicationFocus(bool value){if(value)suspended=false;}
    private void OnDisable(){if(transition!=null)StopCoroutine(transition);transition=null;}
    private void OnDestroy()
    {
        if(croppedRecipe)Destroy(croppedRecipe);
        if(calabarzonPinBtn)calabarzonPinBtn.onClick.RemoveListener(FocusRegion);
        if(selectRecipeBtn)selectRecipeBtn.onClick.RemoveListener(SelectRecipe);
        if(backToOverviewBtn)backToOverviewBtn.onClick.RemoveListener(ResetMapZoom);
    }
}

// Gentle up-and-down bounce for the province pin.
public sealed class PinBounce : MonoBehaviour
{
    private RectTransform rect;
    private void Awake(){rect=(RectTransform)transform;}
    private void Update(){rect.anchoredPosition=new Vector2(0,Mathf.Abs(Mathf.Sin(Time.unscaledTime*3.2f))*30f);}
}
