#if UNITY_EDITOR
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

        /// <summary>엔딩 크레딧. 이름을 넣으려면 이 배열만 고치면 된다 (빌더 재실행 불필요).</summary>
        public string[] credits =
        {
            "<size=60%>EXHIBITIONS</size>\n01  감각 — 무게를 팝니다\n02  신체 — 기본 사양\n03  자아 — 재능을 보증합니다\n04  의지 — 잠시만 기다려 주십시오",
            "<size=60%>A COMPUTER GRAPHICS FINAL PROJECT</size>\n기획 · 개발  —  2인 팀",
            "<size=60%>BUILT WITH</size>\nUnity 6 · XR Interaction Toolkit · Meta Quest 3",
        };

        public bool Ready => _sphere != null;
        public void Prepare() { if (!Ready) Build(); }
        public IEnumerator ToBlack(float seconds) { Prepare(); yield return Fade(CurrentBlack, 1, seconds, Black); }
        public IEnumerator FromBlack(float seconds) { Prepare(); yield return Fade(CurrentBlack, 0, seconds, Black); }
        public IEnumerator Card(string s, float size, float hold, bool title = false) { Prepare(); yield return Show(s, size, hold, title ? titleFont : font); }
        float CurrentBlack => _mat ? _mat.GetColor("_BaseColor").a : 0f;

        /// <summary>타이틀 → 크레딧 (검은 화면 위, 카메라 고정).</summary>
        public IEnumerator TitleAndCredits()
        {
            yield return Card("<b>THE MUSEUM OF LIES</b>\n<size=50%>거짓말하는 박물관</size>", 0.9f, 3.5f, true);
            yield return new WaitForSeconds(1.2f);
            foreach (var c in credits) { yield return Card(c, 0.42f, 2.8f); yield return new WaitForSeconds(0.5f); }
        }

        public void Cleanup()
        {
            if (_sphere) Destroy(_sphere.gameObject);
            if (_text) Destroy(_text.gameObject);
            _sphere = null; _text = null;
        }
    }
}
#endif
