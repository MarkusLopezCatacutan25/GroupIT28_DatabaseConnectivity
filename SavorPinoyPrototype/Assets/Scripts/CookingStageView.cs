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
    public void SetIdentity(string uid){identityText.text=string.IsNullOrEmpty(uid)?"Your guest profile is connecting...":"Chef: "+(ChefAccessSession.DisplayName??"Chef")+" / guest profile ready";}
    public void SetFlame(float value){flame.SetValueWithoutNotify(value);}
    public void ShowMode(bool value){modePanel.gameObject.SetActive(value);if(value)pausePanel.gameObject.SetActive(false);}
    public void OpenStove(){focusView.OpenHeat();}
    public void ShowPause(bool value){chopping.CancelStroke();preparationView.Cancel();focusView.Cancel();pausePanel.gameObject.SetActive(value&&!modePanel.gameObject.activeSelf);}
    public void ShowTerminal(){pausePanel.gameObject.SetActive(false);flame.SetValueWithoutNotify(0);}
    public void FitIfNeeded(){if(lastSafe!=Screen.safeArea||lastSize!=new Vector2Int(Screen.width,Screen.height))Fit();}
    public void Initialize(CookingAttempt model,TMP_FontAsset font){attempt=model;fontAsset=font;PrototypeUI.Font=font;BuildView();Fit();}
    public void ApplyTextStyle(Transform parent){foreach(TMP_Text text in parent.GetComponentsInChildren<TMP_Text>(true))text.fontSharedMaterial=readableText;}
    private static readonly Color Parchment=new Color(1,.94f,.78f);
    private static readonly Color Wood=new Color(.24f,.115f,.055f);
    private static readonly Color HeaderCream=new Color(1f,.95f,.84f);
    private RectTransform headerStrip,footerStrip;
    public TMP_Text Label(string name,Transform parent,string value,float x,float y,float w,float h,int size=28)
    {
        PrototypeUI.Panel(name+"Shadow",parent,x,y-3,w+8,h+6,new Color(.12f,.065f,.03f,.8f)).raycastTarget=false;
        PrototypeUI.Panel(name+"Wood",parent,x,y,w,h,Wood).raycastTarget=false;
        TMP_Text text=PrototypeUI.Text(name,parent,value,x,y,w-16,h-4,size);text.color=Parchment;text.fontStyle=FontStyles.Bold;return text;
    }
    public Button ActionButton(string name,Transform parent,string value,float x,float y,float w,float h,UnityEngine.Events.UnityAction action)
    {
        Button b=PrototypeUI.Button(name,parent,value,x,y,w,h,action);b.image.sprite=art.Slice("board");b.image.type=Image.Type.Simple;b.image.color=Color.white;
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
        safe=PrototypeUI.Rect("SafeAreaRoot",canvas.transform,0,0,0,0);headerStrip=PrototypeUI.Panel("HeaderStrip",safe,0,0,6000,10,HeaderCream).rectTransform;headerStrip.GetComponent<Image>().raycastTarget=false;footerStrip=PrototypeUI.Panel("FooterStrip",safe,0,0,6000,10,HeaderCream).rectTransform;footerStrip.GetComponent<Image>().raycastTarget=false;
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
            ingredientLabels[i]=Label("Label_"+id,pantryButtons[i].transform,labels[i],0,-h*.5f-25,w+12,42,20);
        }
        var overviewBoard=art.Draw("OverviewBoard",kitchenScene,art.Slice("board"),-400,-140,400,205);
        preparedTray=PrototypeUI.Rect("PreparedTray",overviewBoard.transform,0,0,350,100);
        art.Draw("PreparedFirst",preparedTray,art.IngredientSprite(pantryIds[0],true),-100,0,150,100);art.Draw("PreparedSecond",preparedTray,art.IngredientSprite(pantryIds[1],true),30,0,150,100);
        knifeButton=PrototypeUI.Button("Knife",kitchenScene,"",-400,-130,380,175,()=>{ActionRequested?.Invoke("knife");});knifeButton.image.color=Color.clear;knifeButton.transition=Selectable.Transition.None;
        art.Draw("KnifeOnBoard",knifeButton.transform,art.Knife,0,0,300,150);
        Label("KnifeLabel",knifeButton.transform,"KNIFE",0,-115,160,44,23);
        var knifeDrag=knifeButton.gameObject.AddComponent<KnifeTool>();knifeDrag.Board=overviewBoard.rectTransform;knifeDrag.CanSelect=()=>!paused&&!choosingMode&&attempt.Phase==CookingPhase.Gather;knifeDrag.Selected=()=>{ActionRequested?.Invoke("knife");};
        spoonButton=ActionButton("Spoon",kitchenScene,"Spoon",-560,-330,130,60,()=>{ActionRequested?.Invoke("spoon");});
        potBody=art.Draw("PotBody",kitchenScene,art.Slice("pot"),345,40,370,285);
        potContents=art.Draw("OverviewPotContents",kitchenScene,null,345,90,190,90);potContents.gameObject.SetActive(false);potFood=new VesselContents(kitchenScene,"OverviewVesselContents",art,345,90,190,90);
        steam=PrototypeUI.Rect("Steam",kitchenScene,345,155,120,100).gameObject.AddComponent<KitchenCueGraphic>();steam.Steam=true;steam.raycastTarget=false;
        bubbles=PrototypeUI.Rect("SimmerBubbles",kitchenScene,345,95,170,70).gameObject.AddComponent<KitchenCueGraphic>();bubbles.Boiling=true;bubbles.raycastTarget=false;
        flameVisual=PrototypeUI.Panel("Flame",kitchenScene,330,-90,135,12,new Color(1,.48f,.12f));flameVisual.raycastTarget=false;flameVisual.transform.SetSiblingIndex(potBody.transform.GetSiblingIndex());flameVisual.enabled=false;
        stoveFlame=PrototypeUI.Rect("StoveFlame",kitchenScene,330,-128,230,60).gameObject.AddComponent<StoveFlameGraphic>();stoveFlame.Size=.6f;stoveFlame.raycastTarget=false;stoveFlame.transform.SetSiblingIndex(potBody.transform.GetSiblingIndex());
        heatGroup=PrototypeUI.Rect("HeatGroup",kitchenScene,345,235,380,75);heatText=Label("Heat",heatGroup,"",0,0,380,75,25);
        potText=Label("PotState",kitchenScene,"",330,-165,405,70,25);
        stoveControls=PrototypeUI.Rect("StoveControls",kitchenScene,0,0,1800,1000);
        flame=PrototypeUI.HeatSlider(stoveControls,350,-225,360);
        flame.handleRect.parent.GetComponent<RectTransform>().sizeDelta=new Vector2(324,38);flame.handleRect.sizeDelta=new Vector2(40,0);
        flame.handleRect.GetComponent<Image>().enabled=false;var dial=PrototypeUI.Rect("HeatDial",flame.handleRect,0,0,40,38).gameObject.AddComponent<KitchenCueGraphic>();dial.Dial=true;flame.targetGraphic=dial;flame.onValueChanged.AddListener(value=>{FlameChanged?.Invoke(value);});
        Label("FlameLegend",stoveControls,"OFF    LOW    MEDIUM    HIGH",350,-270,440,30,18);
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
        adjustHeat=ActionButton("AdjustHeat",kitchenScene,"Adjust heat / zoom",350,-225,400,80,()=>focusView.OpenHeat());
        stoveGlow=Halo("StoveGlow",kitchenScene,400,-15,560,330);stoveGlow.gameObject.AddComponent<GlowPulse>();stoveGlow.gameObject.SetActive(false);
        inspectPot=ActionButton("InspectContainer",kitchenScene,"Inspect cooking",400,-15,540,320,()=>focusView.OpenHeat());inspectPot.image.color=Color.clear;inspectPot.GetComponentInChildren<TMP_Text>().text="";
        stirButton=ActionButton("Stir",kitchenScene,"Stir",205,-315,185,65,()=>{ActionRequested?.Invoke("stir");});
        plateButton=ActionButton("Plate",kitchenScene,"Plate dish",480,-315,250,65,()=>{ActionRequested?.Invoke("plate");});
        startCooking=ActionButton("StartCooking",kitchenScene,"Turn on the stove",-415,-240,420,75,()=>{ActionRequested?.Invoke("warm");});
        plate=PrototypeUI.Rect("ServingPlate",kitchenScene,540,-330,230,96).gameObject.AddComponent<PlateGraphic>();plate.raycastTarget=false;plateRect=plate.rectTransform;
        platedFood=art.Draw("PlatedFood",plateRect,art.DishSprite(recipePlan),0,14,170,90);platedFood.gameObject.SetActive(false);
        Label("PlateLabel",kitchenScene,"PLATE",540,-400,150,36,18);
        sandokRect=PrototypeUI.Rect("Sandok",kitchenScene,210,-335,250,74);sandokRect.gameObject.AddComponent<CanvasGroup>();
        var sandokArt=sandokRect.gameObject.AddComponent<SandokGraphic>();sandokArt.raycastTarget=true;
        Label("SandokLabel",kitchenScene,"SANDOK",210,-400,170,36,18);
        sandok=sandokRect.gameObject.AddComponent<SandokTool>();sandok.Pot=potBody.rectTransform;sandok.Plate=plateRect;sandok.GhostParent=design;
        sandok.CanUse=()=>!paused&&!choosingMode&&attempt!=null&&!attempt.Terminal&&attempt.Phase>=CookingPhase.Garlic&&!focusView.Busy&&!TutorialBlocking;
        sandok.Serving=()=>attempt!=null&&attempt.Phase==CookingPhase.Plate;
        sandok.Stirred=()=>
        {
            if(attempt.Phase==CookingPhase.Simmer&&!recipePlan.StirAllowed){if(stirPenaltyThisDrag)return;stirPenaltyThisDrag=true;}
            ActionRequested?.Invoke("stir");
        };
        sandok.Released=onPlate=>{if(onPlate)ActionRequested?.Invoke("plate");};
        SandokTool.Grabbed+=OnSandokGrabbed;
        closeupScene=PrototypeUI.Rect("ChoppingCloseup",design,0,0,1800,1000);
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
        Halo("StartMarker",guide.transform,0,126,42,42);Halo("FinishMarker",guide.transform,0,-126,42,42);
        Label("GuideStart",guide.transform,"START",-100,126,130,42,23);Label("GuideEnd",guide.transform,"FINISH",-100,-126,130,42,23);
        knifeBlade=art.Draw("ActiveKnife",board,art.Knife,0,0,280,170);
        chopping.StrokeMoved=p=>{knifeBlade.rectTransform.anchoredPosition=p+new Vector2(80,-70);};
        chopping.StrokeActive=active=>{if(!active&&attempt!=null)ResetKnife();};
        preparationView=new PreparationLessonView(closeupScene,design,art,a=>ActionRequested?.Invoke(a));
        ingredientText=Label("CutProgress",closeupScene,"",0,-325,740,60,30);
        traceHint=Label("TraceHint",closeupScene,"",0,-385,1220,50,26);
        // One header bar and one footer bar hold the status text, instead of a separate plank per label.
        PrototypeUI.Panel("HeaderBarEdge",design,0,436,1800,132,new Color(.93f,.74f,.38f)).raycastTarget=false;
        PrototypeUI.Panel("HeaderBar",design,0,439,1800,126,HeaderCream).raycastTarget=false;
        PrototypeUI.Panel("FooterBarEdge",design,0,-461,1800,82,new Color(.93f,.74f,.38f)).raycastTarget=false;
        PrototypeUI.Panel("FooterBar",design,0,-464,1800,76,HeaderCream).raycastTarget=false;
        Label("KitchenBrand",design,"SAVORPINOY",-640,450,450,70,40);
        phaseText=Label("Phase",design,"",0,452,560,70,34);
        clockLabel=Label("ClockLabel",design,"",470,476,300,36,19);
        timerText=Label("Timer",design,"",470,430,300,62,42);
        identityText=Label("AuthenticatedUid",design,"Your guest profile is connecting...",-640,402,460,34,18);
        var pauseButton=ActionButton("PauseButton",design,"",800,438,96,80,()=>ActionRequested?.Invoke("pause"));
        PrototypeUI.Panel("PauseBarLeft",pauseButton.transform,-12,0,14,40,Wood).raycastTarget=false;PrototypeUI.Panel("PauseBarRight",pauseButton.transform,12,0,14,40,Wood).raycastTarget=false;
        objectiveText=Label("Objective",design,"",0,-464,1740,70,30);
        foreach(string plank in new[]{"KitchenBrand","Phase","ClockLabel","Timer","AuthenticatedUid","Objective"})Bare(design,plank);
        foreach(TMP_Text t in new[]{phaseText,clockLabel,timerText,identityText,objectiveText})t.color=Wood;
        var brand=design.Find("KitchenBrand");if(brand)brand.gameObject.SetActive(false);identityText.gameObject.SetActive(false);clockLabel.gameObject.SetActive(false);
        phaseText.rectTransform.anchoredPosition=new Vector2(0,440);phaseText.fontSize=38;timerText.rectTransform.anchoredPosition=new Vector2(560,440);
        // The lesson title sits on the parchment lesson card; cut progress and the drag hint now live in the footer.
        Bare(closeupScene,"CloseupTitle");Bare(closeupScene,"CutProgress");Bare(closeupScene,"TraceHint");
        ingredientText.gameObject.SetActive(false);traceHint.gameObject.SetActive(false);
        closeupTitle.transform.SetAsLastSibling();closeupTitle.rectTransform.anchoredPosition=new Vector2(0,274);closeupTitle.color=Wood;closeupTitle.fontSize=38;
        feedbackGroup=PrototypeUI.Rect("FeedbackToast",design,0,280,1090,70);feedbackText=Label("Feedback",feedbackGroup,"",0,0,1090,70,26);
        cookHand=HandGuide.Create("CookingHandGuide",kitchenScene);
        cutHand=HandGuide.Create("CuttingHandGuide",board);
        BuildWrongCard();
        focusView.transform.SetAsLastSibling();BuildPause();BuildMode();
        coach=new TutorialCoach(design,(n,parent,label,x,y,w,h,act)=>ActionButton(n,parent,label,x,y,w,h,act));
        steps=new RecipeStepsPanel(safe,recipePlan);steps.Toggled+=Fit;pausePanel.SetAsLastSibling();
        readableText=new Material(fontAsset.material);readableText.SetFloat("_OutlineWidth",0);readableText.SetFloat("_FaceDilate",0);readableText.DisableKeyword("UNDERLAY_ON");
        foreach(TMP_Text text in design.GetComponentsInChildren<TMP_Text>(true))text.fontSharedMaterial=readableText;
    }
    private void BuildMode()
    {
        modePanel=PrototypeUI.Panel("ChooseLearningMode",design,0,0,1800,1000,new Color(.16f,.08f,.035f,1f)).rectTransform;
        PrototypeUI.Panel("WelcomeBorderOuter",modePanel,0,330,1290,150,new Color(.93f,.74f,.38f)).raycastTarget=false;
        PrototypeUI.Panel("WelcomeBorderInner",modePanel,0,330,1270,130,new Color(.20f,.10f,.04f)).raycastTarget=false;
        Label("Welcome",modePanel,"LET'S MAKE "+recipePlan.Dish.ToUpperInvariant(),0,330,1200,100,46);
        TMP_Text intro=PrototypeUI.Text("ModeIntro",modePanel,"Choose how you want to play. New here? Pick Guided practice: it shows tips and a moving hand for every step.",0,212,1220,64,26);intro.color=Parchment;intro.enableAutoSizing=true;intro.fontSizeMin=18;intro.fontSizeMax=26;
        startingAlias=PrototypeUI.Input("StartingChefAlias",modePanel,0,138,520,58);startingAlias.text=ChefAccessSession.DisplayName??PlayerPrefs.GetString("SavorPinoy.ChefAlias","Chef");startingAlias.interactable=false;
        ModeCard(-345,new Color(.18f,.55f,.25f));ModeCard(345,new Color(.75f,.22f,.12f));
        ActionButton("GuidedPractice",modePanel,"Guided practice",-345,-30,560,100,()=>ModeRequested?.Invoke(false));
        ActionButton("TimedChallenge",modePanel,"Timed challenge",345,-30,560,100,()=>ModeRequested?.Invoke(true));
        var practice=PrototypeUI.Text("PracticeInfo",modePanel,"BEST FOR BEGINNERS\nNo time limit.\nLearn each step at your own pace.",-345,-190,560,170,28);practice.color=Wood;practice.fontStyle=FontStyles.Bold;
        var challenge=PrototypeUI.Text("ChallengeInfo",modePanel,"FOR A CHALLENGE\n4 minutes to prepare, then a cooking countdown.\nYour score is ranked.",345,-190,560,170,28);challenge.color=Wood;challenge.fontStyle=FontStyles.Bold;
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
    private void ResetKnife()
    {
        if(!knifeBlade||!board)return;float x=(.3f+.2f*(attempt.Cuts%3)-.5f)*board.rect.width;
        knifeBlade.rectTransform.anchoredPosition=new Vector2(x+80,board.rect.height*.3f-70);
    }
    private void Panel(string name,float x,float y,float w,float h){PrototypeUI.Panel(name,design,x,y,w,h,new Color(.97f,.91f,.77f)).raycastTarget=false;}
    private void BuildPause()
    {
        pausePanel=PrototypeUI.Panel("PauseOverlay",safe,0,0,8000,8000,new Color(.08f,.04f,.02f,.72f)).rectTransform;
        PrototypeUI.Panel("PauseCard",pausePanel,0,-30,900,600,new Color(1f,.95f,.84f)).raycastTarget=false;
        var pauseTitle=PrototypeUI.Text("PausedTitle",pausePanel,"GAME PAUSED",0,170,800,90,54);pauseTitle.color=Wood;pauseTitle.fontStyle=FontStyles.Bold;
        var pauseInfo=PrototypeUI.Text("PauseInfo",pausePanel,"Take your time. Leaving for the main menu ends this attempt.",0,80,800,80,26);pauseInfo.color=new Color(.40f,.25f,.12f);
        ActionButton("Resume",pausePanel,"Resume",0,-70,520,84,()=>ActionRequested?.Invoke("resume"));
        ActionButton("LeaveStage",pausePanel,"Leave to main menu",0,-170,520,84,()=>ActionRequested?.Invoke("exit"));
        ActionButton("ShowTipsAgain",pausePanel,"Show tips again",0,-270,520,84,()=>{TutorialCoach.ResetAll();ActionRequested?.Invoke("resume");});pausePanel.gameObject.SetActive(false);
    }
    private void Fit()
    {
        if(!safe || Screen.width<=0 || Screen.height<=0)return;Rect area=Screen.safeArea;lastSafe=area;lastSize=new Vector2Int(Screen.width,Screen.height);
        safe.anchorMin=new Vector2(area.x/Screen.width,area.y/Screen.height);safe.anchorMax=new Vector2(area.xMax/Screen.width,area.yMax/Screen.height);safe.offsetMin=safe.offsetMax=Vector2.zero;
        Canvas.ForceUpdateCanvases();float side=0;
        design.anchoredPosition=new Vector2(side*.5f,0);
        design.localScale=Vector3.one*Mathf.Max(.1f,Mathf.Min((safe.rect.width-side-24)/1800,(safe.rect.height-24)/1000));
        float s=design.localScale.x;pausePanel.localScale=design.localScale;headerStrip.anchoredPosition=new Vector2(0,439*s);headerStrip.sizeDelta=new Vector2(6000,126*s);footerStrip.anchoredPosition=new Vector2(0,-464*s);footerStrip.sizeDelta=new Vector2(6000,76*s);
    }
    public void Render(CookingAttempt model,bool isPaused,bool selecting)
    {
        attempt=model;paused=isPaused;choosingMode=selecting;
        if(attempt==null)return;
        bool preparing=attempt.Phase<=CookingPhase.Chop, cutting=attempt.Phase==CookingPhase.Chop;
        clockLabel.text=attempt.TimedChallenge?(preparing?"PREP TIME LEFT":"COOK TIME LEFT"):"ACTIVE TIME / PRACTICE";
        timerText.text=attempt.TimedChallenge?Clock(preparing?attempt.Remaining:attempt.CookingRemaining):Stopwatch(attempt.Elapsed);
        phaseText.text=attempt.Terminal?"REVIEW YOUR DISH":preparing?(cutting?"2 / PREPARE":"1 / GATHER"):"3 / COOK";
        objectiveText.text=attempt.Phase==CookingPhase.Gather?"Gather the highlighted ingredients, then choose Knife.":attempt.Phase==CookingPhase.Chop?(attempt.Preparation.Current!=null&&attempt.Preparation.Current.IsCut?"Touch START, then drag down to FINISH.   |   Cuts "+attempt.Cuts+" / "+attempt.Preparation.RequiredCuts:"Drag the highlighted item to its target."):attempt.Phase==CookingPhase.HeatPot?"Tap the glowing stove, then turn the knob to MEDIUM.":attempt.Phase==CookingPhase.Plate?(attempt.Flame>.01?"Turn the flame OFF with Adjust heat.":"Drag the sandok onto the plate to serve."):attempt.NeedsStir?"Move the sandok around over the "+recipePlan.Container.ToLowerInvariant()+" to stir.":attempt.Phase==CookingPhase.Simmer?recipePlan.SimmerHint:attempt.ExpectedIngredient!=null&&attempt.Phase!=CookingPhase.Sear?"Drag "+RecipePlan.Name(attempt.ExpectedIngredient)+" into the "+recipePlan.Container.ToLowerInvariant()+".":Objective(attempt.Phase);
        if(lastMessage!=attempt.Message){lastMessage=attempt.Message;feedbackUntil=Time.unscaledTime+3;feedbackText.text=attempt.Message;}
        bool showFeedback=Time.unscaledTime<feedbackUntil && (attempt.Mistakes>0 || cutting&&attempt.Cuts>0);
        feedbackGroup.gameObject.SetActive(showFeedback&&!cutting);
        kitchenScene.gameObject.SetActive(!cutting);closeupScene.gameObject.SetActive(cutting);
        for(int i=0;i<4;i++)
        {
            bool collected=attempt.HasIngredient(pantryIds[i]);pantryButtons[i].gameObject.SetActive(preparing);
            pantryButtons[i].interactable=!paused&&!choosingMode&&attempt.Phase==CookingPhase.Gather&&!collected;
            ingredientHalos[i].color=collected?new Color(.45f,1,.55f):new Color(1,.83f,.3f);ingredientLabels[i].text=(collected?"READY / ":"")+RecipePlan.Name(pantryIds[i]);
            ingredientLabels[i].fontSize=collected?18:21;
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
            else{int col=i%5,row=i/5;dragItems[i].anchoredPosition=new Vector2(-770+col*140,40-row*190);dragItems[i].sizeDelta=new Vector2(120,90);}
            float labelY=-dragItems[i].sizeDelta.y*.5f-21;foreach(RectTransform child in dragItems[i])if(child.name.StartsWith("DragLabel_",StringComparison.Ordinal))child.anchoredPosition=new Vector2(0,labelY-(child.name.EndsWith("Shadow",StringComparison.Ordinal)?3:0));
        }
        focusView.Render(attempt,canCook);adjustHeat.gameObject.SetActive(false);adjustHeat.interactable=canCook;inspectPot.interactable=canCook;
        preparationView.Render(attempt,!paused&&!choosingMode&&cutting);
        startCooking.gameObject.SetActive(false);stoveGlow.gameObject.SetActive(canCook&&(attempt.Phase==CookingPhase.HeatPot||attempt.Heat>85||(attempt.Phase==CookingPhase.Plate&&attempt.Flame>.01)));startCooking.interactable=canCook;
        flame.gameObject.SetActive(false);flame.interactable=false;
        // The sandok replaces the Stir and Plate buttons.
        stirButton.gameObject.SetActive(false);plateButton.gameObject.SetActive(false);
        sandokRect.gameObject.SetActive(!preparing);plateRect.gameObject.SetActive(!preparing);
        foreach(string n in new[]{"SandokLabel","PlateLabel"})foreach(Transform t in kitchenScene)if(t.name.StartsWith(n,StringComparison.Ordinal))t.gameObject.SetActive(!preparing);
        // The station sign would sit under the sandok and plate while cooking.
        foreach(Transform t in kitchenScene)if(t.name.StartsWith("CookingStation",StringComparison.Ordinal))t.gameObject.SetActive(false);
        bool glow=attempt.Phase==CookingPhase.Plate&&attempt.Flame<=.01;if(plate.Glow!=glow){plate.Glow=glow;plate.SetVerticesDirty();}
        platedFood.gameObject.SetActive(attempt.Phase==CookingPhase.Success);
        if(!canCook)sandok.Cancel();
        sandokRect.localScale=Vector3.one*(attempt.NeedsStir||glow?1+.06f*Mathf.Sin(Time.unscaledTime*6):1);
        RenderGuides(attempt,preparing,cutting,canCook);
        heatGroup.gameObject.SetActive(!preparing);stoveControls.gameObject.SetActive(false);potText.text=preparing?(recipePlan.UsesWok?"KAWALI / COOKING PAN":"PALAYOK / CLAY POT"):CookingVesselPresentation.Burnt(attempt)?"BURNT / LOWER HEAT EARLIER":attempt.Phase==CookingPhase.Simmer?recipePlan.SimmerLabel+" / "+Mathf.FloorToInt((float)attempt.SimmerProgress)+" of 12s\nReal kitchen: about "+recipePlan.RealMinutes(true)+" min":attempt.Phase==CookingPhase.Sear?recipePlan.SearLabel+" / "+Mathf.FloorToInt((float)attempt.SearProgress)+" of 4s\nReal kitchen: about "+recipePlan.RealMinutes(false)+" min":"STEP "+Mathf.Min(attempt.AdditionIndex+1,recipePlan.Additions.Length)+" OF "+recipePlan.Additions.Length;
        heatText.text="HEAT "+Mathf.RoundToInt((float)attempt.Heat)+" / 110\nKeep in the 60-85 band";
        flameVisual.gameObject.SetActive(!preparing&&attempt.Flame>.01);stoveFlame.gameObject.SetActive(!preparing&&attempt.Flame>.01);stoveFlame.Level=(float)attempt.Flame;flameVisual.color=Color.Lerp(new Color(.8f,.27f,.04f),new Color(1,.68f,.1f),(float)attempt.Flame);
        bool burnt=CookingVesselPresentation.Burnt(attempt);
        steam.Smoke=burnt;steam.gameObject.SetActive(!preparing&&(burnt||CookingVesselPresentation.Steaming(attempt)));
        steam.enabled=!paused&&!choosingMode;
        bubbles.gameObject.SetActive(!preparing&&CookingVesselPresentation.Bubbling(attempt));bubbles.enabled=!paused&&!choosingMode;
        potBody.sprite=art.Vessel(recipePlan);
        {float baseY=art.VesselBase(potBody),width=art.VesselWidth(potBody),height=potBody.sprite?Mathf.Min(285,370*potBody.sprite.rect.height/potBody.sprite.rect.width):285;
         var fr=stoveFlame.rectTransform;fr.anchoredPosition=new Vector2(345,baseY+16);fr.sizeDelta=new Vector2(width*.5f,40);stoveFlame.Arc=true;
         potFood.Place(345,baseY+height*(recipePlan.UsesWok?.52f:.64f),width*.42f,height*.28f);}
        potBody.color=CookingVesselPresentation.VesselTint(attempt);
        preparedTray.gameObject.SetActive(attempt.Phase==CookingPhase.HeatPot);
        potFood.Render(attempt);if(preparing)potFood.Root.gameObject.SetActive(false);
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
        traceHint.text=cutStep?"Touch START, then drag down to FINISH.":"Drag the highlighted item to its target.";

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
        else if(a.Phase==CookingPhase.HeatPot)cookHand.Show(HandGuide.Motion.Tap,new Vector2(420,-60));
        else if(a.Phase==CookingPhase.Plate)
        {
            if(a.Flame>.01)cookHand.Show(HandGuide.Motion.Tap,new Vector2(420,-60));
            else cookHand.Show(HandGuide.Motion.Drag,sandokRect.anchoredPosition,plateRect.anchoredPosition);
        }
        else if(a.Heat>85)cookHand.Show(HandGuide.Motion.Tap,new Vector2(420,-60));
        else if(a.NeedsStir)cookHand.Show(HandGuide.Motion.Drag,sandokRect.anchoredPosition,potBody.rectTransform.anchoredPosition+new Vector2(0,40));
        else if(a.Phase!=CookingPhase.Sear&&a.Phase!=CookingPhase.Simmer&&a.AdditionIndex<dragItems.Length&&a.Heat>=55)
            cookHand.Show(HandGuide.Motion.Drag,dragItems[a.AdditionIndex].anchoredPosition,new Vector2(0,100));
        else cookHand.Hide();
    }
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
            case CookingPhase.HeatPot:return "Tap the glowing stove, then turn the knob to MEDIUM.";
            case CookingPhase.Garlic:return "Step 1: Add prepared garlic to the warm pot.";
            case CookingPhase.Turmeric:return "Step 2: Add prepared luyang dilaw (turmeric).";
            case CookingPhase.Meat:return "Step 3: Add chicken for the prototype's simplified searing step.";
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
