using UnityEditor;
using UnityEditor.SceneManagement;

// Developer shortcut: play the cooking stage directly with a chosen dish (editor only),
// and ensure Unity opens MainMenu cleanly at startup before pressing Play.
[InitializeOnLoad]
public static class SavorPinoyKitchenTest
{
    private const string OpenedKey="SavorPinoy.OpenedMainMenu";
    static SavorPinoyKitchenTest()
    {
        EditorApplication.delayCall+=()=>
        {
            if(SessionState.GetBool(OpenedKey,false))return;
            SessionState.SetBool(OpenedKey,true);
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            var active=EditorSceneManager.GetActiveScene();
            if(active.path!="Assets/Scenes/MainMenu.unity"&&!active.isDirty&&System.IO.File.Exists("Assets/Scenes/MainMenu.unity"))
                EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        };
    }
    private static void Play(string id)
    {
        if(EditorApplication.isPlaying)return;
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorPrefs.SetString(DevKitchenShortcut.Key,id);
        EditorSceneManager.OpenScene("Assets/Scenes/CookingStage.unity");EditorApplication.isPlaying=true;
    }
    [MenuItem("SavorPinoy/DEV-01/Test Kitchen/Lomi %#&F5")] public static void Lomi()=>Play(RecipePlan.Lomi.Id);
    [MenuItem("SavorPinoy/DEV-01/Test Kitchen/Adobo sa Dilaw %#&F6")] public static void Adobo()=>Play(RecipePlan.Batangas.Id);
    [MenuItem("SavorPinoy/DEV-01/Test Kitchen/Pancit Habhab %#&F7")] public static void Habhab()=>Play(RecipePlan.Quezon.Id);
    [MenuItem("SavorPinoy/DEV-01/Test Kitchen/Hardinera %#&F8")] public static void Hardinera()=>Play(RecipePlan.Hardinera.Id);
    [MenuItem("SavorPinoy/DEV-01/QA Jump/0. Prep Wash (Sink)")] public static void JumpSink()=>Jump(-1);
    [MenuItem("SavorPinoy/DEV-01/QA Jump/1. Cut Step")] public static void JumpCut()=>Jump(0);
    [MenuItem("SavorPinoy/DEV-01/QA Jump/2. Stove (HeatPot)")] public static void JumpStove()=>Jump(1);
    [MenuItem("SavorPinoy/DEV-01/QA Jump/3. Sear & Stir")] public static void JumpSear()=>Jump(2);
    [MenuItem("SavorPinoy/DEV-01/QA Jump/4. Plate")] public static void JumpPlate()=>Jump(3);
    private static void Jump(int mode){if(!EditorApplication.isPlaying)return;var c=UnityEngine.Object.FindFirstObjectByType<CookingStageController>();if(c)c.DevJump(mode);}
}
