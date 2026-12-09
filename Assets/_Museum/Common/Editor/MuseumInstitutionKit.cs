using MuseumOfLies.Common;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MuseumOfLies.EditorTools
{
    /// <summary>
    /// THE COLD INSTITUTION (서사 기획 12·06·09) — 입구·중앙 홀·진실의 방의 공용 공간 스타일. 전시실(미니게임) 내부는 바꾸지 않는다.
    ///   Bright : 지나치게 밝고 깨끗한 공간 — 무광 흰 벽, 광택 바닥(천장 조명이 비침), 검은 메시 천장 + 촘촘한 가로 선형 조명 (중앙 홀)
    ///   Dim    : 각성 — 어두운 회색 방, 정면 안내 패널 위 한 줄 조명 (입구 / PROLOGUE)
    ///   Void   : 진실의 방 — 검은 벽·광택 검은 바닥, 성긴 선형 조명, 빛나는 진열장과 세로 조명 슬릿
    /// 빌더가 방을 다 만든 뒤 Restyle()을 부르면 M_Env_Gallery* 재질을 바꾸고 천장 조명을 다시 깐다. 광원은 Unlit 띠뿐(실시간 광원 추가 없음).
    /// </summary>
    public static class MuseumInstitutionKit
    {
        public enum Style { Bright, Dim, Void }
        const string Dir = "Assets/_Museum/Common/Materials/Env/";

        static Material Lit(string name, Color c, float smooth, Texture2D tex = null)
        {
            string path = Dir + "M_Inst_" + name + ".mat";
            if (!AssetDatabase.IsValidFolder(Dir.TrimEnd('/'))) AssetDatabase.CreateFolder("Assets/_Museum/Common/Materials", "Env");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool isNew = m == null;
            if (isNew) m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f);
            m.SetTexture("_BaseMap", tex); m.enableInstancing = true;
            if (isNew) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Fine dark grid like an open metal mesh ceiling (code-generated, 4 cells per tile).</summary>
        static Texture2D GridTexture()
        {
            string path = "Assets/_Museum/Common/Textures/Env/T_Inst_CeilingGrid.png";
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (t) return t;
            const int N = 64; var tex = new Texture2D(N, N, TextureFormat.RGBA32, true);
            var line = Color.Lerp(MuseumPalette.InstitutionGrid, MuseumPalette.LightGray, 0.22f);
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                tex.SetPixel(x, y, (x % 16 == 0 || y % 16 == 0) ? line : Color.white * 0f + MuseumPalette.InstitutionGrid);
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path); imp.wrapMode = TextureWrapMode.Repeat; imp.filterMode = FilterMode.Trilinear; imp.anisoLevel = 4;
            foreach (var plat in new[] { "Android", "iPhone" }) { var ps = imp.GetPlatformTextureSettings(plat); ps.overridden = true; ps.format = TextureImporterFormat.RGBA32; imp.SetPlatformTextureSettings(ps); }
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static Material Wall(Style s) => s == Style.Bright ? Lit("Wall", MuseumPalette.InstitutionWhite, 0.15f) : s == Style.Dim ? Lit("DimWall", MuseumPalette.InstitutionDim, 0.2f) : Lit("VoidWall", MuseumPalette.InstitutionVoid, 0.35f);
        public static Material Floor(Style s) => s == Style.Void ? Lit("VoidFloor", MuseumPalette.InstitutionVoidFloor, 0.9f) : s == Style.Dim ? Lit("DimFloor", Color.Lerp(MuseumPalette.InstitutionVoidFloor, MuseumPalette.InstitutionFloor, 0.45f), 0.85f) : Lit("Floor", MuseumPalette.InstitutionFloor, 0.86f);
        public static Material Ceiling() { var m = Lit("CeilingGrid", Color.white, 0.05f, GridTexture()); return m; }

        /// <summary>Mannequin finish that stays readable in the Void room (faint self-illumination, no extra lights).</summary>
        public static Material GlowMannequin()
        {
            var m = Lit("MannequinGlow", MuseumPalette.InstitutionWhite, 0.6f);
            m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            m.SetColor("_EmissionColor", MuseumPalette.InstitutionWhite * 0.32f); EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Rows of transverse linear lights (3 bars per row), symmetric about the room centre so a mirrored room lines up.</summary>
        public static void LightRows(Transform parent, Bounds ceiling, float spacing, float coverage = 0.9f)
        {
            var lightMat = MuseumEnvironmentKit.Mat("LightStrip");
            float w = ceiling.size.x, y = ceiling.min.y - 0.012f, bar = Mathf.Min(w * 0.27f, 3.2f);
            int half = Mathf.FloorToInt(ceiling.size.z * coverage / 2f / spacing);
            for (int k = -half; k <= half; k++)
                for (int b = -1; b <= 1; b++)
                {
                    var go = MuseumEnvironmentKit.WorldBox("InstLight", parent, new Vector3(ceiling.center.x + b * w * 0.31f, y, ceiling.center.z + k * spacing), new Vector3(bar, 0.02f, 0.07f), lightMat, 1f);
                    Object.DestroyImmediate(go.GetComponent<Collider>());
                }
        }

        /// <summary>A short run of bars over one spot (e.g. the final exhibit) — the only brighter area in a Void room.</summary>
        public static void Spot(Transform parent, Vector3 center, float length, float y)
        {
            foreach (float dz in new[] { -0.35f, 0.35f })
            {
                var go = MuseumEnvironmentKit.WorldBox("SpotLight", parent, new Vector3(center.x, y, center.z + dz), new Vector3(length, 0.02f, 0.07f), MuseumEnvironmentKit.Mat("LightStrip"), 1f);
                Object.DestroyImmediate(go.GetComponent<Collider>());
            }
        }

        /// <summary>Vertical light slit on a wall (Unlit). Truth room only.</summary>
        public static void Slit(Transform parent, Vector3 pos, float height)
        {
            var go = MuseumEnvironmentKit.WorldBox("LightSlit", parent, pos, new Vector3(0.03f, height, 0.03f), MuseumEnvironmentKit.Mat("LightStrip"), 1f);
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        public static void Lighting(Style s)
        {
            float k = s == Style.Bright ? 1.06f : s == Style.Dim ? 0.42f : 0.52f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(Color.black, MuseumPalette.LightCoolWhite, k);
            RenderSettings.ambientEquatorColor = Color.Lerp(Color.black, MuseumPalette.InstitutionWhite, k * 0.9f);
            RenderSettings.ambientGroundColor = Color.Lerp(Color.black, MuseumPalette.InstitutionFloor, k * 0.75f);
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) l.intensity = s == Style.Bright ? 0.62f : s == Style.Dim ? 0.2f : 0.38f;
            DynamicGI.UpdateEnvironment();
        }

        /// <summary>Swap the gallery materials of the open scene to the institution style and re-lay the ceiling lights.</summary>
        public static void Restyle(Style s, float rowSpacing = 1.2f)
        {
            var wall = Wall(s); var floor = Floor(s); var ceil = Ceiling();
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r == null) continue;
                var n = r.gameObject.name;
                if (n == "CeilingRail" || n == "LinearLight") { Object.DestroyImmediate(r.gameObject); continue; }
                var m = r.sharedMaterial; if (m == null) continue;
                if (m.name == "M_Env_GalleryWall") r.sharedMaterial = wall;
                else if (m.name == "M_Env_GalleryFloor") r.sharedMaterial = floor;
                else if (m.name == "M_Env_GalleryCeiling" && n == "Ceiling")
                {
                    r.sharedMaterial = ceil;
                    LightRows(r.transform.parent, r.bounds, s == Style.Bright ? rowSpacing : rowSpacing * 2.5f, s == Style.Bright ? 0.92f : s == Style.Dim ? 0.5f : 0.75f);
                }
            }
            Lighting(s);
        }

        /// <summary>Text printed directly on a dark wall switches to Ivory (UI placards stay Ivory/Charcoal).</summary>
        public static void WallText(params string[] canvasNames)
        {
            foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var c = t.canvas ? t.canvas.name : "";
                foreach (var n in canvasNames) if (c == n || t.transform.parent && t.transform.parent.name == n) t.color = MuseumPalette.Ivory;
            }
        }
    }
}
