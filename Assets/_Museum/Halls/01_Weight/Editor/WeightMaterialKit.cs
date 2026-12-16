using System.IO;
using MuseumOfLies.Common;
using UnityEditor;
using UnityEngine;

namespace MuseumOfLies.EditorTools
{
    /// <summary>
    /// WEIGHT 상품 재질 (나무 · 금속 · 스티로폼). 보는 즉시 재질을 알아보고 기존 지식으로 무게를 예상하도록 실제 재질의 특징을 그린다.
    /// Quest 3용: 512 px 알베도 + 256 px 노멀, 실시간 반사 없음(씬의 베이크된 반사 프로브만), 기본 큐브 메시.
    /// 재질 에셋(Materials/WT_Wood · WT_Metal · WT_Foam)이 이미 있으면 그대로 둔다 → 팀이 준비한 재질로 교체해도 빌더가 덮어쓰지 않는다.
    /// 색은 MuseumPalette 토큰에서 파생한다.
    /// </summary>
    public static class WeightMaterialKit
    {
        const string Dir = "Assets/_Museum/Halls/01_Weight/Materials/";
        const string TexDir = Dir + "Textures/";
        const int Size = 512, NSize = 256;

        public static Material Wood() => Get("WT_Wood", "T_Wood", WoodPixel, WoodHeight, 0f, 0.22f);
        public static Material Metal() => Get("WT_Metal", "T_Metal", MetalPixel, MetalHeight, 0.85f, 0.52f);
        public static Material Foam() => Get("WT_Foam", "T_Foam", FoamPixel, FoamHeight, 0f, 0.04f);

        [MenuItem("Museum/Weight/Rebuild Product Materials (overwrite)")]
        static void Rebuild()
        {
            foreach (var n in new[] { "WT_Wood", "WT_Metal", "WT_Foam" }) AssetDatabase.DeleteAsset(Dir + n + ".mat");
            Wood(); Metal(); Foam();
            AssetDatabase.SaveAssets();
        }

        delegate Color Pixel(float u, float v);
        delegate float Height(float u, float v);

        static Material Get(string name, string tex, Pixel pixel, Height height, float metallic, float smooth)
        {
            string path = Dir + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing) return existing;
            if (!AssetDatabase.IsValidFolder(TexDir.TrimEnd('/'))) AssetDatabase.CreateFolder(Dir.TrimEnd('/'), "Textures");
            var albedo = Save(TexDir + tex + ".png", Size, (u, v) => pixel(u, v), false);
            var normal = Save(TexDir + tex + "_N.png", NSize, (u, v) => NormalFrom(height, u, v), true);
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            m.SetTexture("_BaseMap", albedo); m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_BumpMap", normal); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP");
            m.SetFloat("_Metallic", metallic); m.SetFloat("_Smoothness", smooth);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static Texture2D Save(string path, int size, System.Func<float, float, Color> f, bool normal)
        {
            var t = new Texture2D(size, size, TextureFormat.RGB24, false, normal);
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) t.SetPixel(x, y, f((x + 0.5f) / size, (y + 0.5f) / size));
            t.Apply();
            File.WriteAllBytes(Path.GetFullPath(path), t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = !normal; imp.mipmapEnabled = true; imp.wrapMode = TextureWrapMode.Clamp;
            imp.maxTextureSize = size; imp.anisoLevel = 2;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Color NormalFrom(Height h, float u, float v)
        {
            const float e = 1f / NSize, k = 6f;
            float dx = (h(u + e, v) - h(u - e, v)) * k, dy = (h(u, v + e) - h(u, v - e)) * k;
            var n = new Vector3(-dx, -dy, 1f).normalized;
            return new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f);
        }

        static float N(float x, float y) => Mathf.PerlinNoise(x, y);
        static float Hash(int a, int b) { uint h = (uint)(a * 374761393 + b * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return (h & 0xffff) / 65535f; }

        // ───── 나무: 가로 판재 4장 + 테두리 각재(판재 결합 구조) + 못 자국, 자연스러운 나뭇결
        const float Frame = 0.085f;
        static float WoodHeight(float u, float v)
        {
            bool frame = u < Frame || u > 1 - Frame || v < Frame || v > 1 - Frame;
            float h = frame ? 0.9f : 0.6f;
            if (!frame) { float pv = (v - Frame) / (1 - 2 * Frame) * 4f; float d = Mathf.Abs(pv - Mathf.Round(pv)); if (d < 0.025f && pv > 0.1f && pv < 3.9f) h -= 0.5f; }
            float edge = Mathf.Min(Mathf.Abs(u - Frame), Mathf.Abs(u - (1 - Frame)), Mathf.Abs(v - Frame), Mathf.Abs(v - (1 - Frame)));
            if (edge < 0.006f) h -= 0.4f;
            foreach (var (nu, nv) in Nails()) { float r = Vector2.Distance(new Vector2(u, v), new Vector2(nu, nv)); if (r < 0.012f) h -= 0.3f * (1 - r / 0.012f); }
            h += (Grain(u, v, frame) - 0.5f) * 0.08f;
            return h;
        }
        static (float, float)[] Nails()
        {
            float a = Frame * 0.5f, b = 1 - a;
            return new[] { (a, a), (b, a), (a, b), (b, b), (0.5f, a), (0.5f, b), (a, 0.5f), (b, 0.5f) };
        }
        static float Grain(float u, float v, bool vertical)
        {
            float x = vertical && (u < Frame || u > 1 - Frame) ? v : u, y = vertical && (u < Frame || u > 1 - Frame) ? u : v;
            float warp = N(x * 3f, y * 9f) * 2.2f;
            float rings = Mathf.Sin((y * 46f + warp * 3f + N(x * 1.5f, y * 2f) * 4f) * Mathf.PI);
            return Mathf.Clamp01(0.5f + 0.32f * rings + (N(x * 40f, y * 4f) - 0.5f) * 0.35f);
        }
        static Color WoodPixel(float u, float v)
        {
            var light = Color.Lerp(MuseumPalette.Weight, MuseumPalette.Ivory, 0.18f);
            var dark = Color.Lerp(MuseumPalette.Weight, MuseumPalette.Charcoal, 0.42f);
            bool frame = u < Frame || u > 1 - Frame || v < Frame || v > 1 - Frame;
            float plank = frame ? 0 : Mathf.Floor((v - Frame) / (1 - 2 * Frame) * 4f);
            float tone = frame ? 0.82f : 0.9f + Hash((int)plank, 7) * 0.18f;   // 판재마다 조금씩 다른 색
            var c = Color.Lerp(dark, light, Grain(u, v, frame)) * tone;
            float h = WoodHeight(u, v);
            if (h < 0.3f) c = Color.Lerp(c, dark * 0.55f, 0.65f);       // 판재 사이 틈 · 못
            c.a = 1; return c;
        }

        // ───── 금속: 가로 브러시드 결 + 판금 접합부(테두리) + 리벳
        static float MetalHeight(float u, float v)
        {
            float edge = Mathf.Min(u, 1 - u, v, 1 - v);
            float h = edge < 0.06f ? 0.75f : 0.6f;
            if (Mathf.Abs(edge - 0.06f) < 0.004f) h -= 0.35f;
            foreach (var (ru, rv) in Rivets()) { float r = Vector2.Distance(new Vector2(u, v), new Vector2(ru, rv)); if (r < 0.018f) h += 0.35f * Mathf.Sqrt(1 - (r / 0.018f) * (r / 0.018f)); }
            h += (N(u * 3f, v * 260f) - 0.5f) * 0.03f;
            return h;
        }
        static (float, float)[] Rivets()
        {
            var list = new System.Collections.Generic.List<(float, float)>();
            for (int i = 0; i < 5; i++) { float t = 0.12f + i * 0.19f; list.Add((t, 0.03f)); list.Add((t, 0.97f)); list.Add((0.03f, t)); list.Add((0.97f, t)); }
            return list.ToArray();
        }
        static Color MetalPixel(float u, float v)
        {
            var baseC = Color.Lerp(MuseumPalette.DoorSteel, MuseumPalette.Ivory, 0.12f);
            float brush = N(u * 2.5f, v * 300f) * 0.6f + N(u * 9f, v * 900f) * 0.4f;
            var c = baseC * (0.82f + brush * 0.26f);
            float edge = Mathf.Min(u, 1 - u, v, 1 - v);
            if (edge < 0.06f) c *= 0.93f;
            if (Mathf.Abs(edge - 0.06f) < 0.004f) c *= 0.55f;            // 판금 접합부
            foreach (var (ru, rv) in Rivets())
            {
                var d = new Vector2(u - ru, v - rv); float r = d.magnitude;
                if (r < 0.018f) c = Color.Lerp(MuseumPalette.DoorSteel, MuseumPalette.Ivory, 0.35f + 0.4f * Mathf.Clamp01(-d.x - d.y + 0.01f) / 0.03f);
                else if (r < 0.022f) c *= 0.6f;
            }
            c.a = 1; return c;
        }

        // ───── 스티로폼: 아이보리 흰색, 작은 알갱이(비드) 표면, 거칠고 반사 적음
        const float Cell = 1f / 38f;
        static float Bead(float u, float v)
        {
            int cx = Mathf.FloorToInt(u / Cell), cy = Mathf.FloorToInt(v / Cell);
            float best = 9f, second = 9f;
            for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
            {
                int gx = cx + i, gy = cy + j;
                var p = new Vector2((gx + 0.15f + Hash(gx, gy) * 0.7f) * Cell, (gy + 0.15f + Hash(gy, gx + 31) * 0.7f) * Cell);
                float d = Vector2.Distance(p, new Vector2(u, v));
                if (d < best) { second = best; best = d; } else if (d < second) second = d;
            }
            return Mathf.Clamp01((second - best) / Cell * 2.2f);   // 0 = 알갱이 경계, 1 = 알갱이 중앙
        }
        static float FoamHeight(float u, float v) => Mathf.Sqrt(Bead(u, v)) * 0.6f + (N(u * 90f, v * 90f) - 0.5f) * 0.05f;
        static Color FoamPixel(float u, float v)
        {
            var white = Color.Lerp(MuseumPalette.InstitutionWhite, MuseumPalette.Ivory, 0.6f);
            float b = Bead(u, v);
            var c = Color.Lerp(white * 0.84f, white, Mathf.Sqrt(b)) * (0.97f + N(u * 12f, v * 12f) * 0.05f);
            c.a = 1; return c;
        }
    }
}
