using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Kitchen presentation and pointer bindings only; rules live in CookingAttempt.
public sealed class CookingStageView : MonoBehaviour
{
    private RectTransform safe, design, pausePanel, board;
    private TMP_Text phaseText,timerText,objectiveText,feedbackText,heatText,potText,ingredientText;
    private TMP_InputField startingAlias;
    private Button knifeButton,spoonButton,plateButton,stirButton;
    private Button[] pantryButtons,potButtons;
    private IngredientDrag[] ingredientDrags;
    private PreparationLessonView preparationView;
    private CookingFocusView focusView;
    private Button adjustHeat,inspectPot;
    private RecipePlan recipePlan;
    private Slider flame;
    private Image guide, flameVisual;
    private Image potBody, boardIngredient,potContents;
    private Image garlicCutPieces, turmericCutPieces;
    private Image otherCutPieces,rawMeatBoard;
    private float cutFeedbackStarted=-100;
    private KitchenArt art;
    private TMP_Text traceHint;
    private Material readableText;
    private RectTransform preparedTray, kitchenScene, closeupScene, modePanel, feedbackGroup, heatGroup, stoveControls;
    private Image knifeBlade;
    private KitchenCueGraphic slicedPieces;
    private KitchenCueGraphic steam,bubbles;
    private StoveFlameGraphic stoveFlame;
    private VesselContents potFood;
    private RectTransform[] dragItems;
    // Pilot-test additions: recipe steps panel, beginner tips, demo hands, sandok and plate, wrong-order card.
    private RecipeStepsPanel steps;
    private TutorialCoach coach;
    private HandGuide cookHand,cutHand;
    private SandokTool sandok;
    private RectTransform sandokRect,plateRect,wrongCard;
    private PlateGraphic plate;
    private Image platedFood;
    private TMP_Text wrongText;
    private int lastWrong;
    private float wrongUntil;
    private bool stirPenaltyThisDrag;
    public bool TutorialBlocking=>coach!=null&&coach.Blocking;


    private TMP_Text closeupTitle, clockLabel, modeNote;
    private Button startCooking;
    private KitchenCueGraphic stoveGlow;
    private SandokGraphic sandokArt;
    private Image sandokScoop, simmerLid;
    private Button simmerLidBtn;
    private bool scoopedForPlate;
    private const float StoveBurnerX=287f, PotY=48f;
    private float stirWiggleUntil;
    private Button skipWaitBtn;
    private RectTransform startMarker, finishMarker;
    private TMP_Text guideStart, guideEnd, flameLegend;
    private RectTransform settingsPanel, settingsContent;
    private TMP_Text skipToggleLabel;
    private readonly KitchenCueGraphic[] ingredientHalos=new KitchenCueGraphic[4];
    private readonly TMP_Text[] ingredientLabels=new TMP_Text[4];
    private string[] pantryIds;

    private int lastAccepted=-1,lastPreparation=-1;
    private float feedbackUntil;
    private string lastMessage;
    private ChoppingSurface chopping;
    private Rect lastSafe;
    private Vector2Int lastSize;

    private CookingPhase displayedPhase=(CookingPhase)(-1);
    private bool paused,choosingMode;
    private CookingAttempt attempt;
    private TMP_FontAsset fontAsset;
    private TMP_Text identityText;
    public event Action<string> ActionRequested;
    public event Action<bool> ModeRequested;
    public event Action<float> FlameChanged;
    public event Action<double> CutRequested;
    public RectTransform Design => design;
    public string StartingAlias => startingAlias.text;
    public void SetModeFeedback(string message){modeNote.text=message;}
    public void SetIdentity(string uid){identityText.text=string.IsNullOrEmpty(uid)?"Connecting...":"Chef: "+(ChefAccessSession.DisplayName??"Chef");}
    public void SetFlame(float value){flame.SetValueWithoutNotify(value);}
    public void ShowMode(bool value){modePanel.gameObject.SetActive(value);if(value)pausePanel.gameObject.SetActive(false);Fit();}
    public void OpenStove(){focusView.OpenHeat();}
    public void ShowPause(bool value){chopping.CancelStroke();preparationView.Cancel();focusView.Cancel();pausePanel.gameObject.SetActive(value&&!modePanel.gameObject.activeSelf);if(!value&&settingsPanel)settingsPanel.gameObject.SetActive(false);}
    public void ShowSettings(bool value){if(value)ActionRequested?.Invoke("pause");if(settingsPanel)settingsPanel.gameObject.SetActive(value&&!modePanel.gameObject.activeSelf);}
    public void ShowTerminal(){pausePanel.gameObject.SetActive(false);flame.SetValueWithoutNotify(0);Fit();}
    public void FitIfNeeded(){if(lastSafe!=Screen.safeArea||lastSize!=new Vector2Int(Screen.width,Screen.height))Fit();}
    public void Initialize(CookingAttempt model,TMP_FontAsset font){attempt=model;fontAsset=font;PrototypeUI.Font=font;BuildView();Fit();}
    public void ApplyTextStyle(Transform parent){foreach(TMP_Text text in parent.GetComponentsInChildren<TMP_Text>(true))text.fontSharedMaterial=readableText;}
    private static readonly Color Parchment=new Color(1,.94f,.78f);
    private static readonly Color Wood=new Color(.24f,.115f,.055f);
    private static readonly Color HeaderCream=new Color(.24f,.11f,.05f); // manuscript header/footer brown (#3D1C0D)
    private RectTransform headerRoot,headerInner,footerRoot,footerInner,pauseContent;
    public TMP_Text Label(string name,Transform parent,string value,float x,float y,float w,float h,int size=28)
    {
        PrototypeUI.Panel(name+"Shadow",parent,x,y-3,w+8,h+6,new Color(.12f,.065f,.03f,.8f)).raycastTarget=false;
        PrototypeUI.Panel(name+"Wood",parent,x,y,w,h,Wood).raycastTarget=false;
        TMP_Text text=PrototypeUI.Text(name,parent,value,x,y,w-16,h-4,size);text.color=Parchment;text.fontStyle=FontStyles.Bold;return text;
    }
    public Button ActionButton(string name,Transform parent,string value,float x,float y,float w,float h,UnityEngine.Events.UnityAction action)
    {
        Button b=PrototypeUI.Button(name,parent,value,x,y,w,h,action);b.image.sprite=art.Slice("board");b.image.type=Image.Type.Simple;b.image.color=Color.white;
        var edge=b.GetComponent<Outline>();if(edge)UnityEngine.Object.Destroy(edge);
        var text=b.GetComponentInChildren<TMP_Text>();text.fontStyle=FontStyles.Bold;text.color=Wood;text.fontSize=27;return b;
    }
    private KitchenCueGraphic Halo(string name,Transform parent,float x,float y,float w,float h)
    {
        var ring=PrototypeUI.Rect(name,parent,x,y,w,h).gameObject.AddComponent<KitchenCueGraphic>();ring.color=new Color(1,.83f,.30f);ring.raycastTarget=false;return ring;
    }
    private static void Bare(Transform parent,string name){Transform shadow=parent.Find(name+"Shadow"),wood=parent.Find(name+"Wood");if(shadow)shadow.gameObject.SetActive(false);if(wood)wood.gameObject.SetActive(false);}
    private void BuildView()
    {
        art=GetComponent<KitchenArt>();recipePlan=GameSessionState.SelectedRecipe;pantryIds=recipePlan.Pantry;
        GameObject go=new GameObject("KitchenCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        Canvas canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
        Image backdrop=PrototypeUI.Panel("KitchenBackdrop",canvas.transform,0,0,1920,1080,Wood);backdrop.rectTransform.anchorMin=Vector2.zero;backdrop.rectTransform.anchorMax=Vector2.one;backdrop.rectTransform.sizeDelta=Vector2.zero;backdrop.raycastTarget=false;
        backdrop.sprite=art.Environment;backdrop.color=new Color(.55f,.45f,.38f);backdrop.rectTransform.anchorMin=backdrop.rectTransform.anchorMax=new Vector2(.5f,.5f);var env=backdrop.gameObject.AddComponent<AspectRatioFitter>();env.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;env.aspectRatio=1.8f;
        safe=PrototypeUI.Rect("SafeAreaRoot",canvas.transform,0,0,0,0);
        design=PrototypeUI.Rect("KitchenDesign",safe,0,0,1800,1000);
        kitchenScene=PrototypeUI.Rect("KitchenStations",design,0,0,1800,1000);
        art.Draw("StoryboardKitchen",kitchenScene,art.Environment,0,0,1800,1000,false);
        Label("PrepStation",kitchenScene,"PREP STATION",-425,-330,470,65,32).transform.parent.Find("PrepStation").gameObject.SetActive(false);Bare(kitchenScene,"PrepStation");
        Label("CookingStation",kitchenScene,"COOKING STATION",405,-390,470,60,28).gameObject.SetActive(false);Bare(kitchenScene,"CookingStation");
        Label("RecipeHeading",kitchenScene,"HERITAGE RECIPE",735,342,270,65,27);
        var recipeCard=PrototypeUI.Rect("RecipeCard",kitchenScene,735,145,255,325);
        recipeCard.gameObject.AddComponent<RecipeCardFrameGraphic>().raycastTarget=false;
        art.Draw("RecipeGoal",recipeCard,art.DishSprite(recipePlan),0,35,230,185);
        var dishName=PrototypeUI.Text("RecipeDishName",recipeCard,recipePlan.Dish,0,-100,225,85,24);dishName.color=Wood;dishName.fontStyle=FontStyles.Bold;
        Label("RecipeRegion",kitchenScene,recipePlan.Province+" / CALABARZON",735,-45,280,45,20);
        pantryButtons=new Button[4];float[] px={-500,-345,-190,-35},py={75,75,75,75};
        string[] labels=Array.ConvertAll(pantryIds,RecipePlan.Name);
        for(int i=0;i<4;i++)
        {
            int index=i;string id=pantryIds[i];float w=148,h=110;
            pantryButtons[i]=PrototypeUI.Button("Gather_"+id,kitchenScene,"",px[i],py[i],w+14,h+55,()=>{ActionRequested?.Invoke("gather:"+id);});
            pantryButtons[i].image.color=Color.clear;pantryButtons[i].transition=Selectable.Transition.None;
            ingredientHalos[i]=Halo("Halo_"+id,pantryButtons[i].transform,0,0,w+25,h+28);
            art.Draw("Ingredient_"+id,pantryButtons[i].transform,art.IngredientSprite(id,false),0,5,w,h);
            ingredientLabels[i]=Label("Label_"+id,pantryButtons[i].transform,labels[i],0,-h*.5f-26,w+12,48,19);ingredientLabels[i].enableAutoSizing=true;ingredientLabels[i].fontSizeMin=13;ingredientLabels[i].fontSizeMax=19;
        }
        var overviewBoard=art.Draw("OverviewBoard",kitchenScene,art.Slice("board"),-400,-140,400,205);
        preparedTray=PrototypeUI.Rect("PreparedTray",overviewBoard.transform,0,0,350,100);
        art.Draw("PreparedFirst",preparedTray,art.IngredientSprite(pantryIds[0],true),-100,0,150,100);art.Draw("PreparedSecond",preparedTray,art.IngredientSprite(pantryIds[1],true),30,0,150,100);
        knifeButton=PrototypeUI.Button("Knife",kitchenScene,"",-400,-130,380,175,()=>{ActionRequested?.Invoke("knife");});knifeButton.image.color=Color.clear;knifeButton.transition=Selectable.Transition.None;
        art.Draw("KnifeOnBoard",knifeButton.transform,art.Knife,0,0,300,150);
        Label("KnifeLabel",knifeButton.transform,"KNIFE",0,-115,160,44,23);
        var knifeDrag=knifeButton.gameObject.AddComponent<KnifeTool>();knifeDrag.Board=overviewBoard.rectTransform;knifeDrag.CanSelect=()=>!paused&&!choosingMode&&attempt.Phase==CookingPhase.Gather;knifeDrag.Selected=()=>{ActionRequested?.Invoke("knife");};
        spoonButton=ActionButton("Spoon",kitchenScene,"Spoon",-560,-330,130,60,()=>{ActionRequested?.Invoke("spoon");});
        potBody=art.Draw("PotBody",kitchenScene,art.Slice("pot"),StoveBurnerX,PotY,370,285);
        potContents=art.Draw("OverviewPotContents",kitchenScene,null,StoveBurnerX,PotY+50,190,90);potContents.gameObject.SetActive(false);potFood=new VesselContents(kitchenScene,"OverviewVesselContents",art,StoveBurnerX,PotY+50,190,90);
        steam=PrototypeUI.Rect("Steam",kitchenScene,StoveBurnerX,PotY+115,120,100).gameObject.AddComponent<KitchenCueGraphic>();steam.Steam=true;steam.raycastTarget=false;
        simmerLid=art.Draw("SimmerLid",kitchenScene,art.LidSprite(recipePlan),StoveBurnerX,110,290,180);simmerLid.raycastTarget=true;
        if(!simmerLid.sprite){simmerLid.enabled=false;simmerLid.gameObject.AddComponent<PotLidGraphic>().raycastTarget=true;}
        simmerLidBtn=simmerLid.gameObject.AddComponent<Button>();simmerLidBtn.transition=Selectable.Transition.ColorTint;simmerLidBtn.onClick.AddListener(()=>ActionRequested?.Invoke("lid"));
        simmerLid.gameObject.SetActive(false);simmerLid.transform.SetSiblingIndex(steam.transform.GetSiblingIndex());
        bubbles=PrototypeUI.Rect("SimmerBubbles",kitchenScene,StoveBurnerX,PotY+55,170,70).gameObject.AddComponent<KitchenCueGraphic>();bubbles.Boiling=true;bubbles.raycastTarget=false;
        flameVisual=PrototypeUI.Panel("Flame",kitchenScene,StoveBurnerX,-74,135,12,new Color(1,.48f,.12f));flameVisual.raycastTarget=false;flameVisual.transform.SetSiblingIndex(potBody.transform.GetSiblingIndex());flameVisual.enabled=false;
        stoveFlame=PrototypeUI.Rect("StoveFlame",kitchenScene,StoveBurnerX,-92,230,52).gameObject.AddComponent<StoveFlameGraphic>();stoveFlame.Size=.6f;stoveFlame.raycastTarget=false;stoveFlame.transform.SetSiblingIndex(potBody.transform.GetSiblingIndex());
        heatGroup=PrototypeUI.Rect("HeatGroup",kitchenScene,StoveBurnerX,235,380,75);heatText=Label("Heat",heatGroup,"",0,0,420,80,28);
        potText=Label("PotState",kitchenScene,"",StoveBurnerX,-146,440,66,27);potText.enableAutoSizing=true;potText.fontSizeMin=16;potText.fontSizeMax=27;
        skipWaitBtn=ActionButton("SkipWaitButton",kitchenScene,"Skip wait",StoveBurnerX,-202,230,52,()=>ActionRequested?.Invoke("skip_wait"));skipWaitBtn.gameObject.SetActive(false);
        stoveControls=PrototypeUI.Rect("StoveControls",kitchenScene,0,0,1800,1000);
        flame=PrototypeUI.HeatSlider(stoveControls,310,-225,360);
        flame.handleRect.parent.GetComponent<RectTransform>().sizeDelta=new Vector2(324,38);flame.handleRect.sizeDelta=new Vector2(40,0);
        flame.handleRect.GetComponent<Image>().enabled=false;var dial=PrototypeUI.Rect("HeatDial",flame.handleRect,0,0,40,38).gameObject.AddComponent<KitchenCueGraphic>();dial.Dial=true;flame.targetGraphic=dial;flame.onValueChanged.AddListener(value=>{FlameChanged?.Invoke(value);});
        Label("FlameLegend",stoveControls,"OFF   LOW   MEDIUM   HIGH",310,-274,470,38,24);
        potButtons=new Button[0];
        focusView=gameObject.AddComponent<CookingFocusView>();focusView.Initialize(design,art,a=>ActionRequested?.Invoke(a),v=>{SetFlame(v);FlameChanged?.Invoke(v);});
        ingredientDrags=new IngredientDrag[recipePlan.Additions.Length];dragItems=new RectTransform[recipePlan.Additions.Length];
        for(int i=0;i<recipePlan.Additions.Length;i++)
        {
            string id=recipePlan.Additions[i];int index=i;
            var item=art.Draw("Drag_"+id,kitchenScene,art.IngredientSprite(id,true),0,0,120,90);item.raycastTarget=true;dragItems[i]=item.rectTransform;
            Label("DragLabel_"+id,item.transform,(i+1)+". "+RecipePlan.Name(id),0,-66,158,34,17);
            var drag=item.gameObject.AddComponent<IngredientDrag>();ingredientDrags[i]=drag;drag.Target=focusView.DropTarget;
            drag.CanDrag=()=>!paused&&!choosingMode&&!attempt.Terminal&&attempt.Phase>=CookingPhase.Garlic&&attempt.Phase<CookingPhase.Plate&&Array.IndexOf(recipePlan.Additions,id)>=attempt.AdditionIndex;
            // During a drag the owner is busy; release validation checks the session instead.
            drag.Begin=()=>focusView.BeginIngredient(id);drag.End=(ok,point)=>focusView.EndIngredient(id,ok,point);
        }
        adjustHeat=ActionButton("AdjustHeat",kitchenScene,"Adjust heat",310,-218,340,68,()=>focusView.OpenHeat());
        flameLegend=Label("FlameLegend",kitchenScene,"OFF   LOW   MEDIUM   HIGH",310,-276,470,36,21);
        Bare(kitchenScene,"FlameLegend");
        stoveGlow=Halo("StoveGlow",kitchenScene,StoveBurnerX,PotY-20,500,320);stoveGlow.gameObject.AddComponent<GlowPulse>();stoveGlow.gameObject.SetActive(false);
        inspectPot=ActionButton("InspectContainer",kitchenScene,"Inspect cooking",StoveBurnerX,PotY-20,440,300,()=>focusView.OpenHeat());inspectPot.image.color=Color.clear;inspectPot.GetComponentInChildren<TMP_Text>().text="";inspectPot.transform.SetSiblingIndex(potBody.transform.GetSiblingIndex()+1);
        stirButton=ActionButton("Stir",kitchenScene,"Stir",205,-315,185,65,()=>{ActionRequested?.Invoke("stir");});
        plateButton=ActionButton("Plate",kitchenScene,"Plate dish",480,-315,250,65,()=>{ActionRequested?.Invoke("plate");});
        startCooking=ActionButton("StartCooking",kitchenScene,"Turn on the stove",-415,-240,420,75,()=>{ActionRequested?.Invoke("warm");});
        plate=PrototypeUI.Rect("ServingPlate",kitchenScene,540,-330,230,96).gameObject.AddComponent<PlateGraphic>();plate.raycastTarget=false;plateRect=plate.rectTransform;
        platedFood=art.Draw("PlatedFood",plateRect,art.DishSprite(recipePlan),0,14,170,90);platedFood.gameObject.SetActive(false);
        Label("PlateLabel",kitchenScene,"PLATE",540,-402,170,42,24);
        sandokRect=PrototypeUI.Rect("Sandok",kitchenScene,210,-335,250,74);sandokRect.gameObject.AddComponent<CanvasGroup>();
        sandokArt=sandokRect.gameObject.AddComponent<SandokGraphic>();sandokArt.raycastTarget=true;
        sandokScoop=art.Draw("SandokScoop",sandokRect,art.ScoopSprite(recipePlan),-84,6,74,56);sandokScoop.gameObject.SetActive(false);
        Label("SandokLabel",kitchenScene,"SANDOK",210,-402,170,42,24);
        sandok=sandokRect.gameObject.AddComponent<SandokTool>();sandok.Pot=potBody.rectTransform;sandok.Plate=plateRect;sandok.GhostParent=design;
        sandok.RestingAngle=0f;
        sandok.CanUse=()=>!paused&&!choosingMode&&attempt!=null&&!attempt.Terminal&&attempt.Phase>=CookingPhase.Garlic&&!focusView.Busy&&!TutorialBlocking;
        sandok.CanStir=()=>attempt!=null&&attempt.CanStirNow;
        sandok.Serving=()=>attempt!=null&&attempt.Phase==CookingPhase.Plate;
        sandok.StirVisual=()=>{stirWiggleUntil=Time.unscaledTime+.35f;};
        sandok.BlockedStir=()=>{ActionRequested?.Invoke("stir");};
        sandok.ScoopPicked=()=>{scoopedForPlate=true;SavorAudio.Play("SfxPots",.55f);Render(attempt,paused,choosingMode);};
        sandok.NeedScoopFirst=()=>{ShowToast("Scoop "+recipePlan.Dish+" from the "+recipePlan.Container.ToLowerInvariant()+" first!");};
        sandok.Stirred=()=>
        {
            if(attempt.Phase==CookingPhase.Simmer&&!recipePlan.StirAllowed){if(stirPenaltyThisDrag)return;stirPenaltyThisDrag=true;}
            stirWiggleUntil=Time.unscaledTime+.55f;
            ActionRequested?.Invoke("stir");
        };
        sandok.Released=onPlate=>{if(onPlate)ActionRequested?.Invoke("plate");};
        SandokTool.Grabbed+=OnSandokGrabbed;
        closeupScene=PrototypeUI.Rect("ChoppingCloseup",design,0,0,1800,1000);
        PrototypeUI.Panel("ChoppingEdgeFill",closeupScene,0,0,5000,5000,new Color(.20f,.10f,.045f)).raycastTarget=false;
        art.Draw("ChoppingBackground",closeupScene,art.Closeup,0,0,1800,1000,false);
        closeupTitle=Label("CloseupTitle",closeupScene,"",0,270,940,75,36);
        board=PrototypeUI.Panel("CuttingBoard",closeupScene,0,-35,950,420,Color.clear).rectTransform;
        rawMeatBoard=art.Draw("SeparateRawMeatBoard",board,art.Slice("board"),0,0,950,420);rawMeatBoard.color=new Color(1,.75f,.72f);rawMeatBoard.gameObject.SetActive(false);
        chopping=board.gameObject.AddComponent<ChoppingSurface>();chopping.CanCut=()=>!paused&&!choosingMode&&attempt.Phase==CookingPhase.Chop&&attempt.Preparation.Current!=null&&attempt.Preparation.Current.IsCut;chopping.AcceptedCuts=()=>attempt.Cuts;chopping.Completed=accuracy=>{CutRequested?.Invoke(accuracy);};
        boardIngredient=art.Draw("BoardIngredient",board,art.Slice("garlic"),0,0,380,260);boardIngredient.type=Image.Type.Filled;boardIngredient.fillMethod=Image.FillMethod.Horizontal;boardIngredient.fillOrigin=(int)Image.OriginHorizontal.Right;
        var piecesRect=PrototypeUI.Rect("ChoppedPieces",board,-255,-120,200,85);slicedPieces=piecesRect.gameObject.AddComponent<KitchenCueGraphic>();slicedPieces.Ring=false;slicedPieces.raycastTarget=false;
        garlicCutPieces=art.Draw("GarlicCutPieces",board,art.PreparedGarlic,-280,-125,260,160);garlicCutPieces.gameObject.SetActive(false);
        turmericCutPieces=art.Draw("TurmericCutPieces",board,art.PreparedTurmeric,280,-125,260,160);turmericCutPieces.gameObject.SetActive(false);
        otherCutPieces=art.Draw("OtherCutPieces",board,null,-280,-125,260,160);otherCutPieces.gameObject.SetActive(false);
        guide=PrototypeUI.Panel("CutGuide",board,0,0,5,252,new Color(.38f,.95f,.56f));guide.raycastTarget=false;
        startMarker=(RectTransform)Halo("StartMarker",guide.transform,0,126,42,42).transform;finishMarker=(RectTransform)Halo("FinishMarker",guide.transform,0,-126,42,42).transform;
        guideStart=Label("GuideStart",guide.transform,"START",-100,126,130,42,23);guideEnd=Label("GuideEnd",guide.transform,"FINISH",-100,-126,130,42,23);
        knifeBlade=art.Draw("ActiveKnife",board,art.Knife,0,0,280,170);
        chopping.StrokeMoved=p=>{knifeBlade.rectTransform.anchoredPosition=p+new Vector2(80,-70);};
        chopping.StrokeActive=active=>{if(!active&&attempt!=null)ResetKnife();};
        preparationView=new PreparationLessonView(closeupScene,design,art,a=>ActionRequested?.Invoke(a));
        ingredientText=Label("CutProgress",closeupScene,"",0,-325,740,60,30);
        traceHint=Label("TraceHint",closeupScene,"",0,-385,1220,50,26);
        // Full-width header pinned to the top edge of the safe area, and full-width footer pinned to the bottom edge.
        headerRoot=PrototypeUI.Rect("HeaderRoot",safe,0,0,0,116);headerRoot.anchorMin=new Vector2(0,1);headerRoot.anchorMax=new Vector2(1,1);headerRoot.pivot=new Vector2(.5f,1);headerRoot.anchoredPosition=Vector2.zero;
        var hBg=PrototypeUI.Panel("HeaderBar",headerRoot,0,0,0,0,HeaderCream);hBg.raycastTarget=false;hBg.rectTransform.anchorMin=Vector2.zero;hBg.rectTransform.anchorMax=Vector2.one;hBg.rectTransform.offsetMin=hBg.rectTransform.offsetMax=Vector2.zero;
        var hEdge=PrototypeUI.Panel("HeaderBarEdge",headerRoot,0,0,0,5,new Color(.93f,.74f,.38f));hEdge.raycastTarget=false;hEdge.rectTransform.anchorMin=new Vector2(0,0);hEdge.rectTransform.anchorMax=new Vector2(1,0);hEdge.rectTransform.pivot=new Vector2(.5f,0);hEdge.rectTransform.anchoredPosition=Vector2.zero;hEdge.rectTransform.sizeDelta=new Vector2(0,5);
        headerInner=PrototypeUI.Rect("HeaderInner",headerRoot,0,0,1800,116);

        footerRoot=PrototypeUI.Rect("FooterRoot",safe,0,0,0,74);footerRoot.anchorMin=new Vector2(0,0);footerRoot.anchorMax=new Vector2(1,0);footerRoot.pivot=new Vector2(.5f,0);footerRoot.anchoredPosition=Vector2.zero;
        var fBg=PrototypeUI.Panel("FooterBar",footerRoot,0,0,0,0,HeaderCream);fBg.raycastTarget=false;fBg.rectTransform.anchorMin=Vector2.zero;fBg.rectTransform.anchorMax=Vector2.one;fBg.rectTransform.offsetMin=fBg.rectTransform.offsetMax=Vector2.zero;
        var fEdge=PrototypeUI.Panel("FooterBarEdge",footerRoot,0,0,0,5,new Color(.93f,.74f,.38f));fEdge.raycastTarget=false;fEdge.rectTransform.anchorMin=new Vector2(0,1);fEdge.rectTransform.anchorMax=new Vector2(1,1);fEdge.rectTransform.pivot=new Vector2(.5f,1);fEdge.rectTransform.anchoredPosition=Vector2.zero;fEdge.rectTransform.sizeDelta=new Vector2(0,5);
        footerInner=PrototypeUI.Rect("FooterInner",footerRoot,0,0,1800,74);

        Label("KitchenBrand",headerInner,"SAVORPINOY",-640,12,450,64,38);
        phaseText=Label("Phase",headerInner,"",0,4,560,64,34);
        clockLabel=Label("ClockLabel",headerInner,"",420,34,280,32,18);
        timerText=Label("Timer",headerInner,"",420,-10,280,58,38);
        identityText=Label("AuthenticatedUid",headerInner,"Connecting...",-640,-34,460,32,18);
        var settingsBtn=ActionButton("SettingsButton",headerInner,"",690,0,82,76,()=>ShowSettings(true));
        var gear=PrototypeUI.Rect("GearIcon",settingsBtn.transform,0,0,46,46).gameObject.AddComponent<GearGraphic>();gear.color=Wood;gear.raycastTarget=false;
        var pauseBtn=ActionButton("PauseButton",headerInner,"",790,0,82,76,()=>ActionRequested?.Invoke("pause"));
        PrototypeUI.Panel("PauseBarLeft",pauseBtn.transform,-11,0,12,36,Wood).raycastTarget=false;PrototypeUI.Panel("PauseBarRight",pauseBtn.transform,11,0,12,36,Wood).raycastTarget=false;
        objectiveText=Label("Objective",footerInner,"",0,0,1740,64,32);objectiveText.enableAutoSizing=true;objectiveText.fontSizeMin=20;objectiveText.fontSizeMax=32;
        foreach(string plank in new[]{"KitchenBrand","Phase","ClockLabel","Timer","AuthenticatedUid"})Bare(headerInner,plank);
        Bare(footerInner,"Objective");
        // The lesson title sits on the parchment lesson card; cut progress and the drag hint now live in the footer.
        Bare(closeupScene,"CloseupTitle");Bare(closeupScene,"CutProgress");Bare(closeupScene,"TraceHint");
        ingredientText.gameObject.SetActive(false);traceHint.gameObject.SetActive(false);
        closeupTitle.transform.SetAsLastSibling();closeupTitle.rectTransform.anchoredPosition=new Vector2(0,274);closeupTitle.color=Wood;closeupTitle.fontSize=38;
        feedbackGroup=PrototypeUI.Rect("FeedbackToast",design,0,280,1090,70);feedbackText=Label("Feedback",feedbackGroup,"",0,0,1090,70,26);
        cookHand=HandGuide.Create("CookingHandGuide",kitchenScene);
        cutHand=HandGuide.Create("CuttingHandGuide",board);
        BuildWrongCard();
        focusView.transform.SetAsLastSibling();BuildPause();BuildSettings();BuildMode();
        coach=new TutorialCoach(design,(n,parent,label,x,y,w,h,act)=>ActionButton(n,parent,label,x,y,w,h,act));
        steps=new RecipeStepsPanel(safe,recipePlan);steps.Toggled+=Fit;headerRoot.SetAsLastSibling();footerRoot.SetAsLastSibling();pausePanel.SetAsLastSibling();settingsPanel.SetAsLastSibling();
        readableText=new Material(fontAsset.material);readableText.SetFloat("_OutlineWidth",0);readableText.SetFloat("_FaceDilate",0);readableText.DisableKeyword("UNDERLAY_ON");
        foreach(TMP_Text text in design.GetComponentsInChildren<TMP_Text>(true))text.fontSharedMaterial=readableText;
        ApplyTextStyle(headerRoot);ApplyTextStyle(footerRoot);ApplyTextStyle(pausePanel);ApplyTextStyle(settingsPanel);
    }
    private void BuildMode()
    {
        modePanel=PrototypeUI.Panel("ChooseLearningMode",design,0,0,5000,5000,new Color(.16f,.08f,.035f,1f)).rectTransform;
        PrototypeUI.Panel("WelcomeBorderOuter",modePanel,0,330,1290,150,new Color(.93f,.74f,.38f)).raycastTarget=false;
        PrototypeUI.Panel("WelcomeBorderInner",modePanel,0,330,1270,130,new Color(.20f,.10f,.04f)).raycastTarget=false;
        Label("Welcome",modePanel,"LET'S MAKE "+recipePlan.Dish.ToUpperInvariant(),0,330,1200,100,46);
        TMP_Text intro=PrototypeUI.Text("ModeIntro",modePanel,"Choose how you want to play. Pick Guided practice for step-by-step tips and hand guides.",0,212,1240,64,26);intro.color=Parchment;intro.enableAutoSizing=true;intro.fontSizeMin=18;intro.fontSizeMax=26;
        startingAlias=PrototypeUI.Input("StartingChefAlias",modePanel,0,138,520,58);startingAlias.text=ChefAccessSession.DisplayName??PlayerPrefs.GetString("SavorPinoy.ChefAlias","Chef");startingAlias.interactable=false;
        var aliasColors=startingAlias.colors;aliasColors.disabledColor=new Color(1f,.96f,.84f,1f);startingAlias.colors=aliasColors;
        var aliasEdge=startingAlias.gameObject.AddComponent<Outline>();aliasEdge.effectColor=new Color(.93f,.74f,.38f);aliasEdge.effectDistance=new Vector2(3,-3);
        startingAlias.textComponent.color=Wood;startingAlias.textComponent.fontStyle=FontStyles.Bold;
        ModeCard(-345,new Color(.18f,.55f,.25f));ModeCard(345,new Color(.75f,.22f,.12f));
        ActionButton("GuidedPractice",modePanel,"Guided practice",-345,-30,560,100,()=>ModeRequested?.Invoke(false));
        ActionButton("TimedChallenge",modePanel,"Timed challenge",345,-30,560,100,()=>ModeRequested?.Invoke(true));
        var practice=PrototypeUI.Text("PracticeInfo",modePanel,"BEST FOR BEGINNERS\nNo time limit.\nLearn each step at your own pace.",-345,-190,560,170,27);practice.color=Wood;practice.fontStyle=FontStyles.Bold;
        var challenge=PrototypeUI.Text("ChallengeInfo",modePanel,"FOR A CHALLENGE\n4 minutes to prepare,\nthen a cooking countdown.\nYour score is ranked.",345,-190,560,170,27);challenge.color=Wood;challenge.fontStyle=FontStyles.Bold;
        modeNote=PrototypeUI.Text("ModeNote",modePanel,"Your trivia reward is kept in both modes. Only Timed challenge scores are ranked.",0,-375,1450,60,25);modeNote.color=Parchment;
    }
    private void ModeCard(float x,Color accent)
    {
        PrototypeUI.Panel("ModeCardEdge",modePanel,x,-125,640,400,new Color(.93f,.74f,.38f)).raycastTarget=false;
        PrototypeUI.Panel("ModeCard",modePanel,x,-125,622,382,new Color(1f,.95f,.84f)).raycastTarget=false;
        PrototypeUI.Panel("ModeCardAccent",modePanel,x,59,622,14,accent).raycastTarget=false;
    }
    private void BuildWrongCard()
    {
        wrongCard=PrototypeUI.Panel("WrongOrderCard",design,0,120,1060,250,new Color(.93f,.74f,.38f)).rectTransform;
        PrototypeUI.Panel("WrongOrderInner",wrongCard,0,0,1044,234,new Color(1,.95f,.80f)).raycastTarget=false;
        var head=PrototypeUI.Text("WrongOrderTitle",wrongCard,"WAIT! NOT YET",0,78,980,56,36);head.color=new Color(.70f,.13f,.10f);head.fontStyle=FontStyles.Bold;
        wrongText=PrototypeUI.Text("WrongOrderText",wrongCard,"",0,8,980,80,27);wrongText.color=Wood;wrongText.fontStyle=FontStyles.Bold;
        ActionButton("WrongOrderOk",wrongCard,"OK, I'll follow the steps",0,-78,460,70,()=>{wrongUntil=0;wrongCard.gameObject.SetActive(false);});
        wrongCard.gameObject.SetActive(false);
    }
    private void OnSandokGrabbed(){stirPenaltyThisDrag=false;}
    // Stirring shakes and turns the food in the pan so the player sees it mixing.
    private void LateUpdate()
    {
        if(potFood==null||potFood.Root==null)return;
        potFood.TickFade(Time.unscaledDeltaTime);
        var r=potFood.Root;
        if(Time.unscaledTime<stirWiggleUntil)
        {
            float t=Time.unscaledTime;
            r.localRotation=Quaternion.Euler(0,0,Mathf.Sin(t*14f)*7f);
            r.localScale=new Vector3(1+Mathf.Sin(t*1.3f)*.04f,1-Mathf.Sin(t*1.3f)*.03f,1);
            potFood.Stir(t);
        }
        else if(r.localRotation!=Quaternion.identity||r.localScale!=Vector3.one)
        {
            r.localRotation=Quaternion.identity;r.localScale=Vector3.one;
            potFood.ResetStir();
        }
    }
    private void ResetKnife()
    {
        if(!knifeBlade||!board)return;float x=(.3f+.2f*(attempt.Cuts%3)-.5f)*board.rect.width;
        knifeBlade.rectTransform.anchoredPosition=new Vector2(x+80,board.rect.height*.3f-70);
    }
    private void Panel(string name,float x,float y,float w,float h){PrototypeUI.Panel(name,design,x,y,w,h,new Color(.97f,.91f,.77f)).raycastTarget=false;}
    private void BuildPause()
    {
        // Full-screen dim (stretched over the whole canvas) with the pause card on top, scaled like the kitchen.
        pausePanel=PrototypeUI.Rect("PauseOverlay",safe,0,0,0,0);pausePanel.anchorMin=Vector2.zero;pausePanel.anchorMax=Vector2.one;pausePanel.offsetMin=new Vector2(-3000,-3000);pausePanel.offsetMax=new Vector2(3000,3000);
        var dim=PrototypeUI.Panel("PauseDim",pausePanel,0,0,0,0,new Color(.06f,.03f,.01f,.75f));dim.rectTransform.anchorMin=Vector2.zero;dim.rectTransform.anchorMax=Vector2.one;dim.rectTransform.offsetMin=dim.rectTransform.offsetMax=Vector2.zero;
        pauseContent=PrototypeUI.Rect("PauseContent",pausePanel,0,0,1800,1000);
        PrototypeUI.Panel("PauseCardEdge",pauseContent,0,-30,916,616,new Color(.93f,.74f,.38f)).raycastTarget=false;
        PrototypeUI.Panel("PauseCard",pauseContent,0,-30,900,600,new Color(1f,.95f,.84f)).raycastTarget=false;
        var pauseTitle=PrototypeUI.Text("PausedTitle",pauseContent,"GAME PAUSED",0,170,800,90,54);pauseTitle.color=Wood;pauseTitle.fontStyle=FontStyles.Bold;
        var pauseInfo=PrototypeUI.Text("PauseInfo",pauseContent,"Take your time. Leaving for the main menu ends this attempt.",0,80,800,80,26);pauseInfo.color=new Color(.40f,.25f,.12f);
        ActionButton("Resume",pauseContent,"Resume",0,-70,520,84,()=>ActionRequested?.Invoke("resume"));
        ActionButton("LeaveStage",pauseContent,"Leave to main menu",0,-170,520,84,()=>ActionRequested?.Invoke("exit"));
        ActionButton("ShowTipsAgain",pauseContent,"Show tips again",0,-270,520,84,()=>{TutorialCoach.ResetAll();ActionRequested?.Invoke("resume");});pausePanel.gameObject.SetActive(false);
    }
    private void BuildSettings()
    {
        settingsPanel=PrototypeUI.Rect("SettingsOverlay",safe,0,0,0,0);settingsPanel.anchorMin=Vector2.zero;settingsPanel.anchorMax=Vector2.one;settingsPanel.offsetMin=new Vector2(-3000,-3000);settingsPanel.offsetMax=new Vector2(3000,3000);
        var dim=PrototypeUI.Panel("SettingsDim",settingsPanel,0,0,0,0,new Color(.06f,.03f,.01f,.75f));dim.rectTransform.anchorMin=Vector2.zero;dim.rectTransform.anchorMax=Vector2.one;dim.rectTransform.offsetMin=dim.rectTransform.offsetMax=Vector2.zero;
        settingsContent=PrototypeUI.Rect("SettingsContent",settingsPanel,0,0,1800,1000);
        PrototypeUI.Panel("SettingsCardEdge",settingsContent,0,-30,916,656,new Color(.93f,.74f,.38f)).raycastTarget=false;
        PrototypeUI.Panel("SettingsCard",settingsContent,0,-30,900,640,new Color(1f,.95f,.84f)).raycastTarget=false;
        var title=PrototypeUI.Text("SettingsTitle",settingsContent,"SETTINGS",0,220,800,72,46);title.color=Wood;title.fontStyle=FontStyles.Bold;

        var volLbl=PrototypeUI.Text("VolLabel",settingsContent,"Sound Volume",-245,115,280,50,26);volLbl.color=Wood;volLbl.fontStyle=FontStyles.Bold;
        Slider volSlider=PrototypeUI.HeatSlider(settingsContent,65,115,340);volSlider.value=AudioListener.volume;
        TMP_Text volVal=PrototypeUI.Text("VolVal",settingsContent,Mathf.RoundToInt(AudioListener.volume*100)+"%",330,115,100,50,25);volVal.color=Wood;volVal.fontStyle=FontStyles.Bold;
        volSlider.onValueChanged.AddListener(v=>{volVal.text=Mathf.RoundToInt(v*100)+"%";AudioListener.volume=v;PlayerPrefs.SetFloat("SavorPinoy.Volume",v);});

        var brightLbl=PrototypeUI.Text("BrightLabel",settingsContent,"Brightness",-245,15,280,50,26);brightLbl.color=Wood;brightLbl.fontStyle=FontStyles.Bold;
        Slider brightSlider=PrototypeUI.HeatSlider(settingsContent,65,15,340);brightSlider.minValue=.4f;brightSlider.maxValue=1f;brightSlider.value=PlayerPrefs.GetFloat("SavorPinoy.Brightness",1);
        TMP_Text brightVal=PrototypeUI.Text("BrightVal",settingsContent,Mathf.RoundToInt(brightSlider.value*100)+"%",330,15,100,50,25);brightVal.color=Wood;brightVal.fontStyle=FontStyles.Bold;
        brightSlider.onValueChanged.AddListener(v=>{brightVal.text=Mathf.RoundToInt(v*100)+"%";ScreenBrightness.Apply(v);PlayerPrefs.SetFloat("SavorPinoy.Brightness",v);});

        var skipLbl=PrototypeUI.Text("SkipLabel",settingsContent,"Allow Skip in Guided Practice",-110,-85,520,50,25);skipLbl.color=Wood;skipLbl.fontStyle=FontStyles.Bold;
        bool allow=PlayerPrefs.GetInt("SavorPinoy.AllowSkip",1)==1;
        var skipBtn=ActionButton("ToggleSkip",settingsContent,allow?"ON":"OFF",270,-85,150,58,()=>{
            bool now=PlayerPrefs.GetInt("SavorPinoy.AllowSkip",1)!=1;
            PlayerPrefs.SetInt("SavorPinoy.AllowSkip",now?1:0);PlayerPrefs.Save();
            if(skipToggleLabel)skipToggleLabel.text=now?"ON":"OFF";
        });
        skipToggleLabel=skipBtn.GetComponentInChildren<TMP_Text>();

        ActionButton("CloseSettings",settingsContent,"Close",0,-205,420,76,()=>{PlayerPrefs.Save();ShowSettings(false);ActionRequested?.Invoke("resume");});
        settingsPanel.gameObject.SetActive(false);
    }
    private void Fit()
    {
        if(!safe || Screen.width<=0 || Screen.height<=0)return;Rect area=Screen.safeArea;lastSafe=area;lastSize=new Vector2Int(Screen.width,Screen.height);
        safe.anchorMin=new Vector2(area.x/Screen.width,area.y/Screen.height);safe.anchorMax=new Vector2(area.xMax/Screen.width,area.yMax/Screen.height);safe.offsetMin=safe.offsetMax=Vector2.zero;
        Canvas.ForceUpdateCanvases();
        bool terminal=attempt!=null&&attempt.Terminal;
        bool showBars=!terminal&&!(modePanel&&modePanel.gameObject.activeSelf);
        float barScale=Mathf.Clamp(Mathf.Min(safe.rect.width/1800f,safe.rect.height/1080f),.50f,1f);
        float headerH=showBars?Mathf.Round(116f*barScale):0f;
        float footerH=showBars?Mathf.Round(74f*barScale):0f;
        if(headerRoot){headerRoot.gameObject.SetActive(showBars);if(showBars){headerRoot.sizeDelta=new Vector2(0,headerH);headerInner.localScale=Vector3.one*barScale;}}
        if(footerRoot){footerRoot.gameObject.SetActive(showBars);if(showBars){footerRoot.sizeDelta=new Vector2(0,footerH);footerInner.localScale=Vector3.one*barScale;}}
        if(steps!=null)steps.SetBounds(footerH,headerH);
        float side=steps!=null?steps.Width:0;
        float availW=Mathf.Max(200f,safe.rect.width-side);
        float availH=Mathf.Max(200f,safe.rect.height-headerH-footerH);
        float targetH=showBars?860f:1000f;
        design.anchoredPosition=new Vector2(side*.5f,(footerH-headerH)*.5f);
        design.localScale=Vector3.one*Mathf.Max(.1f,Mathf.Min(availW/1800f,availH/targetH));
        pauseContent.localScale=design.localScale;pauseContent.anchoredPosition=design.anchoredPosition;
        if(settingsContent){settingsContent.localScale=design.localScale;settingsContent.anchoredPosition=design.anchoredPosition;}
    }
    public void Render(CookingAttempt model,bool isPaused,bool selecting)
    {
        attempt=model;paused=isPaused;choosingMode=selecting;
        if(attempt==null)return;
        bool preparing=attempt.Phase<=CookingPhase.Chop, cutting=attempt.Phase==CookingPhase.Chop;
        clockLabel.text=attempt.TimedChallenge?(preparing?"PREP TIME LEFT":"COOK TIME LEFT"):"ACTIVE TIME / PRACTICE";
        timerText.text=attempt.TimedChallenge?Clock(preparing?attempt.Remaining:attempt.CookingRemaining):Stopwatch(attempt.Elapsed);
        phaseText.text=attempt.Terminal?"REVIEW YOUR DISH":preparing?(cutting?"2 / PREPARE":"1 / GATHER"):"3 / COOK";
        objectiveText.text=BuildObjective(attempt);
        if(lastMessage!=attempt.Message){lastMessage=attempt.Message;feedbackUntil=Time.unscaledTime+3;feedbackText.text=attempt.Message;}
        bool showFeedback=Time.unscaledTime<feedbackUntil && (attempt.Mistakes>0 || attempt.IsCovered || (cutting&&attempt.Cuts>0) || attempt.Message.Contains("Lid") || attempt.Message.Contains("Scoop"));
        feedbackGroup.gameObject.SetActive(showFeedback&&!cutting);
        kitchenScene.gameObject.SetActive(!cutting);closeupScene.gameObject.SetActive(cutting);
        for(int i=0;i<4;i++)
        {
            bool collected=attempt.HasIngredient(pantryIds[i]);pantryButtons[i].gameObject.SetActive(preparing);
            pantryButtons[i].interactable=!paused&&!choosingMode&&attempt.Phase==CookingPhase.Gather&&!collected;
            ingredientHalos[i].color=collected?new Color(.45f,1,.55f):new Color(1,.83f,.3f);ingredientLabels[i].text=(collected?"READY / ":"")+RecipePlan.Name(pantryIds[i]);
            ingredientLabels[i].fontSizeMax=collected?17:20;
        }
        knifeButton.gameObject.SetActive(preparing);knifeButton.interactable=!paused&&!choosingMode&&attempt.Phase==CookingPhase.Gather;
        spoonButton.gameObject.SetActive(preparing);spoonButton.interactable=!paused&&!choosingMode;
        bool canCook=!paused&&!choosingMode&&!attempt.Terminal&&!preparing;
        for(int i=0;i<ingredientDrags.Length;i++){
            var drag=ingredientDrags[i];bool available=!preparing&&attempt.Phase!=CookingPhase.HeatPot&&i>=attempt.AdditionIndex&&attempt.Phase<CookingPhase.Plate;
            // Guided practice shows one step at a time: only the next ingredient is on the table.
            if(!attempt.TimedChallenge)available&=i==attempt.AdditionIndex;
            if(!canCook)drag.Cancel();drag.gameObject.SetActive(available);
            drag.GetComponent<Image>().color=recipePlan.Additions[i]==attempt.ExpectedIngredient?Color.white:new Color(.65f,.65f,.65f);
            if(!attempt.TimedChallenge){dragItems[i].anchoredPosition=new Vector2(-480,-40);dragItems[i].sizeDelta=new Vector2(210,160);}
            else{int col=i%5,row=i/5;dragItems[i].anchoredPosition=new Vector2(-560+col*140,40-row*190);dragItems[i].sizeDelta=new Vector2(120,90);}
            float labelY=-dragItems[i].sizeDelta.y*.5f-21;foreach(RectTransform child in dragItems[i])if(child.name.StartsWith("DragLabel_",StringComparison.Ordinal))child.anchoredPosition=new Vector2(0,labelY-(child.name.EndsWith("Shadow",StringComparison.Ordinal)?3:0));
        }
        focusView.Render(attempt,canCook);adjustHeat.gameObject.SetActive(!preparing);adjustHeat.interactable=canCook;inspectPot.interactable=canCook;
        preparationView.Render(attempt,!paused&&!choosingMode&&cutting);
        startCooking.gameObject.SetActive(false);stoveGlow.gameObject.SetActive(false);startCooking.interactable=canCook;
        flame.gameObject.SetActive(false);flame.interactable=false;
        // The sandok replaces the Stir and Plate buttons.
        stirButton.gameObject.SetActive(false);plateButton.gameObject.SetActive(false);
        sandokRect.gameObject.SetActive(!preparing);plateRect.gameObject.SetActive(!preparing);
        foreach(string n in new[]{"SandokLabel","PlateLabel"})foreach(Transform t in kitchenScene)if(t.name.StartsWith(n,StringComparison.Ordinal))t.gameObject.SetActive(!preparing);
        if(flameLegend)flameLegend.gameObject.SetActive(!preparing);
        // The station sign would sit under the sandok and plate while cooking.
        foreach(Transform t in kitchenScene)if(t.name.StartsWith("CookingStation",StringComparison.Ordinal))t.gameObject.SetActive(false);
        if(attempt.Phase!=CookingPhase.Plate)scoopedForPlate=false;
        sandok.Scooped=scoopedForPlate&&attempt.Phase==CookingPhase.Plate&&attempt.Flame<=.01;
        bool glow=attempt.Phase==CookingPhase.Plate&&attempt.Flame<=.01&&scoopedForPlate;if(plate.Glow!=glow){plate.Glow=glow;plate.SetVerticesDirty();}
        platedFood.gameObject.SetActive(attempt.Phase==CookingPhase.Success);
        if(!canCook)sandok.Cancel();
        bool urgeSandok=attempt.NeedsStir||(attempt.Phase==CookingPhase.Plate&&attempt.Flame<=.01);
        sandokRect.localScale=Vector3.one*(urgeSandok?1+.06f*Mathf.Sin(Time.unscaledTime*6):1);
        RenderGuides(attempt,preparing,cutting,canCook);
        heatGroup.gameObject.SetActive(!preparing);stoveControls.gameObject.SetActive(false);
        string simmerTag=attempt.Phase==CookingPhase.Simmer?(attempt.LidRemoved?" (Uncovered)":(recipePlan.StirAllowed?" (Covered - tap lid)":" (Covered)")):"";
        potText.text=preparing?(recipePlan.UsesWok?"KAWALI / COOKING PAN":"PALAYOK / CLAY POT"):CookingVesselPresentation.Burnt(attempt)?"BURNT / LOWER HEAT EARLIER":attempt.Phase==CookingPhase.HeatPot?(recipePlan.UsesWok?"WARM THE PAN":"WARM THE POT"):attempt.Phase==CookingPhase.Simmer?recipePlan.SimmerLabel+simmerTag+" / "+Mathf.FloorToInt((float)attempt.SimmerProgress)+" of 12s\nReal kitchen: about "+recipePlan.RealMinutes(true)+" min":attempt.Phase==CookingPhase.Sear?recipePlan.SearLabel+" / "+Mathf.FloorToInt((float)attempt.SearProgress)+" of 4s\nReal kitchen: about "+recipePlan.RealMinutes(false)+" min":"STEP "+Mathf.Min(attempt.AdditionIndex+1,recipePlan.Additions.Length)+" OF "+recipePlan.Additions.Length;
        heatText.text="HEAT "+Mathf.RoundToInt((float)attempt.Heat)+" / 110\nKeep in the 60-85 band";
        bool canSkip=!preparing&&attempt.CanSkipWait&&PlayerPrefs.GetInt("SavorPinoy.AllowSkip",1)==1;
        if(skipWaitBtn)
        {
            skipWaitBtn.gameObject.SetActive(canSkip);
            var ar=(RectTransform)adjustHeat.transform;
            var sr=(RectTransform)skipWaitBtn.transform;
            if(canSkip){ar.anchoredPosition=new Vector2(215,-218);ar.sizeDelta=new Vector2(230,64);sr.anchoredPosition=new Vector2(455,-218);sr.sizeDelta=new Vector2(205,64);skipWaitBtn.transform.SetAsLastSibling();}
            else{ar.anchoredPosition=new Vector2(310,-218);ar.sizeDelta=new Vector2(340,68);}
        }
        flameVisual.gameObject.SetActive(!preparing&&attempt.Flame>.01);stoveFlame.gameObject.SetActive(!preparing&&attempt.Flame>.01);stoveFlame.Level=(float)attempt.Flame;flameVisual.color=Color.Lerp(new Color(.8f,.27f,.04f),new Color(1,.68f,.1f),(float)attempt.Flame);
        bool burnt=CookingVesselPresentation.Burnt(attempt);
        steam.Smoke=burnt;steam.gameObject.SetActive(!preparing&&(burnt||CookingVesselPresentation.Steaming(attempt)));
        steam.enabled=!paused&&!choosingMode;
        bubbles.gameObject.SetActive(!preparing&&!attempt.IsCovered&&CookingVesselPresentation.Bubbling(attempt));bubbles.enabled=!paused&&!choosingMode;
        potBody.sprite=art.Vessel(recipePlan);
        {float baseY=art.VesselBase(potBody),width=art.VesselWidth(potBody),height=potBody.sprite?Mathf.Min(285,370*potBody.sprite.rect.height/potBody.sprite.rect.width):285;
         var fr=stoveFlame.rectTransform;fr.anchoredPosition=new Vector2(StoveBurnerX,baseY+14);fr.sizeDelta=new Vector2(width*.56f,44);stoveFlame.Arc=true;
         potFood.Place(StoveBurnerX,baseY+height*(recipePlan.UsesWok?.53f:.63f),width*.52f,height*.34f);
         var lr=simmerLid.rectTransform;
         if(attempt.LidRemoved){lr.anchoredPosition=new Vector2(StoveBurnerX-190,baseY+height*.86f);lr.sizeDelta=new Vector2(width*.72f,height*.50f);lr.localScale=Vector3.one*.58f;lr.localRotation=Quaternion.Euler(0,0,18);}
         else{lr.anchoredPosition=new Vector2(StoveBurnerX,baseY+height*(recipePlan.UsesWok?.66f:.78f));lr.sizeDelta=new Vector2(width*(recipePlan.UsesWok?.76f:.66f),height*.52f);lr.localScale=Vector3.one;lr.localRotation=Quaternion.identity;}}
        simmerLid.gameObject.SetActive(!preparing&&attempt.Phase==CookingPhase.Simmer);
        if(simmerLidBtn)simmerLidBtn.interactable=!paused&&!choosingMode&&attempt.Phase==CookingPhase.Simmer;
        bool scoop=attempt.Phase==CookingPhase.Plate&&attempt.Flame<=.01&&scoopedForPlate;
        bool hasScoopArt=sandokScoop!=null&&sandokScoop.sprite!=null;
        if(sandokScoop)sandokScoop.gameObject.SetActive(scoop&&hasScoopArt);
        if(sandokArt.Filled!=(scoop&&!hasScoopArt)){sandokArt.Filled=scoop&&!hasScoopArt;sandokArt.SetVerticesDirty();}
        potBody.color=CookingVesselPresentation.VesselTint(attempt);
        preparedTray.gameObject.SetActive(attempt.Phase==CookingPhase.HeatPot);
        potFood.Render(attempt);if(preparing||attempt.IsCovered)potFood.Root.gameObject.SetActive(false);
        if(lastAccepted!=attempt.Cuts||displayedPhase!=attempt.Phase||lastPreparation!=attempt.Preparation.Index)
        {
            if(lastAccepted>=0&&attempt.Cuts>lastAccepted)cutFeedbackStarted=Time.unscaledTime;
            lastAccepted=attempt.Cuts;displayedPhase=attempt.Phase;lastPreparation=attempt.Preparation.Index;
            bool turmeric=attempt.Preparation.Current?.Ingredient=="turmeric";boardIngredient.sprite=art.IngredientSprite(attempt.Preparation.Current?.Ingredient??"garlic",false);if(attempt.Preparation.Current?.IsCut==true){if(turmeric)boardIngredient.sprite=art.Detail(3);else if(attempt.Preparation.Current.Ingredient=="onion")boardIngredient.sprite=art.Atlas(3);}
            closeupTitle.text=attempt.Preparation.Current?.Title??"PREPARATION COMPLETE";
            // Each accepted cut slices a piece off the left of the whole ingredient; the cut pile grows beside it.
            boardIngredient.rectTransform.sizeDelta=new Vector2(380,260);boardIngredient.fillAmount=1-.27f*attempt.Preparation.Repetition;
            slicedPieces.Turmeric=turmeric;slicedPieces.Pieces=(attempt.Cuts%3)*4;slicedPieces.SetVerticesDirty();
            slicedPieces.gameObject.SetActive(turmeric?!art.PreparedTurmeric:!art.PreparedGarlic);
            ingredientText.text="Accepted cuts: "+attempt.Cuts+" / "+attempt.Preparation.RequiredCuts;
            guide.rectTransform.anchoredPosition=new Vector2((.3f+.2f*(attempt.Cuts%3)-.5f)*board.rect.width,0);boardIngredient.rectTransform.anchoredPosition=guide.rectTransform.anchoredPosition;ResetKnife();
        }
        bool cutStep=attempt.Preparation.Current!=null&&attempt.Preparation.Current.IsCut;
        if(cutStep)
        {
            guide.rectTransform.sizeDelta=new Vector2(5,252);
            if(startMarker)startMarker.anchoredPosition=new Vector2(0,126);
            if(finishMarker)finishMarker.anchoredPosition=new Vector2(0,-126);
            if(guideStart)guideStart.rectTransform.anchoredPosition=new Vector2(-100,126);
            if(guideEnd)guideEnd.rectTransform.anchoredPosition=new Vector2(-100,-126);
            traceHint.text="Touch START, then drag down to FINISH.";
        }
        else traceHint.text="Drag the highlighted item to its target.";
        rawMeatBoard.gameObject.SetActive(cutStep&&(attempt.Preparation.Current.Ingredient=="chicken"||attempt.Preparation.Current.Ingredient=="pork"));
        otherCutPieces.gameObject.SetActive(cutStep&&attempt.Preparation.Repetition>0&&attempt.Preparation.Current.Ingredient!="garlic"&&attempt.Preparation.Current.Ingredient!="turmeric");
        if(cutStep){otherCutPieces.sprite=attempt.Preparation.Current.Id=="plank_carrot"?art.Detail(1):art.IngredientSprite(attempt.Preparation.Current.Ingredient,true);otherCutPieces.rectTransform.localScale=Vector3.one*Mathf.Lerp(.6f,1,attempt.Preparation.Repetition/3f);}
        boardIngredient.gameObject.SetActive(cutStep);guide.gameObject.SetActive(cutStep);knifeBlade.gameObject.SetActive(cutStep);slicedPieces.gameObject.SetActive(false);
        // Prepared sprites appear only after accepted strokes; invalid drags cannot reveal progress.
        garlicCutPieces.gameObject.SetActive(cutStep&&attempt.Preparation.Current.Ingredient=="garlic"&&art.PreparedGarlic&&attempt.Cuts>0);
        turmericCutPieces.gameObject.SetActive(cutStep&&attempt.Preparation.Current.Ingredient=="turmeric"&&art.PreparedTurmeric&&attempt.Cuts>3);
        float pulse=.10f*Mathf.Sin(Mathf.Clamp01((Time.unscaledTime-cutFeedbackStarted)/.22f)*Mathf.PI);
        garlicCutPieces.rectTransform.localScale=Vector3.one*(Mathf.Lerp(.65f,1,Mathf.Clamp01(attempt.Cuts/3f))+(attempt.Cuts<=3?pulse:0));
        turmericCutPieces.rectTransform.localScale=Vector3.one*(Mathf.Lerp(.65f,1,Mathf.Clamp01((attempt.Cuts-3)/3f))+(attempt.Cuts>3?pulse:0));
    }
    // Steps panel, beginner tips, demonstration hands and the wrong-order card.
    private void RenderGuides(CookingAttempt a,bool preparing,bool cutting,bool canCook)
    {
        steps.SetVisible(!a.Terminal&&!choosingMode);steps.Render(a);
        if(a.WrongCount>lastWrong){lastWrong=a.WrongCount;wrongText.text=a.Message;wrongUntil=Time.unscaledTime+4.5f;wrongCard.gameObject.SetActive(true);wrongCard.SetAsLastSibling();}
        if(wrongCard.gameObject.activeSelf&&(Time.unscaledTime>wrongUntil||a.Terminal))wrongCard.gameObject.SetActive(false);
        if(wrongCard.gameObject.activeSelf)feedbackGroup.gameObject.SetActive(false);
        bool live=!paused&&!choosingMode&&!a.Terminal;
        if(!live){coach.Hide();cookHand.Hide();cutHand.Hide();return;}
        string tip=TipFor(a);if(tip!=null)coach.Offer(tip);
        float delay=a.TimedChallenge?4f:1.2f;cookHand.IdleDelay=cutHand.IdleDelay=delay;
        if(coach.Blocking||wrongCard.gameObject.activeSelf){cookHand.Hide();cutHand.Hide();return;}
        var step=a.Preparation.Current;
        if(cutting&&step!=null&&step.IsCut){var g=guide.rectTransform.anchoredPosition;cutHand.Show(HandGuide.Motion.Drag,g+new Vector2(0,126),g+new Vector2(0,-126));}else cutHand.Hide();
        if(a.Phase==CookingPhase.Gather)
        {
            int next=-1;for(int i=0;i<4;i++)if(pantryIds[i]!=recipePlan.Distractor&&!a.HasIngredient(pantryIds[i])){next=i;break;}
            Vector2 at=next>=0?((RectTransform)pantryButtons[next].transform).anchoredPosition:((RectTransform)knifeButton.transform).anchoredPosition;cookHand.Show(HandGuide.Motion.Tap,at);
        }
        else if(!canCook)cookHand.Hide();
        else if(a.Phase==CookingPhase.HeatPot)cookHand.Show(HandGuide.Motion.Tap,((RectTransform)adjustHeat.transform).anchoredPosition+new Vector2(132,-22));
        else if(a.Phase==CookingPhase.Plate)
        {
            if(a.Flame>.01)cookHand.Show(HandGuide.Motion.Tap,((RectTransform)adjustHeat.transform).anchoredPosition+new Vector2(132,-22));
            else if(!scoopedForPlate)cookHand.Show(HandGuide.Motion.Drag,sandokRect.anchoredPosition,potBody.rectTransform.anchoredPosition+new Vector2(0,45));
            else cookHand.Show(HandGuide.Motion.Drag,sandokRect.anchoredPosition,plateRect.anchoredPosition);
        }
        else if(a.Heat>85)cookHand.Show(HandGuide.Motion.Tap,((RectTransform)adjustHeat.transform).anchoredPosition+new Vector2(132,-22));
        else if(a.NeedsStir)cookHand.Show(HandGuide.Motion.Drag,sandokRect.anchoredPosition,potBody.rectTransform.anchoredPosition+new Vector2(0,45));
        else if(a.Phase!=CookingPhase.Sear&&a.Phase!=CookingPhase.Simmer&&a.AdditionIndex<dragItems.Length&&a.Heat>=55)
            cookHand.Show(HandGuide.Motion.Drag,dragItems[a.AdditionIndex].anchoredPosition,potBody.rectTransform.anchoredPosition+new Vector2(0,45));
        else cookHand.Hide();
    }
    private void ShowToast(string msg){lastMessage=msg;feedbackText.text=msg;feedbackUntil=Time.unscaledTime+3f;}
    private string BuildObjective(CookingAttempt a)
    {
        if(a.Phase==CookingPhase.Gather)return "Gather the highlighted ingredients, then choose Knife.";
        if(a.Phase==CookingPhase.Chop)return a.Preparation.Current!=null&&a.Preparation.Current.IsCut?"Touch START, then drag down to FINISH.   |   Cuts "+a.Cuts+" / "+a.Preparation.RequiredCuts:"Drag the highlighted item to its target.";
        if(a.Phase==CookingPhase.HeatPot)return "Tap Adjust heat and turn the knob to MEDIUM.   |   Real time: ~1-2 min preheat";
        if(a.Phase==CookingPhase.Plate)
        {
            if(a.Flame>.01)return "Turn the flame OFF with Adjust heat.   |   Real time: ~1-2 min rest before serving";
            return scoopedForPlate?"Drag the loaded sandok onto the plate to serve.":"Drag the sandok into the "+recipePlan.Container.ToLowerInvariant()+" to scoop "+recipePlan.Dish+".";
        }
        if(a.NeedsStir)return recipePlan.SearLabel.Substring(0,1)+recipePlan.SearLabel.Substring(1).ToLowerInvariant()+": stir with the sandok until "+CookingPhaseStirGoal()+".   |   Real time: ~"+recipePlan.RealMinutes(false)+" min";
        if(a.Phase==CookingPhase.Sear&&recipePlan.StirAllowed)return "Keep stirring with the sandok at heat 60-85 ("+Mathf.Max(1,Mathf.CeilToInt(4f-(float)a.SearProgress))+"s).   |   Real time: ~"+recipePlan.RealMinutes(false)+" min";
        if(a.Phase==CookingPhase.Simmer)
        {
            string lidHint=a.IsCovered?(recipePlan.StirAllowed?"Covered (tap lid to uncover). ":"Keep covered — do not stir. "):"Uncovered — you may stir gently. ";
            return lidHint+recipePlan.SimmerHint+"   |   Real time: ~"+recipePlan.RealMinutes(true)+" min";
        }
        if(a.ExpectedIngredient!=null&&a.Phase!=CookingPhase.Sear)
        {
            string ing=RecipePlan.Name(a.ExpectedIngredient);
            string rt=RecipePlan.RealIngredientTime(a.ExpectedIngredient);
            string cont=recipePlan.Container.ToLowerInvariant();
            if(recipePlan.StirAllowed&&a.AdditionIndex>0&&a.AdditionIndex<recipePlan.SearAfter)
                return "Drag "+ing.ToLowerInvariant()+" into the "+cont+", then stir with the sandok.   |   Real time: "+rt;
            return "Drag "+ing+" into the "+cont+".   |   Real time: "+rt;
        }
        return Objective(a.Phase);
    }
    private string CookingPhaseStirGoal()=>recipePlan.SearLabel=="STIR-FRY"?"tender":"golden";
    private string TipFor(CookingAttempt a)
    {
        switch(a.Phase)
        {
            case CookingPhase.Gather:{int have=0;foreach(string id in pantryIds)if(a.HasIngredient(id))have++;return have>=a.Recipe.Required?"knife":"gather";}
            case CookingPhase.Chop:{var s=a.Preparation.Current;return s==null?null:s.IsCut?"cut":s.Target=="SINK"?"wash":"drag";}
            case CookingPhase.HeatPot:return "heat";
            case CookingPhase.Sear:return a.Recipe.StirAllowed?"stir":"add";
            case CookingPhase.Simmer:return "simmer";
            case CookingPhase.Plate:return "plate";
            default:return a.Phase>CookingPhase.HeatPot&&a.Phase<CookingPhase.Plate?"add":null;
        }
    }
    private string Objective(CookingPhase phase)
    {
        switch(phase)
        {
            case CookingPhase.Gather:return "Tap the recipe ingredients. Then tap the knife on the board.";
            case CookingPhase.Chop:return "Follow the glowing guide. Accurate cuts matter more than speed.";
            case CookingPhase.HeatPot:return "Tap Adjust heat, then turn the knob to MEDIUM.";
            case CookingPhase.Garlic:return "Step 1: Add prepared garlic to the warm pot.";
            case CookingPhase.Turmeric:return "Step 2: Add prepared luyang dilaw (turmeric).";
            case CookingPhase.Meat:return "Step 3: Add chicken to start searing.";
            case CookingPhase.Sear:return recipePlan.SearHint;
            case CookingPhase.Vinegar:return "Add the next ingredient.";
            case CookingPhase.Simmer:return recipePlan.SimmerHint;
            case CookingPhase.Plate:return "Turn heat off and plate the completed dish.";
            default:return "Review your attempt.";
        }
    }
    private static string Clock(double value){int seconds=Mathf.Max(0,(int)Math.Ceiling(value));return (seconds/60).ToString("00")+":"+(seconds%60).ToString("00");}
    private static string Stopwatch(double value){int ticks=(int)Math.Floor(value*10);return (ticks/600).ToString("00")+":"+((ticks/10)%60).ToString("00")+"."+(ticks%10);}
    private void OnDestroy(){SandokTool.Grabbed-=OnSandokGrabbed;if(readableText)Destroy(readableText);}
}

// Slow breathing glow used to draw attention to the stove.
public sealed class GlowPulse : MonoBehaviour
{
    private Graphic g;
    private void Awake(){g=GetComponent<Graphic>();}
    private void Update(){float t=(Mathf.Sin(Time.unscaledTime*4f)+1)*.5f;transform.localScale=Vector3.one*(1+.04f*t);if(g)g.color=new Color(1f,.82f,.25f,.55f+.45f*t);}
}
