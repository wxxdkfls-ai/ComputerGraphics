using System.Linq;
using MuseumOfLies.Common;
using MuseumOfLies.EditorTools;
using MuseumOfLies.Ability.EditorTools;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace MuseumOfLies.Body.EditorTools
{
    public static class BodySceneBuilder
    {
        const string Dir="Assets/_Museum/Halls/02_Body/";
        const string RigPath="Assets/Samples/XR Interaction Toolkit/3.7.0/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
        static Material Base(string n)=>MuseumInteractionKit.Base(n);
        static Material Blue=>MuseumInteractionKit.Exhibition(MuseumPalette.Exhibition.Body);
        static GameObject Box(string n,Transform parent,Vector3 p,Vector3 size,Material m,bool solid=true)
        {
            var go=MuseumEnvironmentKit.MachineBox(n,parent,p,size,m);
            if(!solid)Object.DestroyImmediate(go.GetComponent<Collider>());return go;
        }
        static TMP_Text Label(string n,Transform parent,Vector3 p,string value,float width=900,float height=160,float size=42,bool dark=false)
        {
            var c=MuseumUIBuilder.WorldCanvas(n,width,height,false);c.SetParent(parent,false);c.localPosition=p;
            var t=MuseumUIBuilder.Text("Text",c,MuseumUIBuilder.KrRegular,size,dark?MuseumPalette.Ivory:MuseumPalette.Charcoal,TextAlignmentOptions.TopLeft,value);
            MuseumUIBuilder.Stretch(t.rectTransform);return t;
        }
        static Transform Point(string n,Transform parent,Vector3 p){var t=new GameObject(n).transform;t.SetParent(parent,false);t.localPosition=p;return t;}
        [MenuItem("Museum/Build Scene/02 Body")]
        public static void Build()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            System.IO.Directory.CreateDirectory(Dir+"Prefabs");System.IO.Directory.CreateDirectory(Dir+"Data");
            var config=AssetDatabase.LoadAssetAtPath<BodyConfig>(Dir+"Data/BodyConfig.asset");
            if(!config){config=ScriptableObject.CreateInstance<BodyConfig>();AssetDatabase.CreateAsset(config,Dir+"Data/BodyConfig.asset");}
            // 작은 작업대에 맞춘 작업 범위 (HAND 03 머리 조작 · HAND 04 조이스틱 이동, 작업대 로컬 좌표)
            config.workspaceMin=new Vector3(-.9f,1.005f,.4f); config.workspaceMax=new Vector3(.9f,1.005f,.98f);
            config.hand04Min=new Vector2(.3f,.45f); config.hand04Max=new Vector2(.9f,.95f); config.hand04Start=new Vector2(.62f,.5f);
            EditorUtility.SetDirty(config);
            MuseumEnvironmentKit.ApplyGalleryLighting();
            var room=new GameObject("BODY Department").transform;
            MuseumEnvironmentKit.WorldBox("Floor",room,new Vector3(0,-.05f,1.3f),new Vector3(8,.1f,8),MuseumEnvironmentKit.Mat("GalleryFloor"),4);
            MuseumEnvironmentKit.WorldBox("Ceiling",room,new Vector3(0,3.65f,1.3f),new Vector3(8,.1f,8),Base("Ivory"),4);
            MuseumEnvironmentKit.LinearCeiling(room,8,8,3.6f,1.3f);
            foreach(int side in new[]{-1,1})MuseumEnvironmentKit.WorldBox("Wall",room,new Vector3(side*4,1.8f,1.3f),new Vector3(.15f,3.6f,8),MuseumEnvironmentKit.Mat("GalleryWall"),4);
            foreach(float z in new[]{-2.7f,5.3f})MuseumEnvironmentKit.WorldBox("Wall",room,new Vector3(0,1.8f,z),new Vector3(8,3.6f,.15f),MuseumEnvironmentKit.Mat("GalleryWall"),4);
            Box("Department Blue Field",room,new Vector3(0,1.8f,5.2f),new Vector3(6.9f,2.9f,.04f),Blue,false);
            Label("Department",room,new Vector3(-.5f,2.65f,5.16f),"THE BODY DEPARTMENT\n신체 확장 부서",3300,400,110,true);
            Label("Question",room,new Vector3(0,1.95f,5.15f),"HOW MANY HANDS CAN BE YOURS?\n당신은 어디까지를 자신의 몸이라고 생각합니까?",3000,300,70,true);
            MuseumEnvironmentKit.Door("BodyDoor",room,new Vector3(0,0,-2.59f),0);
            var origin=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(RigPath));
            var systems=new GameObject("Systems");var rig=systems.AddComponent<XRRig>();rig.origin=origin.transform;rig.locomotion=XRRig.LocomotionMode.LeftStickWalk;rig.Resolve();
            new GameObject("EventSystem",typeof(UnityEngine.EventSystems.EventSystem),typeof(XRUIInputModule));
            var game=systems.AddComponent<BodyGame>();game.rig=rig;game.config=config;
            game.audioSource=systems.AddComponent<AudioSource>();game.audioSource.playOnAwake=false;
            game.lampOff=Base("Charcoal");game.lampOn=MuseumInteractionKit.LampOn();
            var hands=Point("VirtualHands",null,Vector3.zero);
            var left=AbilitySceneBuilder.BuildHand(hands,true,rig.leftHand,Base("Ivory"));
            var right=AbilitySceneBuilder.BuildHand(hands,false,rig.rightHand,Base("Ivory"));
            BodyExtraHand Extra(int no)
            {
                var hand=AbilitySceneBuilder.BuildHand(hands,false,null,Base("Ivory"));var t=hand.transform;t.name="ExtraHand"+no;Object.DestroyImmediate(hand);
                var e=t.gameObject.AddComponent<BodyExtraHand>();e.number=no;e.game=game;e.model=t.Find("Model");e.model.localRotation=Quaternion.Euler(0,0,90);e.model.localPosition=Vector3.up*.055f;
                Box("BodyIDBand",e.model,new Vector3(0,0,-.075f),new Vector3(.04f,.065f,.015f),Blue,false);
                e.label=Label("Registration",t,new Vector3(0,.19f,0),"HAND "+no,420,150,26);return e;
            }
            game.third=Extra(3);game.fourth=Extra(4);game.third.model.gameObject.SetActive(false);game.fourth.model.gameObject.SetActive(false);game.third.label.gameObject.SetActive(false);game.fourth.label.gameObject.SetActive(false);
            var desk=Point("BODY UNIT 01 Workstation",room,Vector3.zero);
            game.workbench=desk;   // HAND 04 조이스틱 이동·고정 좌표 기준
            // 기본 손에도 추가 손과 같은 식별 번호 — 네 손 모두 "지급된 구성품"으로 보이게 (색이 아니라 번호로 구분)
            Label("WristID",left.transform,new Vector3(0,.035f,-.075f),"HAND 01",160,40,15);
            Label("WristID",right.transform,new Vector3(0,.035f,-.075f),"HAND 02",160,40,15);
            // 작업대: 서 있는 자리에서 팔을 크게 뻗지 않아도 되는 크기 (폭 1.9 m · 깊이 0.75 m, 주요 작업 지점은 몸에서 약 0.55–0.6 m)
            Box("Top",desk,new Vector3(0,.91f,.62f),new Vector3(1.9f,.1f,.75f),Base("Ivory"));
            foreach(int side in new[]{-1,1}){
                Box("BlueLeg",desk,new Vector3(side*.84f,.43f,.64f),new Vector3(.15f,.86f,.6f),Blue);
                Box("Edge",desk,new Vector3(side*.98f,.95f,.62f),new Vector3(.065f,.11f,.75f),Blue);
            }
            Box("FrontBand",desk,new Vector3(0,.83f,.245f),new Vector3(1.9f,.12f,.03f),Blue);
            Label("UnitID",desk,new Vector3(0,.83f,.224f),"BODY / UNIT 01 · EXPANSION WORKSTATION",1800,75,35,true);
            game.spawnPoint=Point("CubeOutput",desk,new Vector3(-.4f,1.02f,.6f));
            Box("OutputTray",desk,new Vector3(-.4f,.974f,.6f),new Vector3(.25f,.025f,.25f),Base("LightGray"));
            BodyHoldSwitch Switch(string id,float x,MuseumPalette.Signal color,float z=.84f)
            {
                var tr=Point("Switch"+id,desk,new Vector3(x,1.005f,z));var sw=tr.gameObject.AddComponent<BodyHoldSwitch>();sw.game=game;sw.switchId=id;sw.contact=tr;
                Box("Base",tr,new Vector3(0,-.028f,0),new Vector3(.24f,.04f,.24f),Base("Charcoal"));
                sw.cap=Point("Cap",tr,Vector3.zero);Box("PressSurface",sw.cap,Vector3.zero,new Vector3(.17f,.018f,.17f),MuseumInteractionKit.Interaction(color),false);
                sw.lamp=Box("Lamp",tr,new Vector3(.095f,.006f,.09f),new Vector3(.023f,.014f,.023f),game.lampOff,false).GetComponent<Renderer>();sw.off=game.lampOff;sw.on=game.lampOn;
                sw.label=Label("State",tr,new Vector3(0,.14f,.08f),"SWITCH "+id,320,100,29);return sw;
            }
            // HAND03 스위치는 생성 버튼 바로 위쪽에 두어 양손 조작 공간을 확보한다.
            game.switchA=Switch("A",-.14f,MuseumPalette.Signal.Yellow,.84f);
            game.switchB=Switch("B",.8f,MuseumPalette.Signal.Green,.7f);
            for(int i=0;i<4;i++) {
                game.slots[i]=Point("StackSlot"+i,desk,new Vector3(.22f,1.015f+i*.092f,.58f));
                game.slotLamps[i]=Box("SlotIndicator"+i,desk,new Vector3(.36f,1.015f+i*.092f,.58f),new Vector3(.025f,.025f,.025f),game.lampOff,false).GetComponent<Renderer>();
                Label("SlotLabel"+i,desk,new Vector3(.5f,1.02f+i*.092f,.575f),(i+1)+" "+new[]{"● RED","▲ YELLOW","■ GREEN","◆ BLUE"}[i],260,55,22);
            }
            Box("StackBase",desk,new Vector3(.22f,.974f,.58f),new Vector3(.22f,.025f,.22f),Base("LightGray"));
            var handle=Box("LeftFrameGrip",desk,new Vector3(-.72f,1.035f,.55f),new Vector3(.075f,.06f,.18f),Base("Charcoal"));   // 왼손 프레임 유지 — 몸 가까이
            var rb=handle.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;
            game.frameHandle=handle.AddComponent<XRGrabInteractable>();game.frameHandle.trackPosition=false;game.frameHandle.trackRotation=false;game.frameHandle.throwOnDetach=false;
            Label("GripInstruction",desk,new Vector3(-.72f,1.16f,.6f),"왼손 GRIP\nFRAME HOLD",300,110,26);
            var click=ProceduralSfx.Ding();var deny=ProceduralSfx.ResetTone();
            PhysicalButton Button(string n,Vector3 p,MuseumPalette.Signal color,string label,string glyph,float diameter=.09f)
            {
                var b=MuseumDeviceKit.RoundButton(desk,n,p,Quaternion.identity,color,label,glyph,click,deny,diameter);
                b.pokers=new[]{left.indexTip,right.indexTip};return b;
            }
            for(int i=0;i<4;i++)game.colorButtons[i]=Button("Color"+i,new Vector3(-.82f+i*.16f,.965f,.38f),(MuseumPalette.Signal)i,new[]{"RED","YELLOW","GREEN","BLUE"}[i],new[]{"●","▲","■","◆"}[i]);
            game.spawnButton=Button("Spawn",new Vector3(-.14f,.965f,.38f),MuseumPalette.Signal.Green,"생성","+",.1f);
            game.recycleButton=Button("RecycleCubes",new Vector3(.14f,.965f,.38f),MuseumPalette.Signal.Yellow,"큐브 정리","↺");
            game.continueButton=Button("Continue",new Vector3(.4f,.965f,.38f),MuseumPalette.Signal.Blue,"다음 업무","▶",.1f);
            game.resetHandsButton=Button("ResetHands",new Vector3(.62f,.965f,.38f),MuseumPalette.Signal.Yellow,"손 복구","↺");
            game.hintButton=Button("Hint",new Vector3(.82f,.965f,.38f),MuseumPalette.Signal.Blue,"도움말","?");
            for(int i=0;i<4;i++)game.cubePrefabs[i]=CubePrefab(i);
            var display=Point("MissionDisplay",room,new Vector3(0,1.97f,2.08f));
            Box("Housing",display,Vector3.zero,new Vector3(2.65f,.95f,.1f),Base("Ivory"));
            Box("Screen",display,new Vector3(0,0,-.06f),new Vector3(2.52f,.84f,.025f),Base("Charcoal"),false);
            var c=MuseumUIBuilder.WorldCanvas("HUD",2450,800,false);c.SetParent(display,false);c.localPosition=new Vector3(0,0,-.078f);
            TMP_Text HUD(string name,float y,float height,float size){var t=MuseumUIBuilder.Text(name,c,MuseumUIBuilder.KrRegular,size,MuseumPalette.Ivory,TextAlignmentOptions.TopLeft,"");MuseumUIBuilder.TopLeft(t.rectTransform,55,y,2340,height);return t;}
            game.stageText=HUD("Stage",25,95,43);game.missionText=HUD("Mission",130,180,52);game.sequenceText=HUD("Sequence",330,100,48);game.switchText=HUD("Switches",450,130,38);
            game.spawnerText=HUD("Spawner",620,110,32);
            game.registrationText=Label("Registration",room,new Vector3(-1.7f,1.85f,1.75f),"REGISTERED HANDS",650,450,39);
            MuseumNarrativeKit.AddDialogueSystem();MuseumNarrativeKit.AddTerminal(room,new Vector3(-2.6f,0,1.5f),25);
            game.intro=MuseumNarrativeKit.AddIntroPanel(room,new Vector3(0,1.55f,1.25f),Quaternion.identity);
            game.intro.Apply(MuseumExhibitions.Body,"그립: 큐브 잡기 / 놓기 · X: 고개로 HAND03 조작\nA: 양손 중점으로 HAND04 조작 · 놓으면 고정\n왼쪽 스틱 이동 · 오른쪽 스냅 회전 · B/Y 2초 종료");
            game.survey=MuseumUIBuilder.BuildChoicePanel(room,new Vector3(0,1.5f,1.3f),MuseumPalette.Body);
            game.survey.Hide();
            var result=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MuseumUIBuilder.Dir+"UI_ResultPanel.prefab"),room);result.transform.position=new Vector3(0,1.5f,1.3f);game.result=result.GetComponent<ResultPanel>();game.result.primaryButton.SetText("중앙 홀 복귀");game.result.secondaryButton.SetText("재검정");game.result.Show(false);
            Box("RecordPrinter",room,new Vector3(2.6f,.55f,1.3f),new Vector3(.85f,1.1f,.7f),Base("Ivory"));
            Box("RecordBand",room,new Vector3(2.6f,1, .94f),new Vector3(.85f,.1f,.025f),Blue,false);
            Label("RecordID",room,new Vector3(2.6f,.85f,.92f),"BODY / UNIT 03\nRECORD UNIT",700,160,45);
            game.issuer=MuseumNarrativeKit.AddIssuer(room,new Vector3(2.6f,1.17f,1.25f),null);
            game.paper=Point("BodyRecordCard",room,new Vector3(2.6f,1.5f,1.22f)).gameObject;game.recordCard=MuseumUIBuilder.BuildRecordCard(game.paper.transform,MuseumPalette.Body);game.paper.SetActive(false);
            Label("Safety",room,new Vector3(0,2.65f,2.02f),"왼쪽 스틱 이동 · 오른쪽 스틱 회전 · 그립 잡기\nX: HAND03 · A: HAND04 · B/Y 2초 종료 · 왼쪽 메뉴: 즉시 중단",2400,220,40);
            MuseumIntegrationBuilder.AddSafety();
            MuseumEnvironmentKit.BakeProbe("BODY Reflection",new Vector3(0,1.7f,1.3f),new Vector3(8,3.6f,8),Dir+"BodyReflection.exr");
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),Dir+"Body.unity");
            var scenes=EditorBuildSettings.scenes.Where(x=>x.path!=Dir+"Body.unity").ToList();scenes.Add(new EditorBuildSettingsScene(Dir+"Body.unity",true));EditorBuildSettings.scenes=scenes.ToArray();AssetDatabase.SaveAssets();
        }
        static BodyCube CubePrefab(int color)
        {
            var root=new GameObject("BodyCube"+color);var visual=new GameObject("Shell");visual.transform.SetParent(root.transform,false);visual.transform.localScale=Vector3.one*.09f;
            visual.AddComponent<MeshFilter>().sharedMesh=MuseumInteractionKit.BevelCubeMesh();visual.AddComponent<MeshRenderer>().sharedMaterial=MuseumInteractionKit.Interaction((MuseumPalette.Signal)color);
            root.AddComponent<BoxCollider>().size=Vector3.one*.09f;var rb=root.AddComponent<Rigidbody>();rb.mass=.12f;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            var c=root.AddComponent<BodyCube>();c.colorIndex=color;c.grab=root.AddComponent<XRGrabInteractable>();c.grab.throwOnDetach=false;
            Label("Symbol",root.transform,new Vector3(0,0,-.0456f),new[]{"●","▲","■","◆"}[color],72,72,48,true);
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,Dir+"Prefabs/BodyCube"+color+".prefab");Object.DestroyImmediate(root);return prefab.GetComponent<BodyCube>();
        }
    }
}
