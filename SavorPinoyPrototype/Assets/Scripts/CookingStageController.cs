using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// Owns one cooking session and routes user actions to its domain model.
public sealed class CookingStageController : MonoBehaviour
{
    private CookingStageView view;
    private CookingResultPresenter result;
    private IChefIdentity identity;
    private CookingAttempt attempt;
    private string runId,alias,lastUid;
    private bool correctTrivia,choosing=true,paused,shown,leaving;
    public CookingAttempt Attempt=>attempt;
    public void Initialize(CookingStageView view,CookingResultPresenter result,IChefIdentity identity,CookingAttempt attempt,string runId,bool trivia)
    {
        this.view=view;this.result=result;this.identity=identity;this.attempt=attempt;this.runId=runId;correctTrivia=trivia;
        view.ActionRequested+=Act;view.ModeRequested+=Choose;view.CutRequested+=Cut;view.FlameChanged+=Flame;
        result.RetryRequested+=Retry;result.ExitRequested+=Exit;Render();
    }
    private void Choose(bool timed)
    {
        if(!choosing)return;
        string display=(view.StartingAlias??"").Trim();
        if(!AttemptContract.ValidName(display)){view.SetModeFeedback("Enter a 1-24 character chef nickname. It is a display name, not your sign-in identity.");return;}
        alias=display;PlayerPrefs.SetString("SavorPinoy.ChefAlias",alias);PlayerPrefs.Save();
        attempt=new CookingAttempt(correctTrivia,timed,timed?240:120,GameSessionState.SelectedRecipe);choosing=false;view.ShowMode(false);Render();
    }
    private void Act(string action)
    {
        if(action=="exit"){Exit();return;}if(action=="pause"){Pause(true);return;}if(action=="resume"){Pause(false);return;}
        if(paused||choosing||attempt.Terminal)return;
        if(action.StartsWith("gather:",StringComparison.Ordinal))attempt.Gather(action.Substring(7));
        else if(action.StartsWith("prepare:",StringComparison.Ordinal))attempt.Prepare(action.Substring(8));
        else if(action.StartsWith("add:",StringComparison.Ordinal)){attempt.AddToPot(action.Substring(4));SavorAudio.Play("SfxPots",.6f);}
        else switch(action)
        {
            case "knife":attempt.ChooseKnife();break;case "spoon":attempt.ChooseWrongTool();break;
            case "warm":view.OpenStove();break;case "stir":attempt.Stir();break;case "lid":attempt.ToggleLid();break;case "plate":attempt.Plate();break;
            case "skip_wait":attempt.SkipWait();break;
        }
        Render();
    }
    private void Cut(double accuracy){if(paused||choosing)return;attempt.Cut(accuracy);SavorAudio.Play("SfxChop",.9f);Render();}
    private void Flame(float value){if(paused||choosing||attempt.Phase<CookingPhase.HeatPot)return;attempt.SetFlame(value);Render();}
    private void Update()
    {
        if(view==null||attempt==null)return;view.FitIfNeeded();
#if UNITY_EDITOR
        var kb=UnityEngine.InputSystem.Keyboard.current;
        if(kb!=null)
        {
            if(kb.f7Key.wasPressedThisFrame||kb.digit2Key.wasPressedThisFrame){DevJump(0);}
            if(kb.f8Key.wasPressedThisFrame||kb.digit5Key.wasPressedThisFrame){DevJump(3);}
            if(kb.f9Key.wasPressedThisFrame||kb.f10Key.wasPressedThisFrame||kb.digit3Key.wasPressedThisFrame){DevJump(1);}
            if(kb.digit1Key.wasPressedThisFrame){DevJump(-1);}
            if(kb.digit4Key.wasPressedThisFrame){DevJump(2);}
            if(kb.digit6Key.wasPressedThisFrame){attempt.DevJumpToSimmer();Render();}
        }
#endif
        // Time stands still while a beginner tip is open.
        if(!paused&&!choosing&&!attempt.Terminal){if(!view.TutorialBlocking)attempt.Advance(Time.unscaledDeltaTime);Render();}
        bool cooking=!paused&&!choosing&&!attempt.Terminal&&attempt.Flame>.05&&attempt.Phase>=CookingPhase.HeatPot;
        SavorAudio.SetLoops(cooking&&attempt.AdditionIndex>0&&attempt.Phase<CookingPhase.Simmer,cooking&&attempt.Phase==CookingPhase.Simmer,(float)attempt.Flame);
        if(lastUid!=identity.Uid){lastUid=identity.Uid;view.SetIdentity(lastUid);result.IdentityChanged();}
    }
#if UNITY_EDITOR
    public void DevJump(int mode)
    {
        if(attempt==null)return;
        if(choosing){choosing=false;view.ShowMode(false);}
        if(mode==-1)attempt.DevJumpToSink();
        else if(mode==0)attempt.DevJumpToFirstCut();
        else if(mode==1)attempt.DevSkipPreparation();
        else if(mode==2)attempt.DevJumpToSear();
        else if(mode==3)attempt.DevFinishCooking();
        Render();
    }
#endif
    private void Render()
    {
        view.Render(attempt,paused,choosing);
        if(attempt.Terminal&&!shown){shown=true;SavorAudio.Play(attempt.Phase==CookingPhase.Success?"SfxCorrect":"SfxWrong");paused=false;view.ShowTerminal();result.Show(attempt,runId,alias);}
    }
    private void Pause(bool value){if(view==null||attempt==null||attempt.Terminal)return;paused=value;view.ShowPause(value);Render();}
    private void OnApplicationPause(bool value){if(value)Pause(true);}
    private void OnApplicationFocus(bool value){if(!value)Pause(true);}
    private void Retry(){Leave("RegionalTriviaHub");}private void Exit(){Leave("MainMenu");}
    private void Leave(string scene){if(leaving)return;leaving=true;SceneManager.LoadScene(scene);}
    private void OnDestroy()
    {
        SavorAudio.SetLoops(false,false,0);
        if(view!=null){view.ActionRequested-=Act;view.ModeRequested-=Choose;view.CutRequested-=Cut;view.FlameChanged-=Flame;}
        if(result!=null){result.RetryRequested-=Retry;result.ExitRequested-=Exit;result.Dispose();}
    }
}
