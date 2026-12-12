#if UNITY_EDITOR
using System.Collections;
using MuseumOfLies.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MuseumOfLies.Body
{
    /// <summary>
    /// 기본 사양 STEP 1 — 신체 확인 (서사 수정안 03). 사람에게 손을 움직이라고 하는 게 아니라 기계의 작동 여부를 검사하듯:
    /// "양손을 들어 올려 주십시오 / 오른손을 움직여 주십시오 / 왼손을 움직여 주십시오 / 기본 구성품 두 개가 정상적으로 작동하고 있습니다."
    /// 정면에 "M.O.L. / BODY CONFIGURATION" 패널 — 전신 도식 대신 손 두 개(UNIT 01 · UNIT 02)만 표시 (정체를 너무 일찍 노출하지 않음).
    /// 각 단계는 시간 초과 시 자동 진행(막히지 않음). 실행 중에 UI를 만들어 씬 파일은 건드리지 않는다.
    /// </summary>
    public class BodySpecCheck : MonoBehaviour
    {
        Image _dotL, _dotR; TMP_Text _stateL, _stateR, _footer, _count;
        GameObject _root;

        TMP_Text T(Transform p, string s, float size, Color c, Vector2 pos, Vector2 sz, TextAlignmentOptions al)
        {
            var go = new GameObject("T", typeof(RectTransform)); go.transform.SetParent(p, false);
            var t = go.AddComponent<TextMeshProUGUI>(); t.text = s; t.fontSize = size; t.color = c; t.alignment = al; t.textWrappingMode = TextWrappingModes.NoWrap;
            var r = t.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(pos.x, -pos.y); r.sizeDelta = sz;
            return t;
        }
        Image I(Transform p, Color c, Vector2 pos, Vector2 sz)
        {
            var go = new GameObject("I", typeof(RectTransform)); go.transform.SetParent(p, false);
            var im = go.AddComponent<Image>(); im.color = c;
            var r = im.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(pos.x, -pos.y); r.sizeDelta = sz;
            return im;
        }

        void Build(Transform head)
        {
            const float W = 1100, H = 700;
            _root = new GameObject("BodyConfiguration", typeof(RectTransform));
            var c = _root.AddComponent<Canvas>(); c.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)_root.transform; rt.sizeDelta = new Vector2(W, H); rt.localScale = Vector3.one * MuseumTypeScale.WorldCanvasScale;
            var fwd = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            rt.position = head.position + fwd * 1.7f + Vector3.down * 0.15f; rt.rotation = Quaternion.LookRotation(fwd);
            var bg = I(rt, MuseumPalette.Ivory, Vector2.zero, new Vector2(W, H));
            var faint = MuseumPalette.Charcoal;
            T(rt, "M.O.L. / BODY CONFIGURATION", 30, faint, new Vector2(50, 40), new Vector2(800, 44), TextAlignmentOptions.TopLeft);
            T(rt, "UNIT 01", 56, MuseumPalette.Black, new Vector2(120, 140), new Vector2(360, 70), TextAlignmentOptions.TopLeft);
            T(rt, "UNIT 02", 56, MuseumPalette.Black, new Vector2(W - 480, 140), new Vector2(360, 70), TextAlignmentOptions.TopRight);
            _dotL = I(rt, MuseumPalette.LightGray, new Vector2(170, 240), new Vector2(150, 150));
            _dotR = I(rt, MuseumPalette.LightGray, new Vector2(W - 320, 240), new Vector2(150, 150));
            _stateL = T(rt, "대기", 30, faint, new Vector2(120, 410), new Vector2(360, 44), TextAlignmentOptions.TopLeft);
            _stateR = T(rt, "대기", 30, faint, new Vector2(W - 480, 410), new Vector2(360, 44), TextAlignmentOptions.TopRight);
            I(rt, MuseumPalette.LightGray, new Vector2(50, 500), new Vector2(W - 100, 2));
            T(rt, "기본 조작 장치", 30, faint, new Vector2(50, 530), new Vector2(500, 44), TextAlignmentOptions.TopLeft);
            _count = T(rt, "02", 80, MuseumPalette.Black, new Vector2(W - 250, 520), new Vector2(200, 100), TextAlignmentOptions.TopRight);
            _footer = T(rt, "", 28, faint, new Vector2(50, 600), new Vector2(W - 100, 44), TextAlignmentOptions.TopLeft);
        }

        static void Mark(Image dot, TMP_Text state, string text) { if (dot) dot.color = MuseumPalette.Body; if (state) state.text = text; }

        IEnumerator Wait(System.Func<bool> ok, float timeout) { float t = 0; while (!ok() && t < timeout) { t += Time.deltaTime; yield return null; } }
        IEnumerator Say(string id) { bool done = false; if (!DialogueManager.Play(id, () => done = true)) done = true; float t = 0; while (!done && t < 12f) { t += Time.deltaTime; yield return null; } }

        public IEnumerator Run(XRRig rig)
        {
            if (rig == null || rig.head == null) yield break;
            Build(rig.head);
            yield return Say("body_check_intro");
            yield return Say("body_check_raise");
            yield return Wait(() => rig.leftHand && rig.rightHand && rig.leftHand.position.y > rig.head.position.y - 0.2f && rig.rightHand.position.y > rig.head.position.y - 0.2f, 10f);
            Mark(_dotL, _stateL, "감지"); Mark(_dotR, _stateR, "감지");
            float path = 0f; Vector3 prev = rig.rightHand ? rig.rightHand.position : Vector3.zero;
            yield return Say("body_check_right");
            yield return Wait(() => { if (rig.rightHand) { path += (rig.rightHand.position - prev).magnitude; prev = rig.rightHand.position; } return path > 0.3f; }, 8f);
            Mark(_dotR, _stateR, "작동 확인");
            path = 0f; prev = rig.leftHand ? rig.leftHand.position : Vector3.zero;
            yield return Say("body_check_left");
            yield return Wait(() => { if (rig.leftHand) { path += (rig.leftHand.position - prev).magnitude; prev = rig.leftHand.position; } return path > 0.3f; }, 8f);
            Mark(_dotL, _stateL, "작동 확인");
            if (_footer) _footer.text = "신체 구성 정상 · 추가 구성품 지급 가능";
            MuseumSession.SetRecord("Body.spec_check", "UNIT 01 · UNIT 02 작동 확인");
            yield return Say("body_check_ok");
            yield return new WaitForSeconds(1.5f);
            if (_root) Destroy(_root);
        }
    }
}
#endif
