using System;
using System.Collections;
using TMPro;
using UnityEngine;

namespace MuseumOfLies.TruthRoom
{
    /// <summary>
    /// 엔딩 (서사 기획 10): 시야가 천천히 어두워지고, 검은 화면 위에 문장이 하나씩 나타난다. 카메라는 움직이지 않는다(머리에 붙은 검은 구 + 글자).
    /// 점멸 없음 — 모든 전환은 1초 이상의 부드러운 페이드.
    /// </summary>
    public class EndingSequence : MonoBehaviour
    {
        public TMP_FontAsset font, titleFont;
        public Color textColor = Color.white;

        Transform _sphere; Material _mat; TextMeshPro _text;

        public static readonly string[] Lines =
        {
            "당신은 느꼈습니다.", "당신은 적응했습니다.", "당신은 믿었습니다.", "당신은 선택했습니다.",
        };
        public const string Question = "그렇다면 당신을 인간이 아니라고 부를 이유는 무엇입니까?";

        void Build()
        {
            var cam = Camera.main; if (cam == null) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name = "[EndingBlack]";
            Destroy(go.GetComponent<Collider>());
            _sphere = go.transform; _sphere.SetParent(cam.transform, false); _sphere.localScale = Vector3.one * 1.8f;
            _mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            _mat.SetFloat("_Surface", 1f); _mat.SetFloat("_Blend", 0f); _mat.SetFloat("_Cull", 0f);
            _mat.SetFloat("_ZWrite", 1f); _mat.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
            _mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); _mat.renderQueue = 2999;
            _mat.SetColor("_BaseColor", new Color(0, 0, 0, 0));
            go.GetComponent<Renderer>().sharedMaterial = _mat;
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var t = new GameObject("[EndingText]"); t.transform.SetParent(cam.transform, false); t.transform.localPosition = new Vector3(0, 0, 0.75f);
            _text = t.AddComponent<TextMeshPro>(); _text.font = font; _text.fontSize = 0.55f; _text.alignment = TextAlignmentOptions.Center;
            _text.rectTransform.sizeDelta = new Vector2(1.1f, 0.6f); _text.textWrappingMode = TextWrappingModes.Normal; _text.color = new Color(textColor.r, textColor.g, textColor.b, 0);
        }

        IEnumerator Fade(float from, float to, float s, Action<float> set)
        { for (float t = 0; t < s; t += Time.deltaTime) { set(Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, t / s))); yield return null; } set(to); }

        void Black(float a) { if (_mat) _mat.SetColor("_BaseColor", new Color(0, 0, 0, a)); }
        void TextA(float a) { if (_text) _text.color = new Color(textColor.r, textColor.g, textColor.b, a); }

        IEnumerator Show(string s, float size, float hold, TMP_FontAsset f = null)
        {
            _text.text = s; _text.fontSize = size; _text.font = f ? f : font;
            yield return Fade(0, 1, 1.2f, TextA); yield return new WaitForSeconds(hold); yield return Fade(1, 0, 1.0f, TextA);
        }

        /// <summary>Fade to black → four lines → question → title. Calls onBlack while the screen is still black (cookie ending), then fades back.</summary>
        public IEnumerator Run(Action<Action> onBlack)
        {
            Build();
            yield return Fade(0, 1, 2.5f, Black);
            yield return new WaitForSeconds(1f);
            foreach (var l in Lines) yield return Show(l, 0.5f, 1.6f);
            yield return Show(Question, 0.62f, 3.5f);
            yield return Show("<b>THE MUSEUM OF LIES</b>\n<size=50%>거짓말하는 박물관</size>", 0.9f, 3.5f, titleFont);
            yield return new WaitForSeconds(1.5f);
            bool done = onBlack == null;
            onBlack?.Invoke(() => done = true);
            while (!done) yield return null;
            yield return new WaitForSeconds(1.5f);
            yield return Fade(1, 0, 2.5f, Black);
            if (_sphere) Destroy(_sphere.gameObject);
            if (_text) Destroy(_text.gameObject);
        }
    }
}
