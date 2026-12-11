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
        internal const string SafetyInstructions = "왼쪽 메뉴 버튼 / Esc로 열기·닫기\n왼쪽 스틱 이동 · 앞으로 길게 밀어 순간이동 조준\n트리거 이동 · 그립 취소 · 오른쪽 스틱 회전";
        internal const float SafetyPanelHeight = 1150f;
        internal const float VoiceControlsHeadingY = 978f;
        internal const float VoiceControlsButtonY = 1030f;

        public static void AddSafety()
        {
            var existing=UnityEngine.Object.FindFirstObjectByType<MuseumSafetyMenu>();
            if(existing) { AddComfortModeControls(existing); return; }
            var menu=new GameObject("MuseumSafetyMenu").AddComponent<MuseumSafetyMenu>();
            var p=Panel("SafetyMenu",new Vector3(0,1.5f,1.5f),0,1100,SafetyPanelHeight);menu.panel=p.gameObject;
            Text(p,"Title","体験の中断 / 체험 중단",46,50,35,1000,70).text="체험 중단 · 실제 안전 메뉴";
            Text(p,"Info",SafetyInstructions,30,50,125,1000,132);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(Button(p,"계속하기",50,280).Button.onClick,menu.Toggle);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(Button(p,"중앙 홀로 중단·복귀",550,280).Button.onClick,menu.ReturnHall);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(Button(p,"관람 종료",50,400).Button.onClick,menu.EndVisit);
            var preview=Button(p,"개발용: 진실의 방 미리보기",550,400);
            menu.developmentPreview=preview.gameObject;
            UnityEditor.Events.UnityEventTools.AddPersistentListener(preview.Button.onClick,menu.PreviewTruth);
            // ACCESSIBILITY / 체험 설정 (피드백 06): 음성 안내 속도 · 이동 속도 · 음성 안내 컨트롤
            Text(p,"AccessTitle","ACCESSIBILITY  ·  체험 설정",30,50,515,1000,50);
            menu.voiceLabel=Text(p,"VoiceLabel","음성 안내 속도  1.25×",28,50,570,1000,44);
            UnityEngine.Events.UnityAction[] vs={menu.Voice100,menu.Voice125,menu.Voice150,menu.Voice200}; string[] vl={"1.0×","1.25× 권장","1.5×","2.0×"};
            for(int i=0;i<4;i++) UnityEditor.Events.UnityEventTools.AddPersistentListener(Button(p,vl[i],50+i*252,620,232,74).Button.onClick,vs[i]);
            menu.moveLabel=Text(p,"MoveLabel","스틱 이동 속도  1.0 m/s",28,50,715,1000,44);
            UnityEngine.Events.UnityAction[] ms={menu.MoveSlow,menu.MoveNormal,menu.MoveFast}; string[] ml={"느림 0.8","기본 1.0","빠름 1.2"};
            for(int i=0;i<3;i++) UnityEditor.Events.UnityEventTools.AddPersistentListener(Button(p,ml[i],50+i*336,765,316,74).Button.onClick,ms[i]);
            AddComfortModeControls(menu);
            Text(p,"VoiceCtl","음성 안내",28,50,VoiceControlsHeadingY,1000,44);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(Button(p,"안내 다시 듣기",50,VoiceControlsButtonY,490,74).Button.onClick,menu.ReplayVoice);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(Button(p,"안내 건너뛰기",560,VoiceControlsButtonY,490,74).Button.onClick,menu.SkipVoice);
            p.gameObject.SetActive(false);
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }

        static void AddComfortModeControls(MuseumSafetyMenu menu)
        {
            if(!menu || !menu.panel) return;
            var panel=menu.panel.transform;
            var info=panel.Find("Info")?.GetComponent<TMP_Text>();
            if(info) info.text=SafetyInstructions;
            if(menu.movementModeLabel) return;
            menu.movementModeLabel=Text(panel,"MovementModeLabel","이동 방식  걷기 + 순간이동",28,50,840,1000,44);
            var teleport=Button(panel,"걷기 + 순간이동",50,885,490,74);
            var smooth=Button(panel,"스틱 이동",560,885,490,74);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(teleport.Button.onClick,menu.UseTeleportMovement);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(smooth.Button.onClick,menu.UseSmoothMovement);
            EditorUtility.SetDirty(menu);
        }

        [MenuItem("Museum/Upgrade Comfort Controls In All Scenes")]
        public static void UpgradeComfortControlsInAllScenes()
        {
            var active=EditorSceneManager.GetActiveScene();
            if(active.IsValid() && active.isDirty)
            {
                Debug.LogError("Save the current scene before upgrading shared comfort controls; no scenes were changed.");
                return;
            }
            string restorePath=active.path;
            int changed=0;
            foreach(var path in Scenes)
            {
                var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);
                var menu=UnityEngine.Object.FindFirstObjectByType<MuseumSafetyMenu>();
                var info=menu && menu.panel ? menu.panel.transform.Find("Info")?.GetComponent<TMP_Text>() : null;
                if(menu && (menu.movementModeLabel==null || (info && !info.text.Contains("순간이동 조준"))))
                {
                    AddComfortModeControls(menu);
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    changed++;
                }
            }
            if(!string.IsNullOrEmpty(restorePath)) EditorSceneManager.OpenScene(restorePath,OpenSceneMode.Single);
            Debug.Log($"Comfort locomotion controls added to {changed} museum scenes.");
        }
        [MenuItem("Museum/Build Scene/05 Truth Room")]
        public static void BuildTruth()
        {
            System.IO.Directory.CreateDirectory(Root+"Halls/05_TruthRoom");
            Shell("TruthRoom");
            var controller=new GameObject("TruthRoomController").AddComponent<TruthRoomController>();
            BuildResultExhibits(controller);   // 피드백 02·03: 중앙 통로 양옆 2×2 그래픽 결과 전시물 + RECORD REVIEW 0/4
            // 진실의 방 공간 구성 (서사 기획 09 개념도): 입구 → A 보관소 → (칸막이) → B 체험 기록 → (칸막이) → C 마지막 전시물(거울 알코브)
            TruthStructure(new GameObject("Structure").transform,false);
            MuseumEnvironmentKit.Door("EntryDoor",null,new Vector3(0,0,-4.88f),0,1.4f,2.6f);
            var term=UnityEngine.Object.FindFirstObjectByType<MolTerminal>(); if(term) term.transform.SetPositionAndRotation(new Vector3(-2.7f,0,-0.75f),Quaternion.Euler(0,35,0));
            BuildArchive(controller);       // A. 이전 전시 개체 보관소 + 빈 유리관 A-0123 (엔딩)
            BuildFinalExhibit(controller);  // C. 마지막 전시물 — 전신 거울 + 안내판 + 마지막 질문 + 엔딩
            UnityEngine.Object.FindFirstObjectByType<XRRig>().gameObject.AddComponent<MannequinHand>().material=MuseumInstitutionKit.GlowMannequin();   // same hand as the mirror mannequin
            var rigOrigin=UnityEngine.Object.FindFirstObjectByType<XRRig>().origin; rigOrigin.SetPositionAndRotation(new Vector3(0,0,-4.2f),Quaternion.identity);
            controller.reflection=MuseumUIBuilder.BuildChoicePanel(null,new Vector3(0,1.5f,1.8f),MuseumPalette.Charcoal);
            var end=Panel("Ending",new Vector3(-1.05f,1.45f,6.55f),-30,1600,1000);controller.ending=end.gameObject;
            Text(end,"Title","THE MUSEUM OF LIES  ·  거짓말하는 박물관",48,65,45,1470,80);
            controller.comparison=Text(end,"Comparison","",33,65,160,1470,140);
            Text(end,"Message","HUMAN ARCHIVE PROJECT  ·  등록이 완료되었습니다.",36,65,330,1470,120);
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
            // ACT 4 → THE COLD INSTITUTION Void: 검은 벽·광택 검은 바닥, 빛나는 진열장, 세로 조명 슬릿 (거울상 공간에도 같은 배치)
            MuseumInstitutionKit.Restyle(MuseumInstitutionKit.Style.Void);
            MuseumInstitutionKit.WallText("ArchiveSign");
            controller.cinemaHide=new[]{GameObject.Find("/Back"),GameObject.Find("/EntryDoor")};   // 엔딩 시네마틱 카메라에서만 숨김
            var slits=new GameObject("LightSlits").transform;
            foreach(int sgn in new[]{-1,1}) foreach(float z in new[]{-4.7f,-3.32f,-1.95f,-0.2f,1.9f}) {   // between the archive cases (A) and the record panels (B)
                MuseumInstitutionKit.Slit(slits,new Vector3(sgn*5.88f,2.25f,z),4.2f);
                MuseumInstitutionKit.Slit(slits,new Vector3(sgn*5.88f,2.25f,2*8.9f-z),4.2f);
            }
            MuseumInstitutionKit.Spot(slits,new Vector3(0,0,7.9f),1.8f,4.488f); MuseumInstitutionKit.Spot(slits,new Vector3(0,0,2*8.9f-7.9f),1.8f,4.488f);   // C. 마지막 전시물 위만 밝게
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),Root+"Halls/05_TruthRoom/TruthRoom.unity");
            MuseumEnvironmentKit.BakeProbe("ReflectionProbe",new Vector3(0,2.25f,2),new Vector3(12,4.5f,14),Root+"Halls/05_TruthRoom/TruthRoom_Reflection.exr");
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),Root+"Halls/05_TruthRoom/TruthRoom.unity");
        }
        static GameObject NoCol(GameObject g){ var c=g.GetComponent<Collider>(); if(c) UnityEngine.Object.DestroyImmediate(c); return g; }
        static TMP_Text Label(Transform canvas,string name,string text,TMP_FontAsset font,float size,Color color,float x,float y,float w,float h,TextAlignmentOptions al=TextAlignmentOptions.TopLeft)
        { var t=MuseumUIBuilder.Text(name,canvas,font,size,color,al,text); MuseumUIBuilder.TopLeft(t.rectTransform,x,y,w,h); t.textWrappingMode=TextWrappingModes.NoWrap; return t; }

        /// <summary>Partitions that turn the truth room into a sequence: A | B | C alcove (z' = 2·8.9 − z when mirrored for the mirror world).</summary>
        static void TruthStructure(Transform parent,bool mirror)
        {
            var wall=MuseumEnvironmentKit.Mat("GalleryWall");
            float Zm(float z)=>mirror?2*8.9f-z:z;
            void W(string n,float x,float y,float z,float sx,float sy,float sz)=>MuseumEnvironmentKit.WorldBox(n,parent,new Vector3(x,y,Zm(z)),new Vector3(sx,sy,sz),wall,4f);
            // partition A | B with a 2.4 m opening
            W("PartitionAB_L",-3.6f,2.25f,-1.4f,4.8f,4.5f,0.2f); W("PartitionAB_R",3.6f,2.25f,-1.4f,4.8f,4.5f,0.2f); W("PartitionAB_Top",0,3.75f,-1.4f,2.4f,1.5f,0.2f);
            // partition B | C and the narrow mirror alcove (x ±2)
            W("PartitionBC_L",-3.6f,2.25f,5.2f,4.8f,4.5f,0.2f); W("PartitionBC_R",3.6f,2.25f,5.2f,4.8f,4.5f,0.2f); W("PartitionBC_Top",0,3.75f,5.2f,2.4f,1.5f,0.2f);
            W("Alcove_L",-2.1f,2.25f,7.05f,0.2f,4.5f,3.7f); W("Alcove_R",2.1f,2.25f,7.05f,0.2f,4.5f,3.7f);
        }

        /// <summary>
        /// A. 이전 등록자 보관소 (통합 기획 20) — 칸막이 앞 일렬 일곱 칸, 입구를 향한다: A-0117 … A-0122(마네킹) + 빈 일곱 번째(A-0123, 처음에는 번호 없이 RESERVED).
        /// 처음에는 램프·조명이 꺼져 있고 앞면은 짙은 유리라 내부가 잘 보이지 않는다. 최종 등록 때 하나씩 켜진다.
        /// </summary>
        public static readonly string[] ArchiveIds={"A-0117","A-0118","A-0119","A-0120","A-0121","A-0122"};
        static readonly float[] ArchiveX={-5.25f,-4.1f,-2.95f,-1.8f,1.8f,2.95f};
        const float PendingCaseX=4.1f, ArchiveZ=-1.95f;
        static void BuildArchive(TruthRoomController controller)
        {
            var root=new GameObject("A_Archive").transform;
            controller.archiveRoot=root;
            var lamps=new List<Renderer>(); var lights=new List<Light>(); var ids=new List<TMP_Text>(); var stats=new List<TMP_Text>(); var recs=new List<TMP_Text>();
            for(int i=0;i<6;i++)
            {
                var c=ArchiveCase(root,"Case_"+ArchiveIds[i],new Vector3(ArchiveX[i],0,ArchiveZ));
                var stand=new GameObject("Figure").transform; stand.SetParent(c,false); stand.localPosition=new Vector3(0,0.24f,0);
                MuseumOfLies.CentralHall.EditorTools.CentralHallSceneBuilder.Figure(stand,false);
                lamps.Add(c.Find("Light").GetComponent<Renderer>()); lights.Add(c.Find("CaseLight").GetComponent<Light>());
                var (id,st,rc)=CaseLabel(c,ArchiveIds[i],"REGISTRATION COMPLETE  ·  등록 완료","감각 — 보존\n신체 — 보존\n능력 — 보존\n행동 — 보존");
                ids.Add(id); stats.Add(st); recs.Add(rc);
            }
            controller.archiveLamps=lamps.ToArray(); controller.archiveLights=lights.ToArray();
            controller.archiveIds=ids.ToArray(); controller.archiveStatus=stats.ToArray(); controller.archiveRecords=recs.ToArray();
            // 일곱 번째 — 비어 있는 유리관
            var pc=ArchiveCase(root,"Case_A-0123",new Vector3(PendingCaseX,0,ArchiveZ));
            controller.pendingCase=pc; controller.pendingBlock=pc.Find("BlockCase").GetComponent<Collider>();
            controller.pendingLights=new[]{pc.Find("CaseLight").GetComponent<Light>()}; controller.pendingLamps=new[]{pc.Find("Light").GetComponent<Renderer>()};
            controller.lampOn=MuseumInteractionKit.LampOn(); controller.lampOff=MuseumInteractionKit.Base("Charcoal");
            var (pid,pst,prc)=CaseLabel(pc,"RESERVED","등록 대기","—");
            controller.pendingId=pid; controller.pendingStatus=pst; controller.pendingRecords=prc;
            controller.mannequinPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(MannequinModel.AssetPath);
            controller.mannequinMaterial=MuseumOfLies.CentralHall.EditorTools.CentralHallSceneBuilder.Mannequin;
            // 보관소 전체를 비추는 낮은 조명 (최종 등록 때 켜짐)
            var amb=new GameObject("ArchiveAmbient").AddComponent<Light>(); amb.transform.SetParent(root,false);
            amb.transform.position=new Vector3(0,4.3f,-3.3f); amb.transform.rotation=Quaternion.Euler(70,0,0);
            amb.type=LightType.Spot; amb.spotAngle=110; amb.range=9f; amb.intensity=0f; amb.color=MuseumPalette.LightCoolWhite; amb.shadows=LightShadows.None;
            amb.lightmapBakeType=LightmapBakeType.Realtime; amb.enabled=false; controller.archiveAmbient=amb;
            // 기관 안내 문구 (복선 D) — 칸막이 위, 입구 쪽을 향함
            var sign=MuseumUIBuilder.WorldCanvas("ArchiveSign",1800,140,false); sign.SetParent(root,false); sign.localPosition=new Vector3(0,3.55f,-1.52f); sign.localRotation=Quaternion.identity;
            Label(sign,"T","PREVIOUS REGISTRATIONS  ·  ARCHIVE STORAGE",MuseumUIBuilder.EnBold,64,MuseumPalette.Black,0,20,1800,100,TextAlignmentOptions.Top);
            // 엔딩 시네마틱 전용 바닥 (뒷벽 너머에서 일곱 유리관을 한 화면에 담는다 — 평소에는 꺼져 있음)
            var cf=MuseumEnvironmentKit.WorldBox("CinemaFloor",root,new Vector3(0,-0.05f,-8f),new Vector3(14,0.1f,6.2f),MuseumEnvironmentKit.Mat("GalleryFloor"),4f);
            NoCol(cf); cf.SetActive(false); controller.cinemaFloor=cf;
        }

        static Material ArchiveGlass()
        {
            string path=Root+"Halls/05_TruthRoom/M_ArchiveGlass.mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path); if(m) return m;
            m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetFloat("_Surface",1f); m.SetFloat("_Blend",0f); m.SetFloat("_ZWrite",0f);
            m.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue=3000; m.SetOverrideTag("RenderType","Transparent");
            var g=MuseumPalette.Black; g.a=0.5f; m.SetColor("_BaseColor",g); m.SetFloat("_Smoothness",0.92f); m.SetFloat("_Metallic",0.2f);
            AssetDatabase.CreateAsset(m,path); return m;
        }

        /// <summary>유리관 한 칸 (앞면 −Z). 짙은 유리 앞·옆면, 꺼진 램프, 꺼진 내부 조명.</summary>
        static Transform ArchiveCase(Transform parent,string name,Vector3 pos)
        {
            var ivory=MuseumInteractionKit.Base("Ivory"); var dark=MuseumInteractionKit.Base("Charcoal"); var glass=ArchiveGlass();
            var c=new GameObject(name).transform; c.SetParent(parent,false); c.position=pos; c.rotation=Quaternion.identity;
            MuseumEnvironmentKit.WorldBox("Plinth",c,new Vector3(0,0.12f,0),new Vector3(0.9f,0.24f,0.9f),ivory,1f,true);
            NoCol(MuseumEnvironmentKit.WorldBox("Top",c,new Vector3(0,2.42f,0),new Vector3(0.9f,0.08f,0.9f),ivory,1f));
            foreach(var p in new[]{new Vector3(-0.44f,1.33f,-0.44f),new Vector3(0.44f,1.33f,-0.44f),new Vector3(-0.44f,1.33f,0.44f),new Vector3(0.44f,1.33f,0.44f)})
                NoCol(MuseumEnvironmentKit.WorldBox("Edge",c,p,new Vector3(0.015f,2.18f,0.015f),dark,1f));
            NoCol(MuseumEnvironmentKit.WorldBox("GlassFront",c,new Vector3(0,1.33f,-0.44f),new Vector3(0.87f,2.16f,0.006f),glass,1f));
            NoCol(MuseumEnvironmentKit.WorldBox("GlassL",c,new Vector3(-0.44f,1.33f,0),new Vector3(0.006f,2.16f,0.87f),glass,1f));
            NoCol(MuseumEnvironmentKit.WorldBox("GlassR",c,new Vector3(0.44f,1.33f,0),new Vector3(0.006f,2.16f,0.87f),glass,1f));
            NoCol(MuseumEnvironmentKit.WorldBox("Light",c,new Vector3(0,2.37f,0),new Vector3(0.7f,0.01f,0.7f),dark,1f));
            var lg=new GameObject("CaseLight").AddComponent<Light>(); lg.transform.SetParent(c,false);
            lg.transform.localPosition=new Vector3(0,2.3f,-0.1f); lg.transform.localRotation=Quaternion.Euler(90,0,0);
            lg.type=LightType.Spot; lg.spotAngle=75; lg.range=3.2f; lg.intensity=0f; lg.color=MuseumPalette.LightCoolWhite; lg.shadows=LightShadows.None;
            lg.lightmapBakeType=LightmapBakeType.Realtime; lg.enabled=false;
            MuseumEnvironmentKit.WorldBox("BlockCase",c,new Vector3(0,1.2f,0),new Vector3(0.9f,2.4f,0.9f),null,1f).GetComponent<MeshRenderer>().enabled=false;
            return c;
        }

        static (TMP_Text,TMP_Text,TMP_Text) CaseLabel(Transform c,string id,string status,string records)
        {
            var lab=MuseumUIBuilder.WorldCanvas("Label",520,250,false); lab.SetParent(c,false); lab.localPosition=new Vector3(0,0.62f,-0.5f); lab.localRotation=Quaternion.Euler(32,0,0);
            MuseumUIBuilder.Stretch(MuseumUIBuilder.Img("Bg",lab,MuseumPalette.Ivory).rectTransform);
            var a=Label(lab,"Id",id,MuseumUIBuilder.EnBold,30,MuseumPalette.Black,24,18,480,40);
            var b=Label(lab,"Status",status,MuseumUIBuilder.KrBold,22,MuseumPalette.Charcoal,24,64,480,34);
            var r=Label(lab,"Records",records,MuseumUIBuilder.KrRegular,22,MuseumPalette.Charcoal,24,104,480,140); r.textWrappingMode=TextWrappingModes.Normal;
            return (a,b,r);
        }

        /// <summary>B. 인간-사물 분석 결과 전시물 4개 (01 감각 좌·앞, 02 신체 우·앞, 03 능력 좌·뒤, 04 행동 우·뒤) + 통로 끝 RECORD REVIEW.</summary>
        static void BuildResultExhibits(TruthRoomController controller)
        {
            string[] eyebrow={"PERCEPTION OBSERVATION RECORD","EMBODIMENT  ·  BODY CONFIGURATION","AGENCY  ·  PERFORMANCE ANALYSIS","VOLITION  ·  BEHAVIORAL ANALYSIS"};
            string[] title={"감각 관찰 기록","당신에게 지급된 신체","당신이 믿었던 능력","당신이 선택한 행동"};
            string[] question={ResultExhibit.WeightResearchQuestion,"처음 지급된 두 손은 정말 당신의 것입니까?","어디까지가 당신의 능력이었습니까?","아무것도 하지 않아도 되는 동안, 당신은 무엇을 선택했습니까?"};
            var dim=Color.Lerp(MuseumPalette.Charcoal,MuseumPalette.Ivory,0.55f);
            var circle=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            var root=new GameObject("B_ResultExhibits").transform;
            for(int i=0;i<4;i++)
            {
                var info=MuseumExhibitions.All[i];
                bool left=i%2==0; float z=i<2?0.3f:3.5f;
                var p=MuseumUIBuilder.WorldCanvas("Exhibit_"+info.id,1650,1700,true); p.SetParent(root,true);
                p.position=new Vector3(left?-4.5f:4.5f,1.75f,z); p.rotation=Quaternion.Euler(0,left?-90:90,0);
                MuseumUIBuilder.Stretch(MuseumUIBuilder.Img("Background",p,MuseumPalette.Charcoal,true).rectTransform);
                MuseumUIBuilder.TopLeft(MuseumUIBuilder.Img("Accent",p,info.Color).rectTransform,0,0,1650,16);
                Label(p,"Eyebrow",info.Number+" / "+eyebrow[i],MuseumUIBuilder.EnRegular,34,dim,70,58,1500,46);
                Label(p,"Title",title[i],MuseumUIBuilder.KrBold,92,MuseumPalette.Ivory,70,112,1500,130);
                var g=MuseumUIBuilder.Img("Graphic",p,new Color(0,0,0,0)).rectTransform; MuseumUIBuilder.TopLeft(g,70,280,1510,900);
                var ex=p.gameObject.AddComponent<ResultExhibit>(); ex.index=i; ex.graphic=g; ex.circle=circle;
                ex.numeric=MuseumUIBuilder.Numeric; ex.en=MuseumUIBuilder.EnRegular; ex.kr=MuseumUIBuilder.KrRegular; ex.krBold=MuseumUIBuilder.KrBold;
                ex.keyText=Label(p,"Key","",MuseumUIBuilder.KrBold,54,MuseumPalette.Ivory,70,1210,1510,80);
                var q=Label(p,"Question",question[i],MuseumUIBuilder.KrRegular,42,dim,70,1312,1510,120); q.textWrappingMode=TextWrappingModes.Normal;
                MuseumUIBuilder.TopLeft(MuseumUIBuilder.Img("Rule",p,Color.Lerp(MuseumPalette.Charcoal,MuseumPalette.Ivory,0.2f)).rectTransform,70,1468,1510,2);
                ex.checkButton=Button(p,"확인하기",70,1520,640,120); ex.checkButton.SetStyle(MuseumButton.Style.Secondary);
                ex.statusText=Label(p,"Status","확인 전",MuseumUIBuilder.KrBold,36,dim,760,1556,820,60,TextAlignmentOptions.TopRight);
                // 장면 1 — FINAL CLASSIFICATION overlay (hidden until all four are checked)
                var ov=MuseumUIBuilder.Img("FinalClassification",p,MuseumPalette.Black,false); MuseumUIBuilder.Stretch(ov.rectTransform);
                ex.classification=ov.gameObject.AddComponent<CanvasGroup>(); ex.classification.blocksRaycasts=false;
                Label(ov.transform,"H","M.O.L.  /  FINAL CLASSIFICATION",MuseumUIBuilder.EnBold,60,MuseumPalette.Ivory,0,240,1650,80,TextAlignmentOptions.Top);
                string[] th={"PERCEPTION","EMBODIMENT","AGENCY","VOLITION"};
                for(int k=0;k<4;k++){
                    MuseumUIBuilder.TopLeft(MuseumUIBuilder.Img("Dot"+k,ov.transform,MuseumExhibitions.All[k].Color).rectTransform,330,452+k*120,28,28);
                    Label(ov.transform,"R"+k,th[k],MuseumUIBuilder.Numeric,50,MuseumPalette.Ivory,390,430+k*120,560,70);
                    Label(ov.transform,"S"+k,"RECORDED",MuseumUIBuilder.Numeric,50,dim,960,430+k*120,400,70);
                }
                Label(ov.transform,"Ready","READY FOR REGISTRATION",MuseumUIBuilder.EnBold,54,MuseumPalette.Ivory,0,960,1650,80,TextAlignmentOptions.Top);
                Label(ov.transform,"Ready","개체 등록 준비 완료",MuseumUIBuilder.KrBold,96,MuseumPalette.Ivory,0,1040,1650,140,TextAlignmentOptions.Top);
                ov.gameObject.SetActive(false);
                controller.exhibits[i]=ex;
                controller.recordText[i]=null; controller.inspectButtons[i]=null;
            }
            // RECORD REVIEW 0/4 — 최종 공간 입구 위 (통로 끝에서 멀리서도 보임)
            var b=MuseumUIBuilder.WorldCanvas("RecordReview",2300,860,false); b.SetParent(root,true); b.position=new Vector3(0,3.56f,5.085f); b.rotation=Quaternion.identity;
            MuseumUIBuilder.Stretch(MuseumUIBuilder.Img("Bg",b,MuseumPalette.Black).rectTransform);
            Label(b,"Head","RECORD REVIEW",MuseumUIBuilder.EnBold,64,MuseumPalette.Ivory,70,50,1200,90);
            controller.reviewCount=Label(b,"Count","0 / 4",MuseumUIBuilder.Numeric,100,MuseumPalette.Ivory,1500,20,730,150,TextAlignmentOptions.TopRight);
            string[] kr={"감각","신체","능력","행동"};
            for(int i=0;i<4;i++){
                var c=MuseumUIBuilder.Img("Card"+i,b,MuseumExhibitions.All[i].Color); MuseumUIBuilder.TopLeft(c.rectTransform,70+i*550,220,500,300); controller.reviewCards[i]=c;
                controller.reviewCardText[i]=Label(c.transform,"T",kr[i],MuseumUIBuilder.KrBold,96,MuseumPalette.Ivory,0,90,500,130,TextAlignmentOptions.Top);
            }
            controller.reviewMessage=Label(b,"Message","모든 검증 결과를 확인해 주십시오.",MuseumUIBuilder.KrRegular,84,MuseumPalette.Ivory,0,580,2300,130,TextAlignmentOptions.Top);
        }

        /// <summary>C. 마지막 전시물 — 정면 벽의 전신 거울(뒤에 거울상 공간 + 플레이어를 따라하는 마네킹), 옆 안내판 "HUMAN", 마지막 질문 패널, 엔딩 시퀀스.</summary>
        static void BuildFinalExhibit(TruthRoomController controller)
        {
            const float Z=8.9f, OW=1.3f, OH=2.3f;            // mirror plane = inner face of the front wall
            var root=new GameObject("C_FinalExhibit").transform;
            var wallMat=MuseumEnvironmentKit.Mat("GalleryWall"); var dark=MuseumInteractionKit.Base("Charcoal"); var ivory=MuseumInteractionKit.Base("Ivory");
            var front=GameObject.Find("Front"); if(front) UnityEngine.Object.DestroyImmediate(front);
            float sideW=6f-OW/2;
            Box("Front_L",new Vector3(-(OW/2+sideW/2),2.25f,9),new Vector3(sideW,4.5f,0.2f),wallMat).transform.SetParent(root,true);
            Box("Front_R",new Vector3(OW/2+sideW/2,2.25f,9),new Vector3(sideW,4.5f,0.2f),wallMat).transform.SetParent(root,true);
            Box("Front_Top",new Vector3(0,(OH+4.5f)/2,9),new Vector3(OW,4.5f-OH,0.2f),wallMat).transform.SetParent(root,true);
            // mirror frame
            foreach(var (n,p,sz) in new[]{("Frame_L",new Vector3(-OW/2-0.04f,OH/2,Z-0.03f),new Vector3(0.08f,OH+0.08f,0.08f)),("Frame_R",new Vector3(OW/2+0.04f,OH/2,Z-0.03f),new Vector3(0.08f,OH+0.08f,0.08f)),("Frame_T",new Vector3(0,OH+0.04f,Z-0.03f),new Vector3(OW+0.16f,0.08f,0.08f))})
                MuseumEnvironmentKit.WorldBox(n,root,p,sz,dark,1f);
            var block=new GameObject("MirrorBlocker").AddComponent<BoxCollider>(); block.transform.SetParent(root,false); block.transform.position=new Vector3(0,OH/2,Z+0.1f); block.size=new Vector3(OW,OH,0.25f);
            // reflected space behind the mirror (mirror image of the room across z = Z)
            var refl=new GameObject("MirrorWorld").transform; refl.SetParent(root,false);
            float zFar=2*Z+4.9f, cz=(Z+zFar)/2, dz=zFar-Z;
            MuseumEnvironmentKit.WorldBox("Floor",refl,new Vector3(0,-0.05f,cz),new Vector3(12,0.1f,dz),MuseumEnvironmentKit.Mat("GalleryFloor"),4f);
            MuseumEnvironmentKit.WorldBox("Ceiling",refl,new Vector3(0,4.55f,cz),new Vector3(12,0.1f,dz),MuseumEnvironmentKit.Mat("GalleryCeiling"),4f);
            MuseumEnvironmentKit.LinearCeiling(refl,12f,dz,4.5f,cz);
            MuseumEnvironmentKit.WorldBox("Back",refl,new Vector3(0,2.25f,zFar+0.1f),new Vector3(12,4.5f,0.2f),wallMat,4f);
            foreach(int sgn in new[]{-1,1}) MuseumEnvironmentKit.WorldBox("Side",refl,new Vector3(sgn*6,2.25f,cz),new Vector3(0.2f,4.5f,dz),wallMat,4f);
            TruthStructure(refl,true);   // partitions + alcove, mirrored
            foreach(int sgn in new[]{-1,1}) foreach(float rz in new[]{0.3f,3.5f})   // mirrored record panels on the side walls
                MuseumEnvironmentKit.WorldBox("ReflPanel",refl,new Vector3(sgn*4.5f,1.65f,2*Z-rz),new Vector3(0.02f,1.6f,1.65f),ivory,1f);
            NoCol(MuseumEnvironmentKit.WorldBox("ReflStandSpot",refl,new Vector3(0,0.01f,2*Z-7.7f),new Vector3(0.9f,0.02f,0.9f),ivory,1f));
            // faint glass so the opening reads as a mirror, not a doorway
            var glassPath=Root+"Halls/05_TruthRoom/M_MirrorGlass.mat";
            var glass=AssetDatabase.LoadAssetAtPath<Material>(glassPath);
            if(glass==null){
                glass=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                glass.SetFloat("_Surface",1f); glass.SetFloat("_Blend",0f); glass.SetFloat("_ZWrite",0f);
                glass.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha); glass.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); glass.renderQueue=3000; glass.SetOverrideTag("RenderType","Transparent");
                var g=MuseumPalette.CeilingPanel; g.a=0.1f; glass.SetColor("_BaseColor",g); glass.SetFloat("_Smoothness",0.97f); glass.SetFloat("_Metallic",0.3f);
                AssetDatabase.CreateAsset(glass,glassPath);
            }
            NoCol(MuseumEnvironmentKit.WorldBox("MirrorGlass",root,new Vector3(0,OH/2,Z-0.005f),new Vector3(OW,OH,0.004f),glass,1f));
            // cover that hides the mirror until "마지막 전시물을 공개합니다" (slides up inside the wall)
            var cover=MuseumEnvironmentKit.WorldBox("MirrorCover",root,new Vector3(0,OH/2,Z+0.1f),new Vector3(OW,OH,0.04f),MuseumInteractionKit.Base("LightGray"),1f,false,false);
            controller.mirrorCover=cover.transform; controller.mirrorPlaneZ=Z;
            var av=new GameObject("MirrorAvatar").AddComponent<MirrorAvatar>(); av.transform.SetParent(root,false); av.planeZ=Z;
            av.material=MuseumInstitutionKit.GlowMannequin();
            av.modelPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(MannequinModel.AssetPath); controller.mirrorAvatar=av;

            // the visitor's spot: a low plinth mark in front of the mirror (C. 마지막 전시물 — the exhibit stands here)
            NoCol(MuseumEnvironmentKit.WorldBox("StandSpot",root,new Vector3(0,0.01f,7.7f),new Vector3(0.9f,0.02f,0.9f),ivory,1f));
            // exhibit sign beside the mirror: "HUMAN 인간" (dark until it lights up)
            var board=MuseumEnvironmentKit.WorldBox("SignBoard",root,new Vector3(1.35f,1.45f,Z-0.012f),new Vector3(0.92f,1.12f,0.02f),dark,1f);
            controller.signBoard=board.GetComponent<Renderer>(); controller.signOff=dark; controller.signOn=ivory;
            var sc=MuseumUIBuilder.WorldCanvas("SignContent",900,1100,false); sc.position=new Vector3(1.35f,1.45f,Z-0.025f); sc.rotation=Quaternion.identity; controller.signContent=sc.gameObject;
            var faint=MuseumPalette.Charcoal;
            MuseumUIBuilder.Stretch(MuseumUIBuilder.Img("Bg",sc,MuseumPalette.Ivory).rectTransform);   // 장면 3 — OBJECT 003 신원 카드
            Label(sc,"Museum","THE MUSEUM OF LIES",MuseumUIBuilder.EnRegular,26,faint,50,48,500,36);
            Label(sc,"Final","IDENTITY RECORD",MuseumUIBuilder.EnRegular,26,faint,450,48,400,36,TextAlignmentOptions.TopRight);
            MuseumUIBuilder.TopLeft(MuseumUIBuilder.Img("Rule",sc,MuseumPalette.Black).rectTransform,50,100,800,3);
            Label(sc,"Object","OBJECT\n003",MuseumUIBuilder.EnBold,100,MuseumPalette.Black,44,120,520,260).textWrappingMode=TextWrappingModes.Normal;
            Label(sc,"Replica","HUMAN REPLICA",MuseumUIBuilder.EnRegular,44,MuseumPalette.Black,50,400,520,60);
            Label(sc,"ReplicaKr","인간 모사 개체",MuseumUIBuilder.KrBold,52,MuseumPalette.Black,50,462,520,70);
            // 목각 마네킹 실루엣 (카드 우측)
            var knob=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"); var wood=MuseumPalette.Weight;
            void Part(string n,float x,float y,float w,float h,bool round){ var im=MuseumUIBuilder.Img(n,sc,wood); if(round) im.sprite=knob; MuseumUIBuilder.TopLeft(im.rectTransform,x,y,w,h); }
            Part("MHead",688,130,84,104,true); Part("MNeck",720,232,20,24,false); Part("MChest",680,254,100,120,true); Part("MWaist",700,370,60,60,true);
            Part("MPelvis",684,424,92,70,true); Part("MArmL",646,262,30,170,true); Part("MArmR",784,262,30,170,true);
            Part("MLegL",692,490,34,150,true); Part("MLegR",734,490,34,150,true);
            MuseumUIBuilder.TopLeft(MuseumUIBuilder.Img("Rule2",sc,MuseumPalette.LightGray).rectTransform,50,670,800,2);
            string[,] rows={{"기존 분류","<s>VISITOR</s>"},{"최종 분류","EXHIBIT"},{"등록 상태","완료"}};
            for(int r=0;r<3;r++){ Label(sc,"K"+r,rows[r,0],MuseumUIBuilder.KrRegular,34,faint,50,700+r*90,350,50); Label(sc,"V"+r,rows[r,1],r==1?MuseumUIBuilder.EnBold:MuseumUIBuilder.KrBold,40,MuseumPalette.Black,350,696+r*90,500,56,TextAlignmentOptions.TopRight); }
            MuseumUIBuilder.TopLeft(MuseumUIBuilder.Img("Rule3",sc,MuseumPalette.LightGray).rectTransform,50,980,800,2);
            controller.identitySerial=Label(sc,"Serial","MOL-OB003",MuseumUIBuilder.Numeric,28,faint,50,1010,800,44);

            // 최종 공간 조명 (장면 2 — 천천히 켜짐). 거울상 공간에도 같은 조명.
            var lights=new List<Light>();
            foreach(float lz in new[]{7.5f,2*Z-7.5f}){
                var lg=new GameObject("FinalLight").AddComponent<Light>(); lg.transform.SetParent(root,false);
                lg.transform.position=new Vector3(0,4.3f,lz); lg.transform.rotation=Quaternion.Euler(90,0,0);
                lg.type=LightType.Spot; lg.spotAngle=75; lg.range=7f; lg.intensity=2.2f; lg.color=MuseumPalette.LightCoolWhite; lg.shadows=LightShadows.None;
                lg.lightmapBakeType=LightmapBakeType.Realtime; lights.Add(lg);
            }
            controller.finalLights=lights.ToArray();

            // M.O.L. / FINAL REGISTRATION — 당신은 인간입니까?
            var fp=MuseumUIBuilder.WorldCanvas("FinalRegistration",1200,560,true); fp.position=new Vector3(0,1.45f,8.5f); fp.rotation=Quaternion.identity;   // 장면 4: 거울 앞에 선 플레이어의 정면
            MuseumUIBuilder.Stretch(MuseumUIBuilder.Img("Bg",fp,MuseumPalette.Charcoal,true).rectTransform);
            var dim=Color.Lerp(MuseumPalette.Charcoal,MuseumPalette.Ivory,0.6f);
            Label(fp,"Header","FINAL REFLECTION",MuseumUIBuilder.EnRegular,28,dim,0,44,1200,40,TextAlignmentOptions.Top);
            MuseumUIBuilder.TopLeft(MuseumUIBuilder.Img("Rule",fp,Color.Lerp(MuseumPalette.Charcoal,MuseumPalette.Ivory,0.25f)).rectTransform,50,110,1100,2);
            Label(fp,"Question","당신은 인간입니까?",MuseumUIBuilder.KrBold,76,MuseumPalette.Ivory,0,170,1200,110,TextAlignmentOptions.Top);
            var yes=Button(fp,"예",50,380,530,110); var no=Button(fp,"아니오",620,380,530,110);
            foreach(var b in new[]{yes,no}) b.SetStyle(MuseumButton.Style.Secondary);
            controller.finalPanel=fp.gameObject; controller.yesButton=yes; controller.noButton=no;

            var es=new GameObject("EndingSequence").AddComponent<EndingSequence>(); es.transform.SetParent(root,false);
            es.font=MuseumUIBuilder.KrRegular; es.titleFont=MuseumUIBuilder.EnBold; es.textColor=MuseumPalette.Ivory; controller.endingSequence=es;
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
