using System.IO;
using UnityEditor;
using UnityEngine;

namespace MuseumOfLies.EditorTools
{
    /// <summary>
    /// 공용 기하 도형 스프라이트 (흰색, 틴트해서 사용): circle, ring, triangle, square, diamond.
    /// 컬러 버튼의 보조 기호(색만으로 구분하지 않기), 기록표 도장 등에 쓴다. 없으면 코드로 생성.
    /// </summary>
    public static class MuseumShapeSprites
    {
        public const string Dir = "Assets/_Museum/Common/Icons/Shapes/";
        public static readonly string[] Names = { "circle", "ring", "triangle", "square", "diamond" };

        public static Sprite Get(string name)
        {
            string path = Dir + "Shape_" + name + ".png";
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s != null) return s;
            Directory.CreateDirectory(Dir);
            const int N = 128;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                // 4×4 supersampling for clean edges
                int hit = 0;
                for (int sy = 0; sy < 4; sy++)
                for (int sx = 0; sx < 4; sx++)
                {
                    float u = (x + (sx + 0.5f) / 4f) / N * 2f - 1f, v = (y + (sy + 0.5f) / 4f) / N * 2f - 1f;
                    if (Inside(name, u, v)) hit++;
                }
                px[y * N + x] = new Color32(255, 255, 255, (byte)(hit * 255 / 16));
            }
            tex.SetPixels32(px);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static bool Inside(string name, float u, float v)
        {
            float r = Mathf.Sqrt(u * u + v * v);
            switch (name)
            {
                case "circle": return r <= 0.92f;
                case "ring": return r <= 0.92f && r >= 0.74f;
                case "square": return Mathf.Abs(u) <= 0.74f && Mathf.Abs(v) <= 0.74f;
                case "diamond": return Mathf.Abs(u) + Mathf.Abs(v) <= 0.95f;
                case "triangle":
                    // apex up, base at v = -0.7, apex at v = 0.9
                    if (v < -0.7f || v > 0.9f) return false;
                    float half = (0.9f - v) / 1.6f * 0.92f;
                    return Mathf.Abs(u) <= half;
            }
            return false;
        }
    }
}
