using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using MuseumOfLies.Common;
using MuseumOfLies.CentralHall;
using MuseumOfLies.TruthRoom;
using MuseumOfLies.EditorTools;
using static MuseumOfLies.EditorTools.MuseumIntegrationBuilder;

public static class FinalCheck
{
    public static void Run()
    {
        MuseumSession.ValidationMode = true;
        var lib = MuseumNarrativeKit.BuildDialogues();
        AssetDatabase.SaveAssets();
        foreach(var d in lib.dialogues)
            foreach(var line in d.lines)
                if(!line.clip && !line.skipPlayback) Debug.LogWarning("Missing clip: "+d.dialogueId);
        EditorBuildSettings.scenes=Scenes.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
        MuseumOfLies.Entrance.EditorTools.EntranceSceneBuilder.Build();
        MuseumOfLies.CentralHall.EditorTools.CentralHallSceneBuilder.Build();
        Views();
        BuildTruth();
        var c = Object.FindFirstObjectByType<TruthRoomController>();
        if(c.AtMark(Vector3.zero) || !c.AtMark(new Vector3(0,1.65f,2)) || c.AtMark(new Vector3(.6f,1.6f,2))) throw new System.Exception("Case trigger");
        Object.FindFirstObjectByType<SubtitleDisplay>().group.alpha=0;
        Capture("../exit-registration.png",new Vector3(0,1.62f,-2.6f),new Vector3(0,1.3f,2),55);
        foreach(var path in Scenes.Skip(2).Take(3))
        {
            var scene=EditorSceneManager.OpenScene(path);
            
            AddSafety();
            foreach(var label in Object.FindFirstObjectByType<MuseumSafetyMenu>().panel.GetComponentsInChildren<TMPro.TMP_Text>(true))
                {
                    label.text=label.text.Replace("이동 속도  1.8 m/s","스틱 이동 속도  2.2 m/s").Replace("느림 1.2","느리게 1.5").Replace("기본 1.8","보통 2.2").Replace("빠름 2.4","빠르게 2.7");
                    PrefabUtility.RecordPrefabInstancePropertyModifications(label);
                }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        ValidateOrders();
        AssetDatabase.SaveAssets();
        Debug.Log("FINAL CHECK PASS");
    }
    public static void Views()
    {
        var hall=Object.FindFirstObjectByType<CentralHallController>();
        if(hall.gates.Count!=3 || Object.FindObjectsByType<AutoDoor>(FindObjectsSortMode.None).Length!=4) throw new System.Exception("Doors");
        Object.FindFirstObjectByType<SubtitleDisplay>().group.alpha=0;
        Capture("../exit-front.png",new Vector3(0,1.65f,-1.6f),new Vector3(0,2.3f,6),53);
        Capture("../exit-entry.png",hall.defaultSpawn.position+Vector3.up*1.65f,new Vector3(0,1.65f,6),89);
        Capture("../exit-overview.png",new Vector3(0,5.08f,-5.64f),new Vector3(0,1.1f,1.1f),72);
        MuseumSession.Begin(); MuseumSession.IssuePass(); MuseumSession.TagPass();
        foreach(var gate in hall.gates)
        {
            var id=MuseumSession.HallIds[gate.index];
            MuseumSession.CompleteExhibition(id); MuseumSession.RegisterModule(id);
            hall.Refresh();
            if(!hall.truthDoor.locked || hall.route.activeSelf) throw new System.Exception("Final door must stay locked until activation");
        }
        MuseumSession.ActivateFinal(); hall.Refresh();
        if(hall.truthDoor.locked || !hall.route.activeSelf) throw new System.Exception("Final door");
        Capture("../exit-open.png",new Vector3(0,1.62f,1),new Vector3(0,1.6f,-6),57);
        MuseumSession.Begin();
    }
    public static void Release()
    {
        Run();
        Apk();
    }
    public static void Apk()
    {
        foreach (var dependency in AssetDatabase.GetDependencies(Scenes))
            if (dependency.Contains("/02_Body/") || dependency.Contains("/Audio/MOL/body_") ||
                dependency.Contains("/Audio/MOL/truth_") && !dependency.EndsWith("truth_end_thanks_0.wav"))
                throw new System.Exception("Legacy dependency " + dependency);
        Debug.Log("Verified scene dependencies");
        var report=BuildPipeline.BuildPlayer(Scenes,"../MuseumOfLies-ExitAuthorization.apk",BuildTarget.Android,BuildOptions.None);
        Debug.Log("APK RESULT "+report.summary.result);
        if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new System.Exception("Android build failed");
    }
}
