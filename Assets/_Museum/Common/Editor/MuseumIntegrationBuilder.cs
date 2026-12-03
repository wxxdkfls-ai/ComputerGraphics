using System;
using System.Collections.Generic;
using System.Linq;
using MuseumOfLies.Common;
using MuseumOfLies.TruthRoom;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace MuseumOfLies.EditorTools
{
    /// <summary>Reproducible integration scenes and 24-order regression check; no fabricated visitor data.</summary>
    public static class MuseumIntegrationBuilder
    {
        const string Root="Assets/_Museum/";
        const string RigPath="Assets/Samples/XR Interaction Toolkit/3.7.0/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
        public static readonly string[] Scenes={Root+"Halls/00_Entrance/Entrance.unity",Root+"Halls/00_CentralHall/CentralHall.unity",Root+"Halls/01_Weight/Weight.unity",Root+"Halls/02_Body/Body.unity",Root+"Halls/03_Ability/Ability.unity",Root+"Halls/04_DoNothing/DoNothing.unity",Root+"Halls/05_TruthRoom/TruthRoom.unity"};
        public static TMP_Text Text(Transform parent,string name,string value,float size,float x,float y,float w,float h)
        {
            var t=MuseumUIBuilder.Text(name,parent,MuseumUIBuilder.KrRegular,size,MuseumPalette.Charcoal,TextAlignmentOptions.TopLeft,value);
            MuseumUIBuilder.TopLeft(t.rectTransform,x,y,w,h); return t;
        }
        public static MuseumButton Button(Transform parent,string label,float x,float y,float w=430,float h=84)
        {
            var p=AssetDatabase.LoadAssetAtPath<GameObject>(MuseumUIBuilder.Dir+"UI_Button_Primary.prefab");
            var go=(GameObject)PrefabUtility.InstantiatePrefab(p,parent);
            MuseumUIBuilder.TopLeft((RectTransform)go.transform,x,y,w,h);
            var b=go.GetComponent<MuseumButton>();b.SetText(label,"");return b;
        }
        static Transform Panel(string name,Vector3 pos,float yaw,float width,float height)
        {
            var c=MuseumUIBuilder.WorldCanvas(name,width,height,true);c.position=pos;c.rotation=Quaternion.Euler(0,yaw,0);
            MuseumUIBuilder.Stretch(MuseumUIBuilder.Img("Background",c,MuseumPalette.Ivory,true).rectTransform);return c;
        }
        static GameObject Box(string n,Vector3 p,Vector3 size,Material m)
        { return MuseumEnvironmentKit.WorldBox(n,null,p,size,m,4f); }
        static void Shell(string name)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            MuseumEnvironmentKit.ApplyGalleryLighting();
            Box("Floor",new Vector3(0,-0.05f,2),new Vector3(12,0.1f,14),MuseumEnvironmentKit.Mat("GalleryFloor"));
            Box("Ceiling",new Vector3(0,4.55f,2),new Vector3(12,0.1f,14),MuseumEnvironmentKit.Mat("GalleryCeiling"));
            MuseumEnvironmentKit.LinearCeiling(null,12f,14f,4.5f,2f);
            Box("Back",new Vector3(0,2.25f,-5),new Vector3(12,4.5f,0.2f),MuseumEnvironmentKit.Mat("GalleryWall"));
            Box("Front",new Vector3(0,2.25f,9),new Vector3(12,4.5f,0.2f),MuseumEnvironmentKit.Mat("GalleryWall"));
            foreach(int sign in new[]{-1,1}) Box("Side",new Vector3(sign*6,2.25f,2),new Vector3(0.2f,4.5f,14),MuseumEnvironmentKit.Mat("GalleryWall"));
            var origin=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(RigPath));
            var rig=new GameObject("Systems").AddComponent<XRRig>();rig.origin=origin.transform;rig.locomotion=XRRig.LocomotionMode.LeftStickWalk;rig.Resolve();
            new GameObject("EventSystem",typeof(UnityEngine.EventSystems.EventSystem),typeof(XRUIInputModule));
            MuseumNarrativeKit.AddDialogueSystem();MuseumNarrativeKit.AddTerminal(null,new Vector3(-4.5f,0,0),25);
            AddSafety();
        }
        public static void AddSafety()
        {
            if(UnityEngine.Object.FindFirstObjectByType<MuseumSafetyMenu>()) return;
            var menu=new GameObject("MuseumSafetyMenu").AddComponent<MuseumSafetyMenu>();
            var p=Panel("SafetyMenu",new Vector3(0,1.5f,1.5f),0,1100,560);menu.panel=p.gameObject;
            Text(p,"Title","体験の中断 / 체험 중단",46,50,35,1000,70).text="체험 중단 · 실제 안전 메뉴";
            Text(p,"Info","왼쪽 메뉴 버튼 / Esc로 즉시 열기·닫기\n대기 중에는 게임 시간이 멈춥니다. 실제 움직임은 자유입니다.",30,50,125,1000,120);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(Button(p,"계속하기",50,280).Button.onClick,menu.Toggle);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(Button(p,"중앙 홀로 중단·복귀",550,280).Button.onClick,menu.ReturnHall);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(Button(p,"관람 종료",50,400).Button.onClick,menu.EndVisit);
            var preview=Button(p,"개발용: 진실의 방 미리보기",550,400);
            menu.developmentPreview=preview.gameObject;
            UnityEditor.Events.UnityEventTools.AddPersistentListener(preview.Button.onClick,menu.PreviewTruth);
            p.gameObject.SetActive(false);
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }
        [MenuItem("Museum/Build Scene/05 Truth Room")]
        public static void BuildTruth()
        {
            System.IO.Directory.CreateDirectory(Root+"Halls/05_TruthRoom");
            Shell("TruthRoom");
            var controller=new GameObject("TruthRoomController").AddComponent<TruthRoomController>();
            for(int i=0;i<4;i++)
            {
                var info=MuseumExhibitions.All[i];
                bool left=i<2; float z= i%2==0 ? 0.8f:4.8f;
                var p=Panel("Record_"+info.id,new Vector3(left?-4.5f:4.5f,1.65f,z),left?-90:90,1650,1600);
                var band=MuseumUIBuilder.Img("Accent",p,info.Color);MuseumUIBuilder.TopLeft(band.rectTransform,0,0,1650,18);
                Text(p,"Title",info.Number+"  "+info.themeEn+" · "+info.themeKr+"  /  "+info.titleKr,55,65,55,1520,85);   // 진실의 방: 실제 주제 공개
                controller.recordText[i]=Text(p,"ActualRecords","실제 기록을 불러옵니다.",31,65,165,1520,1160);
                controller.inspectButtons[i]=Button(p,"기록 관람 / 안내 듣기",65,1430,1500);
                if(info.id=="Body") {
                    MuseumUIBuilder.TopLeft(controller.recordText[i].rectTransform,65,165,1520,820);
                    var plot=p.gameObject.AddComponent<MuseumRecordBars>();plot.keys=new[]{"Body.hand3_control","Body.hand4_control","Body.basic_seconds","Body.retest_seconds"};
                    plot.labels=new[]{"HAND03 조작","HAND04 조작","초기 검정","재검정"};plot.fills=new UnityEngine.UI.Image[4];plot.values=new TMP_Text[4];plot.width=1450;
                    for(int j=0;j<4;j++) {
                        plot.values[j]=Text(p,"MeasuredValue"+j,"미측정",27,65,1010+j*92,1450,44);
                        var fill=MuseumUIBuilder.Img("MeasuredBar"+j,p,info.Color);MuseumUIBuilder.TopLeft(fill.rectTransform,65,1055+j*92,1450,12);plot.fills[j]=fill;
                    }
                }
                var module=(GameObject)PrefabUtility.InstantiatePrefab(MuseumNarrativeKit.Prefab("PF_RecordModule"));
                module.transform.position=new Vector3(left?-4.2f:4.2f,0.9f,z);module.GetComponent<RecordModule>().Setup(info,"DISPLAY",true);
            }
            var title=Panel("FinalTitle",new Vector3(0,3.2f,8.85f),0,5600,400);
            Text(title,"Title","FINAL EXHIBITION  /  귀하의 전시",110,100,80,5400,220);
            Box("FinalPlinth",new Vector3(0,0.5f,5.8f),new Vector3(1.6f,1,1.2f),MuseumInteractionKit.Base("Ivory"));
            var you=Panel("YOU",new Vector3(0,1.5f,5.1f),0,1400,850);
            Text(you,"YOU","YOU.\n당신\n\n작품 유형 — 인간의 경험\n구성 요소 — 감각, 신체, 능력, 의지\n제작자 — 관람객 본인",43,65,55,1270,740);
            controller.youExhibit=you.gameObject;
            controller.reflection=MuseumUIBuilder.BuildChoicePanel(null,new Vector3(0,1.5f,1.8f),MuseumPalette.Charcoal);
            var end=Panel("Ending",new Vector3(0,1.5f,3.4f),0,1600,1000);controller.ending=end.gameObject;
            Text(end,"Title","당신은 당신을 얼마나 믿습니까?",54,65,45,1470,90);
            controller.comparison=Text(end,"Comparison","",35,65,160,1470,140);
            Text(end,"Message","당신은 전시물을 관람하러 왔습니다.\n하지만 이 박물관의 마지막 전시물은,\n그 앞에서 반응한 당신이었습니다.",38,65,330,1470,210);
            Button(end,"기록 다시 보기",65,630,650).Button.onClick.AddListener(controller.Review);
            Button(end,"중앙 홀 돌아가기",840,630,650).Button.onClick.AddListener(controller.ReturnHall);
            Button(end,"새로운 관람 시작",65,780,650).Button.onClick.AddListener(controller.NewVisit);
            Button(end,"관람 종료",840,780,650).Button.onClick.AddListener(controller.Exit);
            // Save UnityEvents persistently (runtime AddListener is not serialized).
            foreach(var b in end.GetComponentsInChildren<MuseumButton>()) b.Button.onClick.RemoveAllListeners();
            var buttons=end.GetComponentsInChildren<MuseumButton>();
            UnityEditor.Events.UnityEventTools.AddPersistentListener(buttons[0].Button.onClick,controller.Review);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(buttons[1].Button.onClick,controller.ReturnHall);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(buttons[2].Button.onClick,controller.NewVisit);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(buttons[3].Button.onClick,controller.Exit);
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),Root+"Halls/05_TruthRoom/TruthRoom.unity");
        }
        [MenuItem("Museum/Build Scene/StyleGuide")]
        public static void BuildStyleGuide()
        {
            System.IO.Directory.CreateDirectory(Root+"StyleGuide"); Shell("StyleGuide");
            for(int i=0;i<4;i++)
            {
                var info=MuseumExhibitions.All[i];float x=-4.5f+i*3;
                var dr=new GameObject("AutoDoorSample_"+info.id);dr.transform.position=new Vector3(x,0,7);
                var left=Box("Leaf_L",new Vector3(x-0.55f,1.5f,7),new Vector3(1.1f,3,0.08f),MuseumInteractionKit.Base("LightGray"));
                var right=Box("Leaf_R",new Vector3(x+0.55f,1.5f,7),new Vector3(1.1f,3,0.08f),MuseumInteractionKit.Base("LightGray"));
                left.transform.SetParent(dr.transform,true);right.transform.SetParent(dr.transform,true);
                GameObjectUtility.SetStaticEditorFlags(left,0);GameObjectUtility.SetStaticEditorFlags(right,0);
                var auto=dr.AddComponent<MuseumOfLies.CentralHall.AutoDoor>();auto.leafLeft=left.transform;auto.leafRight=right.transform;auto.slide=1.1f;
                Box("Sign_"+info.id,new Vector3(x,3.25f,6.95f),new Vector3(2.2f,0.5f,0.04f),MuseumInteractionKit.Exhibition(info.exhibition));
                var c=Panel("GateLabel",new Vector3(x,3.25f,6.9f),0,1900,360);Text(c,"Label","GATE "+info.Number,130,40,50,1820,250);
                var mod=(GameObject)PrefabUtility.InstantiatePrefab(MuseumNarrativeKit.Prefab("PF_RecordModule"));mod.transform.position=new Vector3(x,1,4.5f);mod.GetComponent<RecordModule>().Setup(info,"STYLE SAMPLE",true);
                Box("SamplePlinth",new Vector3(x,0.45f,4.5f),new Vector3(1.6f,0.9f,0.8f),MuseumInteractionKit.Base("Ivory"));
            }
            var display=Panel("ExhibitionStatus",new Vector3(0,2,8.8f),0,3600,350);
            Text(display,"Progress","UNFINISHED EXHIBITION · 기록 모듈 슬롯 01 / 02 / 03 / 04",70,70,80,3460,200);
            Box("IssuerBody",new Vector3(4,0.6f,0),new Vector3(0.8f,1.2f,0.65f),MuseumInteractionKit.Base("Ivory"));
            Box("IssuerSlot",new Vector3(4,0.95f,-0.33f),new Vector3(0.55f,0.06f,0.02f),MuseumInteractionKit.Base("Black"));
            var issuer=MuseumNarrativeKit.AddIssuer(null,new Vector3(4,1.25f,0),null);
            issuer.name="RecordIssuer_SAMPLE_NoParticipantData";
            var sampleTable=Box("ButtonTable",new Vector3(0,0.4f,-0.5f),new Vector3(2.6f,0.8f,0.7f),MuseumInteractionKit.Base("LightGray"));
            var signals=new[]{MuseumPalette.Signal.Red,MuseumPalette.Signal.Yellow,MuseumPalette.Signal.Green,MuseumPalette.Signal.Blue};
            for(int b=0;b<4;b++) MuseumDeviceKit.RoundButton(sampleTable.transform,"Signal_"+b,new Vector3(-0.9f+b*0.6f,0.42f,0),Quaternion.identity,signals[b],signals[b].ToString(),(b+1).ToString(),null,null,0.14f);
            var prefabs=AssetDatabase.FindAssets("t:Prefab",new[]{Root+"Common/Prefabs/Interaction"});
            int n=0;foreach(var id in prefabs.Take(6)) { var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(id)));go.transform.position=new Vector3(-3.5f+(n%3)*3.5f,0.9f,-1+(n/3)*2);n++; }
            var intro=MuseumNarrativeKit.AddIntroPanel(null,new Vector3(-2,1.6f,2),Quaternion.identity);intro.Apply(MuseumExhibitions.Ability,"왼쪽 스틱 이동 · 오른쪽 스틱 회전\n그립 잡기 · 트리거 선택\n왼쪽 메뉴 버튼: 실제 종료 메뉴");
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),Root+"StyleGuide/StyleGuide.unity");
        }
        [MenuItem("Museum/Build Integrated Museum")]
        public static void BuildAll()
        {
            MuseumNarrativeKit.BuildAll();
            MuseumOfLies.Entrance.EditorTools.EntranceSceneBuilder.Build(); AddSafety(); EditorSceneManager.SaveOpenScenes();
            MuseumOfLies.CentralHall.EditorTools.CentralHallSceneBuilder.Build();AddSafety();EditorSceneManager.SaveOpenScenes();
            MuseumOfLies.EditorTools.WeightSceneBuilder.Build();AddSafety();EditorSceneManager.SaveOpenScenes();
            MuseumOfLies.Body.EditorTools.BodySceneBuilder.Build();AddSafety();EditorSceneManager.SaveOpenScenes();
            MuseumOfLies.Ability.EditorTools.AbilitySceneBuilder.Build();AddSafety();EditorSceneManager.SaveOpenScenes();
            MuseumOfLies.DoNothing.EditorTools.DoNothingSceneBuilder.Build();AddSafety();EditorSceneManager.SaveOpenScenes();
            BuildTruth();BuildStyleGuide();
            UnityEditor.EditorBuildSettings.scenes=Scenes.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
            EditorSceneManager.OpenScene(Scenes[0]); AssetDatabase.SaveAssets();
        }
        [MenuItem("Museum/Validate 24 Visit Orders")]
        public static string ValidateOrders()
        {
            if(Application.isPlaying) throw new InvalidOperationException("Run validation outside a live visit.");
            int cases=0;bool previous=MuseumSession.AllowUnbuiltHalls;MuseumSession.AllowUnbuiltHalls=false;MuseumSession.ValidationMode=true;
            try {
                foreach(var order in Permutations(MuseumSession.HallIds))
                {
                    MuseumSession.Begin();MuseumSession.Register(3);
                    for(int i=0;i<4;i++) {
                        MuseumSession.EnterExhibition(order[i]);MuseumSession.CompleteExhibition(order[i],order[i]!="DoNothing");
                        if(MuseumSession.CompletedCount!=i+1 || MuseumSession.FinalUnlocked!=(i==3)) throw new Exception("Progress/unlock mismatch");
                        MuseumSession.CompleteExhibition(order[i],false);
                        if(MuseumSession.CompletedCount!=i+1) throw new Exception("Duplicate completion");
                    }
                    if(MuseumSession.SuccessfulTasks.Contains("DoNothing") || MuseumSession.CollectedModules.Count!=4) throw new Exception("Exit/module distinction");
                    if(!MuseumSession.VisitOrder.SequenceEqual(order) || MuseumSession.FirstExhibition!=order[0]) throw new Exception("Visit order");
                    MuseumSession.SetRecord("DoNothing.events_reacted", "");
                    MuseumSession.SetRecord("DoNothing.first_reset", "-1.0");
                    if(TruthRoomController.Value("DoNothing.events_reacted")!="반응 없음" || TruthRoomController.Value("DoNothing.first_reset")!="초기화 발생 없음") throw new Exception("Zero versus missing records");
                    if(TruthRoomController.Value("Body.nonexistent")!="측정되지 않음 / 응답 없음") throw new Exception("Missing data");
                    var first=MuseumSession.SessionId;MuseumSession.Begin();if(first==MuseumSession.SessionId) throw new Exception("Session overwrite");cases++;
                }
            } finally { MuseumSession.Begin();MuseumSession.AllowUnbuiltHalls=previous;MuseumSession.ValidationMode=false; }
            string report="PASS: "+cases+" visit permutations; duplicate completion, final lock, early exit, modules, missing data, unique session IDs.";
            System.IO.Directory.CreateDirectory("Temp/Validation");System.IO.File.WriteAllText("Temp/Validation/visit-orders.txt",report);
            Debug.Log(report);return report;
        }
        static IEnumerable<string[]> Permutations(string[] a)
        { if(a.Length==0) {yield return new string[0];yield break;} foreach(var s in a) foreach(var p in Permutations(a.Where(x=>x!=s).ToArray())) yield return new[]{s}.Concat(p).ToArray(); }
    }
}
