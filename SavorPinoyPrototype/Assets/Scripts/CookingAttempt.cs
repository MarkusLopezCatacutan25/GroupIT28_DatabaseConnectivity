using System;
using System.Collections.Generic;

// Unity-independent rules so sequence, timing, and grading can be verified without a scene.
public enum CookingPhase { Gather, Chop, HeatPot, Garlic, Turmeric, Meat, Sear, Vinegar, Simmer, Plate, Success, Failure }

public sealed class CookingAttempt
{
    public RecipePlan Recipe { get; }
    public PreparationProgress Preparation { get; }
    public int AdditionIndex { get; private set; }
    public string ExpectedIngredient => AdditionIndex<Recipe.Additions.Length ? Recipe.Additions[AdditionIndex] : null;
    public const double SimmerSeconds = 12;
    public CookingPhase Phase { get; private set; } = CookingPhase.Gather;
    public bool TimedChallenge { get; }
    public double PrepElapsed { get; private set; }
    public double CookElapsed { get; private set; }
    public double Elapsed => PrepElapsed + CookElapsed;
    public double Remaining { get; private set; }
    public double CookingRemaining => cookingRemaining;
    public double Heat { get; private set; } = 20;
    public double Flame { get; private set; }
    public double SimmerProgress { get; private set; }
    public double SearProgress { get; private set; }
    public double ScorchExposure { get; private set; }
    public int Cuts { get; private set; }
    public int Mistakes { get; private set; }
    public int Penalties { get; private set; }
    public int ScorchWarnings { get; private set; }
    public string Message { get; private set; } = "Gather garlic, turmeric, and chicken. Soy sauce is a distractor for this recipe.";
    public int FinalScore { get; private set; }
    public int Stars { get; private set; }
    public double CuttingAccuracy => Cuts == 0 ? 0 : accuracySum / Cuts;
    public int CuttingScore => (int)Math.Round(2500 * CuttingAccuracy, MidpointRounding.AwayFromZero);
    public int SequenceScore => Math.Max(0, 2500 - Mistakes * 250);
    public int ThermalScore => Math.Max(0, 2500 - (int)(ScorchExposure * 150));
    public int RawScore => Math.Max(0, CuttingScore + SequenceScore + ThermalScore - Penalties);
    public bool Terminal => Phase == CookingPhase.Success || Phase == CookingPhase.Failure;
    public bool KnifeSelected { get; private set; }
    // Sandok: in stir-fry and saute recipes the hold only progresses while the food is being stirred.
    public const double StirSeconds = 2.5;
    public double StirTime { get; private set; }
    public bool Stirring => StirTime > 0;
    public bool NeedsStir => Phase == CookingPhase.Sear && Recipe.StirAllowed && StirTime <= 0;
    public bool LidRemoved { get; private set; }
    public bool IsCovered => Phase == CookingPhase.Simmer && !LidRemoved;
    public bool CanStirNow => !Terminal && Phase >= CookingPhase.HeatPot && !IsCovered && ((Phase == CookingPhase.Sear || Phase == CookingPhase.Simmer) ? Recipe.StirAllowed : Phase > CookingPhase.HeatPot && Phase < CookingPhase.Plate);
    public string WrongIngredient { get; private set; }
    public int WrongCount { get; private set; }
    public float Multiplier { get; }
    private readonly HashSet<string> gathered = new HashSet<string>();
    private double accuracySum;
    private double cookingRemaining;
    private bool warningActive;
    private double frameAccumulator;

    public CookingAttempt(bool correctTrivia, bool timedChallenge=true, double prepSeconds=120, RecipePlan recipe=null)
    {
        Recipe=recipe??RecipePlan.Batangas; Preparation=new PreparationProgress(Recipe); cookingRemaining=Recipe.CookSeconds;
        Message="Gather the highlighted ingredients, then choose the knife.";
        TimedChallenge=timedChallenge;
        Remaining = prepSeconds + (correctTrivia ? 15 : 0);
        Multiplier = correctTrivia ? 1.25f : 1f;
    }
    public bool HasIngredient(string id) => gathered.Contains(id);
    public void Gather(string id)
    {
        if (Terminal || Phase != CookingPhase.Gather) return;
        if (Array.IndexOf(Recipe.Pantry,id)<0 || id==Recipe.Distractor) { WrongIngredient=id;WrongCount++;Error(RecipePlan.Name(id)+" is not used in "+Recipe.Dish+". Check the recipe steps on the left.",100,5); return; }
        if (!gathered.Add(id)) { Message = "That ingredient is already selected."; return; }
        Message = "Ingredients gathered: " + gathered.Count + "/"+Recipe.Required+". Choose the knife when ready.";
    }
    public void ChooseKnife()
    {
        if (Terminal || Phase != CookingPhase.Gather) return;
        KnifeSelected = true;
        if (gathered.Count != Recipe.Required) { Message = "Gather all required recipe ingredients before preparation."; return; }
        Phase = CookingPhase.Chop;
        Message = Preparation.Current.Instruction;
    }
    public void ChooseWrongTool()
    {
        if (!Terminal && (Phase == CookingPhase.Gather || Phase == CookingPhase.Chop)) Error("Use the knife for this preparation step, not the spoon.",100,5);
    }
    public void Prepare(string stepId)
    {
        if(Terminal||Phase!=CookingPhase.Chop||!Preparation.Gesture(stepId))return;
        FinishPreparationStep();
    }
    private void FinishPreparationStep()
    {
        if(Preparation.Complete){Phase=CookingPhase.HeatPot;Message="Preparation complete. Warm the "+Recipe.Container.ToLowerInvariant()+" to the marked cooking band.";}
        else Message=Preparation.Current.Instruction;
    }
    public void Cut(double accuracy)
    {
        if (Terminal || Phase != CookingPhase.Chop || !KnifeSelected || Preparation.Current==null || !Preparation.Current.IsCut) return;
        if (double.IsNaN(accuracy) || double.IsInfinity(accuracy)) return;
        accuracy = Math.Max(0, Math.Min(1, accuracy));
        if (accuracy < .6) { Error("Almost! Start at the top marker and drag straight down the green line.",100,0); return; }
        accuracySum += accuracy; Cuts++;Preparation.Cut();
        FinishPreparationStep();
    }
#if UNITY_EDITOR
    public void DevSkipPreparation(){if(Terminal||Phase>=CookingPhase.HeatPot)return;foreach(string id in Recipe.Pantry)if(id!=Recipe.Distractor)gathered.Add(id);KnifeSelected=true;Phase=CookingPhase.HeatPot;Message="(Editor test) Preparation skipped.";}
    public void DevJumpToSink(){if(Terminal||Phase>CookingPhase.Chop)return;foreach(string id in Recipe.Pantry)if(id!=Recipe.Distractor)gathered.Add(id);KnifeSelected=true;Phase=CookingPhase.Chop;Message=Preparation.Current?.Instruction??"";}
    public void DevJumpToFirstCut(){if(Terminal||Phase>CookingPhase.Chop)return;foreach(string id in Recipe.Pantry)if(id!=Recipe.Distractor)gathered.Add(id);KnifeSelected=true;Phase=CookingPhase.Chop;while(Preparation.Current!=null&&!Preparation.Current.IsCut)Preparation.Gesture(Preparation.Current.Id);Message=Preparation.Current?.Instruction??"";}
    public void DevJumpToSear(){if(Terminal)return;DevSkipPreparation();Flame=.55;Heat=72;Phase=CookingPhase.Garlic;while(AdditionIndex<Recipe.SearAfter)AddToPot(Recipe.Additions[AdditionIndex]);}
    public void DevJumpToSimmer(){if(Terminal)return;DevSkipPreparation();Flame=.55;Heat=72;AdditionIndex=Recipe.Additions.Length;Phase=CookingPhase.Simmer;LidRemoved=false;SimmerProgress=2;Message=Recipe.SimmerHint;}
    public void DevFinishCooking(){if(Terminal)return;AdditionIndex=Recipe.Additions.Length;Flame=0;Heat=72;Phase=CookingPhase.Plate;Message="Turn heat off and plate.";}
#endif
    public bool CanSkipWait => !TimedChallenge && !Terminal && (Phase == CookingPhase.Sear || Phase == CookingPhase.Simmer);
    public void SkipWait()
    {
        if(!CanSkipWait)return;
        if(Phase==CookingPhase.Sear){SearProgress=4;Phase=CookingPhase.Vinegar;Message=Recipe.SearLabel.Substring(0,1)+Recipe.SearLabel.Substring(1).ToLowerInvariant()+" wait skipped. Next: "+RecipePlan.Name(ExpectedIngredient)+".";}
        else if(Phase==CookingPhase.Simmer){SimmerProgress=SimmerSeconds;Phase=CookingPhase.Plate;Message="Simmer wait skipped. Turn the flame off and serve "+Recipe.Dish+".";}
    }
    public void SetFlame(double value) { if (!Terminal && !double.IsNaN(value) && !double.IsInfinity(value)) Flame = Math.Max(0,Math.Min(1,value)); }
    public void AddToPot(string id)
    {
        if (Terminal || Phase < CookingPhase.HeatPot || Phase >= CookingPhase.Plate) return;
        string expected=(Phase==CookingPhase.Garlic||Phase==CookingPhase.Turmeric||Phase==CookingPhase.Meat||Phase==CookingPhase.Vinegar)?ExpectedIngredient:null;
        if(id!=expected||expected==null)
        {
            WrongIngredient=id;WrongCount++;int step=Array.IndexOf(Recipe.Additions,id)+1;
            Error(expected==null?"Wait for the "+Recipe.SearLabel.ToLowerInvariant()+" to finish first.":"Not yet! Add "+RecipePlan.Name(expected)+" first. "+RecipePlan.Name(id)+" is step "+step+" of "+Recipe.Additions.Length+".",100,0);return;
        }
        if(Heat<55){Message="The container is too cool. Raise the flame first.";return;}
        AdditionIndex++;
        // Same phase order for every recipe: add, add, ..., one sear/saute hold, add, ..., simmer/steam.
        if(AdditionIndex>=Recipe.Additions.Length){Phase=CookingPhase.Simmer;LidRemoved=false;Message=Recipe.SimmerHint;}
        else if(AdditionIndex==Recipe.SearAfter){Phase=CookingPhase.Sear;Message=Recipe.SearHint+(Recipe.StirAllowed?" Stir with the sandok.":"");}
        else{Phase=Recipe.SearAfter>0&&AdditionIndex<Recipe.SearAfter?(AdditionIndex==1?CookingPhase.Turmeric:CookingPhase.Meat):CookingPhase.Vinegar;Message="Next: "+RecipePlan.Name(ExpectedIngredient)+".";}
    }

    public void ToggleLid()
    {
        if(Terminal||Phase!=CookingPhase.Simmer)return;
        if(!LidRemoved&&!Recipe.StirAllowed){WrongCount++;Message="Keep the "+Recipe.Container.ToLowerInvariant()+" covered during this simmer — leave it undisturbed.";return;}
        LidRemoved=!LidRemoved;
        Message=LidRemoved?"Lid removed — you can now stir gently with the sandok.":"Lid placed back on the "+Recipe.Container.ToLowerInvariant()+".";
    }
    public void Stir()
    {
        if (Terminal || Phase < CookingPhase.HeatPot) return;
        if (IsCovered) { WrongCount++; Message = Recipe.StirAllowed ? "Remove the lid first before stirring!" : "Pot is covered — leave this simmer undisturbed."; return; }
        if ((Phase == CookingPhase.Sear || Phase == CookingPhase.Simmer) && !Recipe.StirAllowed)
        {
            if (Phase == CookingPhase.Simmer) { Error(Recipe.NoStirMessage,500,0); return; }
            Message = "Do not stir — let it sear undisturbed."; return;
        }
        StirTime = StirSeconds;
        if (Phase == CookingPhase.Sear) Message = Recipe.StirAllowed ? "Stirring with the sandok. Keep the heat in the 60-85 band." : Recipe.SearHint;
    }
    private void Error(string message,int penalty,double seconds)
    {
        if (Terminal) return;
        Mistakes++; Penalties += penalty; Remaining = Math.Max(0,Remaining-(TimedChallenge ? seconds : 0)); Message = message;
        if (TimedChallenge && Remaining <= 0 && (Phase == CookingPhase.Gather || Phase == CookingPhase.Chop)) Fail("Preparation time expired. Retry and choose the correct ingredients and tools.");
    }
    public void Advance(double seconds)
    {
        if (Terminal || seconds <= 0 || double.IsNaN(seconds) || double.IsInfinity(seconds)) return;
        if (Phase <= CookingPhase.Chop) PrepElapsed += seconds; else CookElapsed += seconds;
        frameAccumulator += Math.Min(seconds, .5);
        while (frameAccumulator >= .02 && !Terminal) { Step(.02); frameAccumulator -= .02; }
    }
    private void Step(double dt)
    {
        if (Phase == CookingPhase.Gather || Phase == CookingPhase.Chop)
        {
            if (TimedChallenge) Remaining = Math.Max(0,Remaining-dt);
            if (TimedChallenge && Remaining <= 0) Fail("Preparation time expired. Retry for a fresh attempt.");
            return;
        }
        if (TimedChallenge) cookingRemaining -= dt;
        if (TimedChallenge && cookingRemaining <= 0) { Fail("Cooking time expired. Follow the recipe objectives and heat band."); return; }
        // Abstract heat index, not Celsius or a physical cooking-safety model.
        Heat += ((20 + Flame * 90) - Heat) * dt / 4;
        bool hot = Heat > 95;
        if (hot && !warningActive) { ScorchWarnings++; Message = "Scorch warning! Lower the flame early; the "+Recipe.Container.ToLowerInvariant()+" retains heat."; }
        warningActive = hot;
        if (hot) ScorchExposure += dt;
        if (ScorchExposure >= 3) { Fail("Burnt dish: the "+Recipe.Container.ToLowerInvariant()+" stayed too hot. Lower heat earlier to account for retained heat."); return; }
        if (Phase == CookingPhase.HeatPot && Heat >= 60) { Phase = CookingPhase.Garlic; Message = "Container ready. Drag the "+RecipePlan.Name(ExpectedIngredient).ToLowerInvariant()+" into the opening."; }
        StirTime = Math.Max(0, StirTime - dt);
        if (Phase == CookingPhase.Sear && Heat >= 60 && Heat <= 85 && (!Recipe.StirAllowed || StirTime > 0))
        {
            SearProgress = Math.Min(4,SearProgress+dt);
            if (SearProgress >= 4) { Phase = CookingPhase.Vinegar; Message = Recipe.SearLabel.Substring(0,1)+Recipe.SearLabel.Substring(1).ToLowerInvariant()+" complete. Next: "+RecipePlan.Name(ExpectedIngredient)+"."; }
        }
        if (Phase == CookingPhase.Simmer && Heat >= 60 && Heat <= 85)
        {
            SimmerProgress = Math.Min(SimmerSeconds,SimmerProgress+dt);
            if (SimmerProgress >= SimmerSeconds) { Phase = CookingPhase.Plate; Message = "Cooking complete. Turn the flame off and serve "+Recipe.Dish+"."; }
        }
    }
    public void Plate()
    {
        if (Phase != CookingPhase.Plate) return;
        if (Flame > .01) { Message = "Turn the flame off before plating."; return; }
        FinalScore = (int)Math.Round(RawScore * Multiplier,MidpointRounding.AwayFromZero);
        // Judge skill with raw performance, not trivia-inflated points.
        Stars = RawScore >= 7000 && Mistakes == 0 && CuttingAccuracy >= .85 && ScorchWarnings == 0 ? 3 : RawScore >= 5500 && Mistakes <= 1 && CuttingAccuracy >= .70 ? 2 : RawScore >= 4000 && Mistakes <= 2 ? 1 : 0;
        Phase = Stars > 0 ? CookingPhase.Success : CookingPhase.Failure;
        Flame = 0;
        Message = Stars > 0 ? "Completed! Review your cooking skills and trivia bonus separately." : "Procedure completed, but too many mistakes. Review the breakdown and retry.";
    }
    public void Fail(string reason) { if (Terminal) return; Phase=CookingPhase.Failure; FinalScore=0; Stars=0; Flame=0; Message=reason; }
}
