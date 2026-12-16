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
    /// <summary>Reproducible integration scenes and 6-order regression check; no fabricated visitor data.</summary>
    public static class MuseumIntegrationBuilder
    {
        const string Root="Assets/_Museum/";
        const string RigPath="Assets/Samples/XR Interaction Toolkit/3.7.0/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
        public static readonly string[] Scenes={Root+"Halls/00_Entrance/Entrance.unity",Root+"Halls/00_CentralHall/CentralHall.unity",Root+"Halls/01_Weight/Weight.unity",Root+"Halls/03_Ability/Ability.unity",Root+"Halls/04_DoNothing/DoNothing.unity",Root+"Halls/05_TruthRoom/TruthRoom.unity"};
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
        internal const string SafetyInstructions = MuseumSafetyMenu.Instructions;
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
            menu.moveLabel=Text(p,"MoveLabel","스틱 이동 속도  2.5 m/s",28,50,715,1000,44);
            UnityEngine.Events.UnityAction[] ms={menu.MoveSlow,menu.MoveNormal,menu.MoveFast}; string[] ml={"느리게 1.8","보통 2.5","빠르게 3.0"};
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
            var term=UnityEngine.Object.FindFirstObjectByType<MolTerminal>();   // 왼쪽 벽은 결과 패널 — 단말기는 오른쪽으로
            if(term) term.transform.SetPositionAndRotation(new Vector3(4.6f,0,-1.6f),Quaternion.Euler(0,-60,0));
            var controller=new GameObject("TruthRoomController").AddComponent<TruthRoomController>();
            var room = new GameObject("Final Registration").transform;
            controller.room = room.gameObject;
            var rig = UnityEngine.Object.FindFirstObjectByType<XRRig>();
            controller.rig = rig;
            rig.origin.position = new Vector3(0,0,-2.6f);
            // 손 = 공통 손 (XRRig → CommonXRHands, ABILITY 기준). 이전: rig.gameObject.AddComponent<MannequinHand>().material = MuseumInstitutionKit.GlowMannequin();
            MuseumInstitutionKit.Restyle(MuseumInstitutionKit.Style.Void);
            foreach (var go in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (go.name == "Floor" || go.name == "Ceiling" || go.name == "Back" ||
                    go.name == "InstLight" || go.name == "Front" || go.name == "Side" || go.GetComponent<MolTerminal>())
                    go.transform.SetParent(room, true);
            }
            controller.ambient = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l => l.type == LightType.Directional);
            var strips = new GameObject("Peripheral Lights").transform;
            strips.SetParent(room,false);
            controller.exterior = strips.gameObject;
            foreach (int side in new[]{-1,1})
                for (int i=0; i<4; i++)
                    MuseumInstitutionKit.Slit(strips,new Vector3(side*5.86f,2.25f,-3+i*3),4.2f);
            var station = new GameObject("A-0123").transform;
            station.SetParent(room,false);
            station.position = new Vector3(0,0,2);
            controller.marker = station;
            controller.sound = station.gameObject.AddComponent<AudioSource>();
            controller.sound.playOnAwake = false;
            var ivory = MuseumInteractionKit.Base("Ivory");
            var steel = MuseumInteractionKit.Base("Charcoal");
            var glass = ArchiveGlass();
            var glow = MuseumInteractionKit.LampOn();
            GameObject Part(string name,Vector3 center,Vector3 size,Material material,bool solid=false)
            {
                var go = MuseumEnvironmentKit.WorldBox(name,station,center,size,material,1,false,false);
                return solid ? go : NoCol(go);
            }
            Part("Plinth",new Vector3(0,.02f,0),new Vector3(2.24f,.04f,2.24f),ivory,true);
            Part("Canopy",new Vector3(0,2.65f,0),new Vector3(2.24f,.14f,2.24f),steel);
            Part("Diffuser",new Vector3(0,2.57f,0),new Vector3(1.8f,.015f,1.8f),glow);
            foreach (int sign in new[]{-1,1})
            {
                foreach (int back in new[]{-1,1})
                    Part("Frame",new Vector3(sign*1.09f,1.31f,back*1.09f),new Vector3(.055f,2.56f,.055f),steel);
                Part("Glass",new Vector3(sign*1.09f,1.31f,0),new Vector3(.012f,2.54f,2.12f),glass,true);
                Part("MarkX",new Vector3(sign*.42f,.045f,0),new Vector3(.055f,.006f,.84f),steel);
                Part("MarkZ",new Vector3(0,.045f,sign*.4f),new Vector3(.78f,.006f,.05f),steel);
            }
            Part("Mark",new Vector3(0,.046f,0),new Vector3(.76f,.005f,.74f),glow);
            Part("Rear",new Vector3(0,1.31f,1.09f),new Vector3(2.12f,2.54f,.012f),glass,true);
            controller.left = Part("Glass L",Vector3.zero,new Vector3(1.06f,2.54f,.015f),glass,true).transform;
            controller.right = Part("Glass R",Vector3.zero,new Vector3(1.06f,2.54f,.015f),glass,true).transform;
            var spot = new GameObject("CaseLight").AddComponent<Light>();
            controller.spotlight = spot;
            spot.transform.SetParent(station,false);
            spot.transform.localPosition = new Vector3(0,2.53f,-.48f);
            spot.transform.localRotation = Quaternion.Euler(78,0,0);
            spot.type = LightType.Spot;
            spot.range = 3.6f;
            spot.spotAngle = 85;
            spot.shadows = LightShadows.None;
            controller.SetClosure(0);
            TMP_Text Sign(string name,Vector3 position,float width,float height,float size,string initial)
            {
                var c = MuseumUIBuilder.WorldCanvas(name,width,height,false);
                c.SetParent(station,false);
                c.localPosition = position;
                MuseumUIBuilder.Stretch(MuseumUIBuilder.Img("Panel",c,MuseumPalette.Charcoal).rectTransform);
                var text = MuseumUIBuilder.Text("Label",c,MuseumUIBuilder.KrBold,size,MuseumPalette.Ivory,TextAlignmentOptions.Center,initial);
                MuseumUIBuilder.Stretch(text.rectTransform);
                return text;
            }
            // 등록 정보 디스플레이 — 유리관 안쪽 위 (정면의 마네킹을 가리지 않는 높이)
            controller.monitor = Sign("Monitor",new Vector3(0,2.24f,1.04f),1330,400,64,
                "THE FINAL EXHIBIT\n<size=60%>마지막 전시물 — 활성화 대기</size>");
            controller.nameplate = Sign("Nameplate",new Vector3(0,2.65f,-1.14f),1240,250,120,"FINAL EXHIBIT");
            controller.markGlow = station.Find("Mark").GetComponent<Renderer>();
            controller.markOn = glow; controller.markOff = MuseumInteractionKit.Base("Charcoal");
            controller.markGlow.sharedMaterial = controller.markOff;

            // 최종 관람 패스 스캐너 — 유리관 안 오른쪽 옆 받침대 (정면 거울 속 마네킹의 다리를 가리지 않도록). 손 스캐너는 '손을 올려 주십시오'로 대체.
            var ped = new GameObject("ActivationPedestal").transform; ped.SetParent(station,false); ped.localPosition = new Vector3(.64f,0,.28f); ped.localRotation = Quaternion.Euler(0,64,0);
            MuseumEnvironmentKit.WorldBox("PedestalBody",ped,new Vector3(0,.45f,0),new Vector3(.34f,.9f,.24f),steel,1,false,false);
            var topPlate = new GameObject("Top").transform; topPlate.SetParent(ped,false); topPlate.localPosition = new Vector3(0,.93f,-.02f); topPlate.localRotation = Quaternion.Euler(-28,0,0);
            NoCol(MuseumEnvironmentKit.WorldBox("Plate",topPlate,Vector3.zero,new Vector3(.36f,.03f,.3f),ivory,1,false,false));
            controller.handScanner = null;
            var reader = new GameObject("PassReader").transform; reader.SetParent(topPlate,false); reader.localPosition = new Vector3(0,.018f,0);
            NoCol(MuseumEnvironmentKit.WorldBox("Pad",reader,Vector3.zero,new Vector3(.17f,.006f,.12f),MuseumInteractionKit.Base("Black"),1,false,false));
            var readerLamp = NoCol(MuseumEnvironmentKit.WorldBox("Lamp",reader,new Vector3(0,0,-.085f),new Vector3(.16f,.006f,.014f),steel,1,false,false));
            var readerZone = new GameObject("Zone").transform; readerZone.SetParent(reader,false); readerZone.localPosition = new Vector3(0,.05f,0);
            var ps = reader.gameObject.AddComponent<PassScanner>();
            ps.zone = readerZone; ps.lamp = readerLamp.GetComponent<Renderer>(); ps.lampIdle = steel; ps.lampReady = glow; ps.lampDone = MuseumDeviceKit.Unlit("Quest_Success", MuseumPalette.Success);
            ps.source = controller.sound;
            controller.passScanner = ps;
            // 등록한 패스가 놓이는 자리 — 리더 위에 앞면(로컬 -Z)이 위를 보게 눕힌다
            var slot = new GameObject("PassSlot").transform; slot.SetParent(reader,false); slot.localPosition = new Vector3(0,.012f,0); slot.localRotation = Quaternion.Euler(90,0,0);
            controller.passSlot = slot;
            var rl = MuseumUIBuilder.WorldCanvas("PassLabel",420,90,false); rl.SetParent(reader,false); rl.localPosition = new Vector3(0,.004f,0); rl.localRotation = Quaternion.Euler(90,0,0); rl.localScale = Vector3.one*.0004f;
            var rlt = MuseumUIBuilder.Text("T",rl,MuseumUIBuilder.KrBold,40,MuseumPalette.Ivory,TextAlignmentOptions.Center,"PASS  ·  패스"); MuseumUIBuilder.Stretch(rlt.rectTransform);
            controller.passPrefab = MuseumQuestKit.PassPrefab;


            // 인간형 마네킹 — 유리관 뒤 정면, 플레이어를 마주 본다. 손 스캔 뒤 거울처럼 따라 한다.
            var plane = new GameObject("MirrorPlane").transform; plane.SetParent(room,false); plane.position = new Vector3(0,0,3.3f); plane.rotation = Quaternion.Euler(0,180,0);
            var syncGo = new GameObject("Mannequin_Sync"); syncGo.transform.SetParent(room,false);
            syncGo.transform.position = new Vector3(0,.04f,4.6f); syncGo.transform.rotation = Quaternion.Euler(0,180,0);
            var sync = syncGo.AddComponent<MannequinSync>();
            sync.mirrorPlane = plane; sync.material = MuseumInstitutionKit.GlowMannequin();
            sync.modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MannequinModel.AssetPath);
            controller.sync = sync;
            Box("ReplicaPlinth",new Vector3(0,.02f,4.6f),new Vector3(1.1f,.04f,1.1f),ivory).transform.SetParent(room,true);
            controller.mannequinPlate = null;   // 마네킹은 거울 속 모습으로만 나타난다 — 명판 없음
            // 거울 — 유리관 정면 너머. 켜지기 전에는 검은 면, 켜지면 테두리가 밝아지고 그 안에 마네킹(플레이어의 거울상)이 보인다.
            var mirror = new GameObject("Mirror").transform; mirror.SetParent(room,false); mirror.position = new Vector3(0,0,3.3f);
            foreach (int sx in new[]{-1,1}) NoCol(MuseumEnvironmentKit.WorldBox("MirrorFrame",mirror,new Vector3(sx*.92f,1.25f,0),new Vector3(.08f,2.5f,.08f),steel,1,false,false));
            NoCol(MuseumEnvironmentKit.WorldBox("MirrorFrame",mirror,new Vector3(0,2.52f,0),new Vector3(1.92f,.08f,.08f),steel,1,false,false));
            NoCol(MuseumEnvironmentKit.WorldBox("MirrorBack",mirror,new Vector3(0,1.3f,3.2f),new Vector3(3.2f,2.8f,.05f),MuseumInteractionKit.Base("Black"),1,false,false));
            var mg = new GameObject("MirrorGlow").transform; mg.SetParent(mirror,false);
            foreach (int sx in new[]{-1,1}) NoCol(MuseumEnvironmentKit.WorldBox("Edge",mg,new Vector3(sx*.875f,1.25f,-.045f),new Vector3(.012f,2.44f,.012f),glow,1,false,false));
            NoCol(MuseumEnvironmentKit.WorldBox("Edge",mg,new Vector3(0,2.475f,-.045f),new Vector3(1.76f,.012f,.012f),glow,1,false,false));
            controller.mirrorGlow = mg.gameObject; mg.gameObject.SetActive(false);
            var caseCenter = new GameObject("CaseCenter").transform; caseCenter.SetParent(station,false); caseCenter.localPosition = new Vector3(0,.05f,-.1f); caseCenter.localRotation = Quaternion.Euler(0,180,0);
            controller.caseCenter = caseCenter;

            // SCENE 01 — 세 개의 기록 패널: 입구 정면에 나란히, 그 너머에 마네킹 (가운데 패널은 SCENE 03에서 바닥으로 내려간다)
            controller.resultPanels = new TMP_Text[3]; controller.resultTitles = new TMP_Text[3];
            controller.resultLights = new Light[3]; controller.resultStands = new Transform[3];
            controller.pads = new Renderer[3]; controller.padOff = steel; controller.padOn = glow; controller.padDone = MuseumInteractionKit.Base("Black");
            for (int i=0;i<3;i++)
            {
                var info = MuseumExhibitions.All[i];
                var stand = new GameObject("RecordPanel_"+info.id).transform; stand.SetParent(room,false);
                stand.position = new Vector3((i-1)*2.6f,0,-0.5f);
                NoCol(MuseumEnvironmentKit.WorldBox("Post",stand,new Vector3(0,.5f,.04f),new Vector3(.08f,1f,.08f),steel,1,false,false));
                NoCol(MuseumEnvironmentKit.WorldBox("Foot",stand,new Vector3(0,.01f,.04f),new Vector3(.6f,.02f,.4f),steel,1,false,false));
                var c = MuseumUIBuilder.WorldCanvas("Panel",1100,960,false);
                c.SetParent(stand,false); c.localPosition = new Vector3(0,1.55f,0);
                MuseumUIBuilder.Stretch(MuseumUIBuilder.Img("Board",c,MuseumPalette.Charcoal).rectTransform);
                MuseumUIBuilder.TopLeft(MuseumUIBuilder.Img("Accent",c,info.Color).rectTransform,0,0,1100,14);
                var no = MuseumUIBuilder.Text("No",c,MuseumUIBuilder.EnBold,30,MuseumPalette.Ivory,TextAlignmentOptions.TopLeft,$"{info.Number} / {info.code}   ·   {info.titleKr}");
                MuseumUIBuilder.TopLeft(no.rectTransform,56,44,990,44);
                var ptitle = MuseumUIBuilder.Text("Title",c,MuseumUIBuilder.KrBold,54,MuseumPalette.Ivory,TextAlignmentOptions.TopLeft,"");
                MuseumUIBuilder.TopLeft(ptitle.rectTransform,56,96,990,80); ptitle.textWrappingMode = TextWrappingModes.NoWrap;
                var rt = MuseumUIBuilder.Text("Result",c,MuseumUIBuilder.KrRegular,34,MuseumPalette.Ivory,TextAlignmentOptions.TopLeft,"");
                MuseumUIBuilder.TopLeft(rt.rectTransform,56,200,990,720);
                controller.resultPanels[i] = rt; controller.resultTitles[i] = ptitle; controller.resultStands[i] = stand;
                var l = new GameObject("PanelLight").AddComponent<Light>(); l.transform.SetParent(stand,false);
                l.type = LightType.Spot; l.transform.localPosition = new Vector3(0,3.4f,-1.4f); l.transform.LookAt(stand.position+Vector3.up*1.55f);
                l.spotAngle = 40; l.range = 5; l.intensity = 2f; l.shadows = LightShadows.None; l.color = MuseumPalette.LightCoolWhite;
                controller.resultLights[i] = l;
                // 발판 — 표지판 앞에 서면 해설이 시작된다
                var pad = new GameObject("Pad_"+info.id).transform; pad.SetParent(room,false); pad.position = new Vector3((i-1)*2.6f,0,-1.55f);
                NoCol(MuseumEnvironmentKit.WorldBox("Rim",pad,new Vector3(0,.008f,0),new Vector3(.74f,.016f,.74f),steel,1,false,false));
                var padTop = NoCol(MuseumEnvironmentKit.WorldBox("Light",pad,new Vector3(0,.018f,0),new Vector3(.62f,.006f,.62f),steel,1,false,false));
                NoCol(MuseumEnvironmentKit.WorldBox("Accent",pad,new Vector3(0,.019f,-.34f),new Vector3(.62f,.006f,.04f),MuseumDeviceKit.Unlit("Final_Pad_"+info.id,info.Color),1,false,false));
                controller.pads[i] = padTop.GetComponent<Renderer>();
            }
            // SCENE 02 — 하나의 관람객 번호로 통합
            var ob = MuseumUIBuilder.WorldCanvas("OwnerBanner",3000,260,false); ob.SetParent(room,false); ob.position = new Vector3(0,2.55f,-0.5f);
            controller.ownerText = MuseumUIBuilder.Text("T",ob,MuseumUIBuilder.EnBold,110,MuseumPalette.Ivory,TextAlignmentOptions.Center,"");
            MuseumUIBuilder.Stretch(controller.ownerText.rectTransform);
            controller.ownerBanner = ob.gameObject; ob.gameObject.SetActive(false);
            // SCENE 03 — 마네킹 조명
            var ml = new GameObject("MannequinLight").AddComponent<Light>(); ml.transform.SetParent(room,false);
            ml.type = LightType.Spot; ml.transform.position = new Vector3(0,4.2f,3.6f); ml.transform.LookAt(new Vector3(0,1.1f,4.6f));
            ml.spotAngle = 45; ml.range = 6; ml.intensity = 3f; ml.shadows = LightShadows.None; ml.enabled = false;
            controller.mannequinLight = ml;
            // 엔딩 이후 선택 질문 (YES / NO)
            controller.reflection = MuseumUIBuilder.BuildChoicePanel(null,new Vector3(0,1.5f,0),MuseumPalette.Charcoal);
            controller.reflection.gameObject.SetActive(false);
            controller.mannequin = new GameObject("Replica");
            controller.mannequin.transform.SetParent(station,false);
            controller.mannequin.transform.localPosition = Vector3.up*.05f;
            MuseumOfLies.CentralHall.EditorTools.CentralHallSceneBuilder.Figure(controller.mannequin.transform,false);
            controller.mannequin.SetActive(false);
            var screen = MuseumUIBuilder.WorldCanvas("Exterior",1920,1080,false);
            var image = new GameObject("Fixed shot",typeof(RectTransform),typeof(UnityEngine.UI.RawImage)).GetComponent<UnityEngine.UI.RawImage>();
            image.transform.SetParent(screen,false);
            MuseumUIBuilder.Stretch(image.rectTransform);
            image.raycastTarget = false;
            controller.exteriorImage = image;
            // SCENE 05 — 외부 시점 명판 (화면 오른쪽 아래)
            var pc = new GameObject("Placard",typeof(RectTransform)).GetComponent<RectTransform>(); pc.SetParent(screen,false);
            MuseumUIBuilder.TopLeft(pc,1300,640,560,380);
            MuseumUIBuilder.Stretch(MuseumUIBuilder.Img("Bg",pc,MuseumPalette.Ivory).rectTransform);
            var pct = MuseumUIBuilder.Text("T",pc,MuseumUIBuilder.KrBold,30,MuseumPalette.Charcoal,TextAlignmentOptions.TopLeft,
                "<size=70%>PERMANENT COLLECTION</size>\n<size=130%>HUMAN REPLICA</size>\n인간 모사 개체 · 상설 전시품\n\n<size=70%>EXHIBIT NO.</size>\n<size=150%>"+MuseumSession.RegistrationNo+"</size>\n<size=70%>STATUS</size>   COMPLETE");
            MuseumUIBuilder.TopLeft(pct.rectTransform,30,24,500,340);
            controller.exteriorPlacard = pc.gameObject; pc.gameObject.SetActive(false);
            // 암전 뒤 멀리서 들리는 처음과 같은 안내 방송
            var bc = new GameObject("Broadcast").AddComponent<AudioSource>(); bc.transform.SetParent(room.parent,false);
            bc.playOnAwake = false; bc.spatialBlend = 0f; bc.volume = .45f;
            bc.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 1600;
            controller.broadcast = bc;
            controller.broadcastClips = new[]{ AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"Common/Audio/MOL/ue_opening_a_0.wav"), AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"Common/Audio/MOL/ue_opening_a_2.wav") };
            // 엔딩 외부 시점 (발표 자료 15 / TRUTH ROOM): 같은 유리관 7개가 한 줄 — A-0117 … A-0122는 이미 전시된 개체, 마지막 A-0123이 플레이어.
            // 진행 중에는 꺼져 있고, 외부 시점 한 장면을 그릴 때만 켠다. 이전 개체를 소개하는 대사는 없다.
            var row = new GameObject("ExhibitRow").transform; row.position = new Vector3(0,0,40f);
            var rowFloor = Box("RowFloor",new Vector3(0,-.05f,40.5f),new Vector3(26f,.1f,8f),MuseumInteractionKit.Base("Black"));
            rowFloor.transform.SetParent(row,true);
            const float pitch = 2.75f;
            for (int k=0;k<7;k++)
            {
                bool self = k==6;
                var pos = new Vector3((k-3)*pitch,0,40f);
                string serial = "A-"+(117+k).ToString("0000");
                var cc = ExhibitCase(row,pos,glass,ivory,steel,glow,serial,self);
                if (self) { controller.caseCenter = cc; continue; }
                var fig = new GameObject("Figure_"+serial).transform; fig.SetParent(row,false);
                fig.position = pos+Vector3.up*.05f; fig.rotation = Quaternion.Euler(0,180,0);
                MuseumOfLies.CentralHall.EditorTools.CentralHallSceneBuilder.Figure(fig,false);
                foreach (var r in fig.GetComponentsInChildren<Renderer>()) r.sharedMaterial = MuseumInstitutionKit.GlowMannequin();
            }
            row.gameObject.SetActive(false);
            controller.exhibitRow = row.gameObject;
            var still = new GameObject("ExteriorCamera").AddComponent<Camera>();
            still.transform.SetParent(row,false);
            still.transform.position = new Vector3(0,1.55f,40f-17.5f); still.transform.LookAt(new Vector3(0,1.3f,40f));
            still.fieldOfView = 42; still.enabled = false; still.stereoTargetEye = StereoTargetEyeMask.None;
            still.clearFlags = CameraClearFlags.SolidColor; still.backgroundColor = Color.black;
            controller.exteriorCamera = still;
            controller.screen = screen.gameObject;
            screen.gameObject.SetActive(false);
            var title = MuseumUIBuilder.WorldCanvas("End",1800,900,true);
            controller.title = title.gameObject;
            var end = MuseumUIBuilder.Text("Title",title,MuseumUIBuilder.KrBold,92,MuseumPalette.Ivory,
                TextAlignmentOptions.Center,"THE MUSEUM OF LIES\n<size=55>거짓말하는 박물관</size>\n\n<size=42>END</size>");
            MuseumUIBuilder.TopLeft(end.rectTransform,0,40,1800,580);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(Button(title,"새로운 관람 시작",650,690,500).Button.onClick,controller.NewVisit);
            title.gameObject.SetActive(false);
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),Scenes.Last());
        }

        /// <summary>엔딩 행렬용 유리관 (닫힌 상태) + 명판 + 위 조명. 반환값 = 안쪽 바닥 중심(바깥을 향함).</summary>
        static Transform ExhibitCase(Transform row, Vector3 pos, Material glass, Material ivory, Material steel, Material glow, string plate, bool self)
        {
            var c = new GameObject(self ? "Case_Self" : "Case_"+plate).transform; c.SetParent(row,false); c.position = pos;
            GameObject P(string n, Vector3 p, Vector3 s, Material m) => NoCol(MuseumEnvironmentKit.WorldBox(n,c,p,s,m,1,false,false));
            P("Plinth",new Vector3(0,.02f,0),new Vector3(2.24f,.04f,2.24f),ivory);
            P("Canopy",new Vector3(0,2.65f,0),new Vector3(2.24f,.14f,2.24f),steel);
            P("Diffuser",new Vector3(0,2.57f,0),new Vector3(1.8f,.015f,1.8f),glow);
            foreach (int sx in new[]{-1,1}) foreach (int sz in new[]{-1,1}) P("Frame",new Vector3(sx*1.09f,1.31f,sz*1.09f),new Vector3(.055f,2.56f,.055f),steel);
            foreach (int sx in new[]{-1,1}) P("Glass",new Vector3(sx*1.09f,1.31f,0),new Vector3(.012f,2.54f,2.12f),glass);
            P("Rear",new Vector3(0,1.31f,1.09f),new Vector3(2.12f,2.54f,.012f),glass);
            P("Front",new Vector3(0,1.32f,-1.1f),new Vector3(2.12f,2.54f,.015f),glass);
            var cv = MuseumUIBuilder.WorldCanvas("Nameplate",1240,250,false); cv.SetParent(c,false); cv.localPosition = new Vector3(0,2.65f,-1.14f);
            MuseumUIBuilder.Stretch(MuseumUIBuilder.Img("Panel",cv,MuseumPalette.Charcoal).rectTransform);
            var t = MuseumUIBuilder.Text("Label",cv,MuseumUIBuilder.KrBold,144,MuseumPalette.Ivory,TextAlignmentOptions.Center,plate); MuseumUIBuilder.Stretch(t.rectTransform);
            var l = new GameObject("CaseLight").AddComponent<Light>(); l.transform.SetParent(c,false);
            l.transform.localPosition = new Vector3(0,2.53f,-.48f); l.transform.localRotation = Quaternion.Euler(78,0,0);
            l.type = LightType.Spot; l.range = 3.6f; l.spotAngle = 85; l.shadows = LightShadows.None; l.intensity = self ? 4f : 2.4f;
            var center = new GameObject("CaseCenter").transform; center.SetParent(c,false); center.localPosition = new Vector3(0,.05f,0); center.localRotation = Quaternion.Euler(0,180,0);
            return center;
        }

        static void CaptureReplica(TruthRoomController controller,UnityEngine.UI.RawImage image)
        {
            // Bake the actual closed case once. Quest displays a still without a second render loop.
            controller.SetClosure(1);
            controller.spotlight.intensity = 4;
            controller.mannequin.SetActive(true);
            controller.monitor.transform.parent.gameObject.SetActive(false);
            string path = Root+"Halls/05_TruthRoom/FinalExhibit.png";
            var subtitles = UnityEngine.Object.FindFirstObjectByType<SubtitleDisplay>();
            float opacity = subtitles.group.alpha;
            subtitles.group.alpha = 0;
            Capture(path,new Vector3(1.5f,1.48f,-2.6f),new Vector3(0,1.4f,2),49);
            subtitles.group.alpha = opacity;
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            image.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            controller.monitor.transform.parent.gameObject.SetActive(true);
            controller.mannequin.SetActive(false);
            controller.exterior.SetActive(true);
            controller.SetClosure(0);
        }

        public static void Capture(string path, Vector3 eye, Vector3 target, float fov)
        {
            var cam = new GameObject("Still").AddComponent<Camera>();
            cam.enabled = false;

            cam.fieldOfView = fov;
            cam.transform.position = eye;
            cam.transform.LookAt(target);
            var rt = RenderTexture.GetTemporary(1920,1080,24);
            var prior = RenderTexture.active;
            cam.targetTexture = rt;
            cam.aspect = 16f/9f;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var shot = new Texture2D(1920,1080,TextureFormat.RGB24,false);
            shot.ReadPixels(new Rect(0,0,1920,1080),0,0);
            shot.Apply();
            System.IO.File.WriteAllBytes(path,shot.EncodeToPNG());
            RenderTexture.active = prior;
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            UnityEngine.Object.DestroyImmediate(shot);
            UnityEngine.Object.DestroyImmediate(cam.gameObject);
        }

        static GameObject NoCol(GameObject g)
        {
            var c = g.GetComponent<Collider>();
            if (c) UnityEngine.Object.DestroyImmediate(c);
            return g;
        }

        static Material ArchiveGlass()
        {
            string path=Root+"Halls/05_TruthRoom/M_RegistrationGlass.mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path); if(m) return m;
            m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetFloat("_Surface",1f); m.SetFloat("_Blend",0f); m.SetFloat("_ZWrite",0f);
            m.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue=3000; m.SetOverrideTag("RenderType","Transparent");
            var g=MuseumPalette.LightCoolWhite; g.a=0.115f; m.SetColor("_BaseColor",g); m.SetFloat("_Smoothness",0.32f); m.SetFloat("_Metallic",0.2f);
            AssetDatabase.CreateAsset(m,path); return m;
        }

        [MenuItem("Museum/Build Scene/StyleGuide")]
        public static void BuildStyleGuide()
        {
            System.IO.Directory.CreateDirectory(Root+"StyleGuide"); Shell("StyleGuide");
            for(int i=0;i<MuseumExhibitions.All.Count;i++)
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
            Text(display,"Progress","UNFINISHED EXHIBITION · 기록 모듈 슬롯 01 / 02 / 03",70,70,80,3460,200);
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

            MuseumOfLies.Ability.EditorTools.AbilitySceneBuilder.Build();AddSafety();EditorSceneManager.SaveOpenScenes();
            MuseumOfLies.DoNothing.EditorTools.DoNothingSceneBuilder.Build();AddSafety();EditorSceneManager.SaveOpenScenes();
            BuildTruth();BuildStyleGuide();
            UnityEditor.EditorBuildSettings.scenes=Scenes.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
            EditorSceneManager.OpenScene(Scenes[0]); AssetDatabase.SaveAssets();
        }
        [MenuItem("Museum/Validate 6 Visit Orders")]
        public static string ValidateOrders()
        {
            if(Application.isPlaying) throw new InvalidOperationException("Run validation outside a live visit.");
            int cases=0;bool previous=MuseumSession.AllowUnbuiltHalls;MuseumSession.AllowUnbuiltHalls=false;MuseumSession.ValidationMode=true;
            try {
                foreach(var order in Permutations(MuseumSession.HallIds))
                {
                    MuseumSession.Begin();
                    if(MuseumSession.RegisterModule(order[0])) throw new Exception("Module registered before the pass was tagged");
                    MuseumSession.IssuePass();MuseumSession.TagPass();
                    for(int i=0;i<order.Length;i++) {
                        if(MuseumSession.RegisterModule(order[i])) throw new Exception("Module registered before the hall was completed");
                        MuseumSession.EnterExhibition(order[i]);MuseumSession.CompleteExhibition(order[i],order[i]!="DoNothing");
                        if(MuseumSession.StateOf(order[i])!=MuseumSession.HallState.ModuleAvailable) throw new Exception("ModuleAvailable state");
                        MuseumSession.CollectModule(order[i]);
                        if(MuseumSession.StateOf(order[i])!=MuseumSession.HallState.Collected) throw new Exception("Collected state");
                        if(!MuseumSession.RegisterModule(order[i]) || MuseumSession.RegisterModule(order[i])) throw new Exception("Duplicate registration");
                        if(MuseumSession.RegisteredCount!=i+1 || MuseumSession.CompletedCount!=i+1) throw new Exception("Progress mismatch");
                        if(MuseumSession.FinalUnlocked) throw new Exception("Final opened without the activation button");
                        MuseumSession.CompleteExhibition(order[i],false);
                        if(MuseumSession.CompletedCount!=i+1) throw new Exception("Duplicate completion");
                    }
                    if(!MuseumSession.AllRegistered || !MuseumSession.ActivateFinal() || !MuseumSession.FinalUnlocked || MuseumSession.ActivateFinal()) throw new Exception("Final activation");
                    if(MuseumSession.SuccessfulTasks.Contains("DoNothing") || MuseumSession.CollectedModules.Count!=order.Length) throw new Exception("Exit/module distinction");
                    if(!MuseumSession.VisitOrder.SequenceEqual(order) || MuseumSession.FirstExhibition!=order[0]) throw new Exception("Visit order");
                    MuseumSession.SetRecord("DoNothing.events_reacted", "");
                    MuseumSession.SetRecord("DoNothing.first_reset", "-1.0");
                    if(TruthRoomController.Value("DoNothing.events_reacted")!="반응 없음" || TruthRoomController.Value("DoNothing.first_reset")!="초기화 발생 없음") throw new Exception("Zero versus missing records");
                    if(TruthRoomController.Value("Body.nonexistent")!="측정되지 않음 / 응답 없음") throw new Exception("Missing data");
                    var first=MuseumSession.SessionId;MuseumSession.Begin();if(MuseumSession.CompletedCount!=0 || MuseumSession.FinalUnlocked || MuseumSession.PassTagged || MuseumSession.RegisteredCount!=0 || MuseumSession.Records.Count!=0 || first==MuseumSession.SessionId) throw new Exception("Session overwrite");cases++;
                }
            } finally { MuseumSession.Begin();MuseumSession.AllowUnbuiltHalls=previous;MuseumSession.ValidationMode=false; }
            string report="PASS: "+cases+" visit permutations; pass gate, ModuleAvailable→Collected→Registered, duplicate registration, activation button, early exit, missing data, fresh session.";
            System.IO.Directory.CreateDirectory("Temp/Validation");System.IO.File.WriteAllText("Temp/Validation/visit-orders.txt",report);
            Debug.Log(report);return report;
        }
        static IEnumerable<string[]> Permutations(string[] a)
        { if(a.Length==0) {yield return new string[0];yield break;} foreach(var s in a) foreach(var p in Permutations(a.Where(x=>x!=s).ToArray())) yield return new[]{s}.Concat(p).ToArray(); }
    }
}
