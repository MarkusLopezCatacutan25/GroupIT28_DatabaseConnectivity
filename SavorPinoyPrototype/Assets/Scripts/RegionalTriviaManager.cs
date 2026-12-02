using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class RegionalTriviaManager : MonoBehaviour
{
    [SerializeField] private TMP_Text regionTitleText, questionText, timerText, feedbackBanner;
    [SerializeField] private Button[] optionButtons;
    [SerializeField] private Button proceedToKitchenBtn;
    [SerializeField] private Sprite mapGraphic;
    private ProvinceQuestion question;
    private TMP_Text answerHeading,rewardNote;
    private Image resultBanner,explanationCard,rewardChip,timerBack;
    private RectTransform optionsRoot;
    private int selectedChoice=-1;
    public string SelectedProvince { get; private set; }="Batangas";
    public void SelectProvince(string province){SelectedProvince=province;regionTitleText.text="CALABARZON / "+province;}
    private float remaining=30;
    private bool resolved, loading, paused, started;
    private UnityAction[] handlers;
    private RectTransform safeRoot, modal, designRoot;
    private Rect lastSafe;
    private Vector2Int lastSize;
    private Material readableText;
    private void Start()
    {
        if(!ChefAccessSession.HasAccess){SceneManager.LoadScene("MainMenu");return;}
        if (!regionTitleText || !questionText || !timerText || !feedbackBanner || !proceedToKitchenBtn || optionButtons==null || optionButtons.Length!=4)
        { Debug.LogError("Trivia Hub references must be assigned to its existing custom UI."); enabled=false; return; }
        for (int i=0;i<4;i++) if (!optionButtons[i] || !optionButtons[i].GetComponentInChildren<TMP_Text>(true)) { Debug.LogError("Trivia option is missing its TMP label."); enabled=false; return; }
        GameSessionState.ResetBuffs(); question=ProvinceTrivia.For("Batangas")[0];
        regionTitleText.text="CALABARZON / Explore a food heritage trail";
        questionText.text=question.Prompt; feedbackBanner.text="Adobo sa Dilaw\nCorrect answer: +15s preparation time and 1.25x final score.";
        handlers=new UnityAction[4];
        for (int i=0;i<4;i++) { int choice=i; handlers[i]=()=>Answer(choice); optionButtons[i].onClick.AddListener(handlers[i]); optionButtons[i].GetComponentInChildren<TMP_Text>(true).text=question.Options[i]; optionButtons[i].interactable=true; }
        proceedToKitchenBtn.gameObject.SetActive(false); proceedToKitchenBtn.onClick.AddListener(Proceed);
        SetupLayout(); var zoom=GetComponent<RegionalMapZoomManager>(); if(!zoom)zoom=gameObject.AddComponent<RegionalMapZoomManager>(); zoom.Initialize(this,designRoot,modal,mapGraphic); ApplySafeArea();
        modal.GetComponent<Image>().color=Color.white;
        readableText=new Material(questionText.fontSharedMaterial);readableText.SetFloat("_OutlineWidth",0);readableText.SetFloat("_FaceDilate",0);
        readableText.DisableKeyword("UNDERLAY_ON");readableText.DisableKeyword("UNDERLAY_INNER");
        foreach(TMP_Text text in designRoot.GetComponentsInChildren<TMP_Text>(true)){text.fontSharedMaterial=readableText;text.fontStyle=FontStyles.Bold;}
        regionTitleText.color=new Color(1,.95f,.79f);
    }
    // Hover (mouse) and press (touch) feedback. Disabled buttons keep their own colours for answer results.
    private static void Highlight(Button b)
    {
        if(!b.targetGraphic)b.targetGraphic=b.GetComponent<Image>();b.transition=Selectable.Transition.ColorTint;
        ColorBlock tint=b.colors;tint.normalColor=Color.white;tint.highlightedColor=new Color(1,.88f,.58f);tint.pressedColor=new Color(.84f,.68f,.40f);tint.selectedColor=Color.white;tint.disabledColor=Color.white;tint.colorMultiplier=1;tint.fadeDuration=.08f;b.colors=tint;
    }
    public TMP_FontAsset Font => questionText.font;
    public RectTransform Modal => modal;
    public Button ProceedButton => proceedToKitchenBtn;
    public void CancelTrivia()
    {
        started=false;resolved=false;loading=false;remaining=30;GameSessionState.ResetBuffs();
        if(modal)modal.gameObject.SetActive(false);
        if(timerBack)timerBack.gameObject.SetActive(false);
        if(timerText)timerText.text="";
        if(proceedToKitchenBtn)proceedToKitchenBtn.gameObject.SetActive(false);
    }
    public bool LoadTriviaForRegion(string region)
    {
        if(region!="CALABARZON" || started || !modal || !modal.gameObject.activeInHierarchy)return false;
        GameSessionState.BeginRun(SelectedProvince);var bank=ProvinceTrivia.ForDish(GameSessionState.SelectedDishId);question=bank[Random.Range(0,bank.Length)];
        questionText.text=question.Prompt;remaining=30;resolved=false;loading=false;started=true;selectedChoice=-1;
        feedbackBanner.text="Answer correctly to unlock "+GameSessionState.SelectedRecipe.Dish+".";
        for(int i=0;i<4;i++){optionButtons[i].interactable=true;optionButtons[i].GetComponentInChildren<TMP_Text>(true).text=question.Options[i];}
        ShowQuestion();proceedToKitchenBtn.interactable=true;proceedToKitchenBtn.gameObject.SetActive(false);if(timerBack)timerBack.gameObject.SetActive(true);timerText.text="Time: 30s";return true;
    }
    public void PlaceSplitModal(RectTransform panel)
    {
        Place(panel,new Vector2(.5f,.5f),Vector2.zero,new Vector2(860,880));
        Place(questionText.rectTransform,new Vector2(.5f,.5f),new Vector2(0,158),new Vector2(600,112));questionText.fontSize=30;questionText.fontStyle=FontStyles.Bold;questionText.characterSpacing=0;questionText.wordSpacing=0;questionText.lineSpacing=-4;questionText.enableAutoSizing=true;questionText.fontSizeMin=24;questionText.fontSizeMax=34;questionText.color=new Color(.24f,.12f,.05f);
        timerText.transform.SetParent(designRoot,false);timerText.gameObject.name="TimerBadge";
        Place(timerText.rectTransform,new Vector2(.5f,.5f),new Vector2(680,465),new Vector2(240,65));timerText.fontSize=34;timerText.fontStyle=FontStyles.Bold;timerText.enableAutoSizing=true;timerText.fontSizeMin=18;timerText.fontSizeMax=34;timerText.textWrappingMode=TextWrappingModes.NoWrap;timerText.color=new Color(1f,.92f,.70f);timerBack=PrototypeUI.Panel("TimerBadgeBack",designRoot,680,465,250,70,new Color(.24f,.11f,.05f,.95f));timerBack.raycastTarget=false;timerBack.transform.SetSiblingIndex(timerText.transform.GetSiblingIndex());timerBack.gameObject.SetActive(false);
        optionsRoot=optionButtons[0].transform.parent as RectTransform;
        Place(optionsRoot,new Vector2(.5f,.5f),new Vector2(0,-30),new Vector2(600,270));var stack=optionsRoot.GetComponent<VerticalLayoutGroup>();if(stack){stack.spacing=14;stack.childAlignment=TextAnchor.MiddleCenter;}
        foreach(Button b in optionButtons){Highlight(b);TMP_Text label=b.GetComponentInChildren<TMP_Text>(true);label.fontSize=28;label.fontStyle=FontStyles.Bold;label.richText=true;LayoutElement le=b.GetComponent<LayoutElement>();if(le){le.minHeight=56;le.preferredHeight=56;}var edge=b.GetComponent<Outline>()??b.gameObject.AddComponent<Outline>();edge.effectColor=new Color(.38f,.18f,.06f);edge.effectDistance=new Vector2(2,-2);var lift=b.GetComponent<Shadow>()==edge?b.gameObject.AddComponent<Shadow>():b.GetComponent<Shadow>();}
        resultBanner=PrototypeUI.Panel("TriviaResultBanner",panel,0,92,600,66,new Color(.18f,.55f,.25f));resultBanner.raycastTarget=false;resultBanner.gameObject.SetActive(false);
        explanationCard=PrototypeUI.Panel("TriviaExplanationCard",panel,0,-62,600,230,new Color(1f,.97f,.88f));explanationCard.raycastTarget=false;var cardEdge=explanationCard.gameObject.AddComponent<Outline>();cardEdge.effectColor=new Color(.62f,.42f,.18f);cardEdge.effectDistance=new Vector2(3,-3);explanationCard.transform.SetParent(feedbackBanner.transform.parent,false);explanationCard.transform.SetSiblingIndex(feedbackBanner.transform.GetSiblingIndex());explanationCard.gameObject.SetActive(false);
        rewardChip=PrototypeUI.Panel("TriviaRewardChip",panel,0,-212,470,46,new Color(.93f,.74f,.38f));rewardChip.raycastTarget=false;rewardChip.gameObject.SetActive(false);
        answerHeading=PrototypeUI.Text("TriviaAnswerHeading",panel,"",0,92,600,60,32);answerHeading.fontStyle=FontStyles.Bold;answerHeading.gameObject.SetActive(false);
        rewardNote=PrototypeUI.Text("TriviaRewardNote",panel,"",0,-212,460,42,21);rewardNote.fontStyle=FontStyles.Bold;rewardNote.gameObject.SetActive(false);
        Place(proceedToKitchenBtn.transform as RectTransform,new Vector2(.5f,0),new Vector2(0,25),new Vector2(700,75));
        proceedToKitchenBtn.GetComponentInChildren<TMP_Text>(true).fontSize=28;Highlight(proceedToKitchenBtn);
        ShowQuestion();
    }
    private void ShowQuestion()
    {
        if(!optionsRoot)return;optionsRoot.gameObject.SetActive(true);answerHeading.gameObject.SetActive(false);rewardNote.gameObject.SetActive(false);resultBanner.gameObject.SetActive(false);explanationCard.gameObject.SetActive(false);rewardChip.gameObject.SetActive(false);
        Place(feedbackBanner.rectTransform,new Vector2(.5f,.5f),new Vector2(0,-185),new Vector2(620,45));feedbackBanner.enableAutoSizing=false;feedbackBanner.fontSize=22;
        feedbackBanner.text="Choose one answer.";timerText.color=new Color(1f,.92f,.70f);feedbackBanner.color=new Color(.23f,.12f,.05f);
        for(int i=0;i<4;i++){optionButtons[i].image.color=Color.white;var label=optionButtons[i].GetComponentInChildren<TMP_Text>(true);label.color=new Color(.18f,.10f,.05f);label.text="<color=#8A2E0A>"+((char)('A'+i))+".</color>  "+question.Options[i];}
    }
    private void ShowAnswer(string outcome)
    {
        optionsRoot.gameObject.SetActive(false);answerHeading.gameObject.SetActive(true);rewardNote.gameObject.SetActive(true);resultBanner.gameObject.SetActive(true);explanationCard.gameObject.SetActive(true);rewardChip.gameObject.SetActive(true);
        bool correct=outcome=="Correct";answerHeading.text=correct?"CORRECT! RECIPE UNLOCKED":outcome=="TimedOut"?"TIME'S UP / TRY AGAIN":"LET'S TRY AGAIN";
        Color tone=correct?new Color(.18f,.55f,.25f):new Color(.72f,.22f,.12f);resultBanner.color=tone;answerHeading.color=Color.white;
        Place(feedbackBanner.rectTransform,new Vector2(.5f,.5f),new Vector2(0,-62),new Vector2(560,210));feedbackBanner.fontSize=24;feedbackBanner.richText=true;feedbackBanner.lineSpacing=4;feedbackBanner.color=new Color(.24f,.12f,.05f);
        feedbackBanner.text=(!correct&&selectedChoice>=0?"<color=#A3341A>You chose: "+question.Options[selectedChoice]+"</color>\n":"")+"<b>Answer: <color=#1F6B33>"+question.Options[question.Correct]+"</color></b>\n\n<size=90%>"+question.Explanation+"</size>";
        rewardNote.text=correct?"+15s timed prep   |   1.25x score bonus":"Read the explanation, then try again.";rewardNote.color=new Color(.24f,.12f,.05f);
        timerText.text=correct?"Ready to cook":"Try again";timerText.color=correct?new Color(.56f,.95f,.58f):new Color(1f,.62f,.52f);
    }
    private void SetupLayout()
    {
        Canvas canvas=GetComponent<Canvas>();
        if (!canvas) canvas=GetComponentInParent<Canvas>();
        if (!canvas) return;
        CanvasScaler scaler=canvas.GetComponent<CanvasScaler>();
        if(scaler){scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;}
        safeRoot=new GameObject("SafeAreaRoot",typeof(RectTransform)).GetComponent<RectTransform>();safeRoot.SetParent(canvas.transform,false);
        // Reuse every authored graphic and button; only constrain readable content bounds.
        designRoot=PrototypeUI.Rect("Scene2Design",safeRoot,0,0,1840,1000);
        PrototypeUI.Panel("MapHeadingWood",designRoot,0,465,960,70,new Color(.24f,.115f,.055f)).raycastTarget=false;
        regionTitleText.transform.SetParent(designRoot,false);
        modal=questionText.transform.parent as RectTransform;modal.SetParent(designRoot,false);
        Place(regionTitleText.rectTransform,new Vector2(.5f,.5f),new Vector2(0,465),new Vector2(900,70));
        regionTitleText.fontSize=28;regionTitleText.alignment=TextAlignmentOptions.Center;
        Place(modal,new Vector2(.5f,.5f),new Vector2(0,-40),new Vector2(1586,900));
        Place(questionText.rectTransform,new Vector2(.5f,1),new Vector2(0,-235),new Vector2(1060,110));questionText.fontSize=38;
        Place(timerText.rectTransform,new Vector2(1,1),new Vector2(-195,-145),new Vector2(240,60));timerText.fontSize=30;
        RectTransform options=optionButtons[0].transform.parent as RectTransform;Place(options,new Vector2(.5f,.5f),new Vector2(0,-35),new Vector2(900,330));
        foreach(Button b in optionButtons){TMP_Text label=b.GetComponentInChildren<TMP_Text>(true);label.fontSize=32;label.alignment=TextAlignmentOptions.Center;label.color=new Color(.18f,.10f,.05f);LayoutElement le=b.GetComponent<LayoutElement>();if(le){le.minHeight=70;le.preferredHeight=70;}}
        feedbackBanner.transform.SetParent(modal,false);Place(feedbackBanner.rectTransform,new Vector2(.5f,0),new Vector2(0,165),new Vector2(1050,130));feedbackBanner.fontSize=26;feedbackBanner.alignment=TextAlignmentOptions.Center;
        proceedToKitchenBtn.transform.SetParent(modal,false);Place(proceedToKitchenBtn.transform as RectTransform,new Vector2(.5f,0),new Vector2(0,55),new Vector2(600,65));
        TMP_Text proceedLabel=proceedToKitchenBtn.GetComponentInChildren<TMP_Text>(true);if(proceedLabel){proceedLabel.text="Proceed to Kitchen";proceedLabel.fontSize=30;}
    }
    private static void Place(RectTransform r,Vector2 anchor,Vector2 pos,Vector2 size){r.anchorMin=r.anchorMax=anchor;r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;}
    private void ApplySafeArea()
    {
        if(!safeRoot || Screen.width==0 || Screen.height==0)return;
        Rect area=Screen.safeArea;lastSafe=area;lastSize=new Vector2Int(Screen.width,Screen.height);
        safeRoot.anchorMin=new Vector2(area.x/Screen.width,area.y/Screen.height);safeRoot.anchorMax=new Vector2(area.xMax/Screen.width,area.yMax/Screen.height);safeRoot.offsetMin=safeRoot.offsetMax=Vector2.zero;
        Canvas.ForceUpdateCanvases();float factor=Mathf.Min((safeRoot.rect.width-30)/1840,(safeRoot.rect.height-30)/1000);designRoot.localScale=Vector3.one*Mathf.Max(.2f,factor);
    }
    private void Update()
    {
        if(safeRoot && (lastSafe!=Screen.safeArea || lastSize!=new Vector2Int(Screen.width,Screen.height))) ApplySafeArea();
        if(!started || paused || resolved)return;remaining=Mathf.Max(0,remaining-Time.deltaTime);timerText.text="Time: "+Mathf.CeilToInt(remaining)+"s";if(remaining<=0)Resolve("TimedOut");
    }
    private void Answer(int choice){if(!started||resolved||paused)return;if(remaining<=0){Resolve("TimedOut");return;}selectedChoice=choice;Resolve(choice==question.Correct?"Correct":"Wrong");}
    private void Resolve(string outcome)
    {
        if(resolved)return;resolved=true;SavorAudio.Play(outcome=="Correct"?"SfxCorrect":"SfxWrong");
        if(outcome=="Correct"&&!GameSessionState.ResolveTrivia(question.Id,outcome))return;
        foreach(Button b in optionButtons)b.interactable=false;
        ShowAnswer(outcome);
        proceedToKitchenBtn.GetComponentInChildren<TMP_Text>(true).text=outcome=="Correct"?"Start "+GameSessionState.SelectedRecipe.Dish:"Try this question again";
        proceedToKitchenBtn.gameObject.SetActive(true);
    }
    private void Proceed()
    {
        if(!resolved||loading)return;
        if(!GameSessionState.TriviaAnsweredCorrectly){resolved=false;remaining=30;selectedChoice=-1;foreach(var b in optionButtons)b.interactable=true;proceedToKitchenBtn.gameObject.SetActive(false);ShowQuestion();timerText.text="Time: 30s";return;}
        if(!Application.CanStreamedLevelBeLoaded("CookingStage")){feedbackBanner.text="CookingStage is missing from the active Build Profile.";return;}
        loading=true;proceedToKitchenBtn.interactable=false;SceneManager.LoadScene("CookingStage");
    }
    private void OnApplicationPause(bool value){paused=value;}
    private void OnApplicationFocus(bool value){if(value)paused=false;}
    private void OnDestroy(){if(readableText)Destroy(readableText);if(handlers!=null)for(int i=0;i<4;i++)if(optionButtons[i])optionButtons[i].onClick.RemoveListener(handlers[i]);if(proceedToKitchenBtn)proceedToKitchenBtn.onClick.RemoveListener(Proceed);}
}
