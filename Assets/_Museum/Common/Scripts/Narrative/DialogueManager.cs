using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MuseumOfLies.Common
{
    /// <summary>
    /// 공통 대사 시스템 (마스터 §46). 한 번에 하나의 음성만, 우선순위가 높은 대사가 끼어들고 낮은 반응 대사는 무시/대기,
    /// 문장 단위 자막(음성이 없으면 글자 수로 시간 계산 — 음성 없이도 진행 가능), 세션당 재생 횟수·쿨다운,
    /// A/X 버튼으로 건너뛰기(canSkip). 종료 기능(B/Y)은 대사와 무관하게 항상 동작한다.
    /// 씬마다 PF_DialogueSystem 하나. 다른 스크립트는 DialogueManager.Play("id")로만 호출.
    /// </summary>
    public class DialogueManager : MonoBehaviour
    {
        public static DialogueManager Instance { get; private set; }

        public DialogueLibrary library;
        public AudioSource voice;
        public SubtitleDisplay subtitle;
        [Tooltip("Seconds per character when a line has no voice clip")]
        public float secondsPerChar = 0.1f;
        public float minLineSeconds = 1.8f;
        public float gapSeconds = 0.25f;

        public bool skipInputEnabled = true;
        public bool IsPlaying => _current != null;
        public string CurrentId => _current?.dialogueId;
        public float VoiceLevel { get; private set; }

        DialogueData _current;
        int _line;
        float _lineEnd, _gap;
        Action _onDone;
        readonly Queue<(DialogueData d, Action cb)> _queue = new Queue<(DialogueData, Action)>();
        readonly Dictionary<string, float> _lastPlayed = new Dictionary<string, float>();
        InputAction _skip;
        readonly float[] _samples = new float[128];

        void Awake()
        {
            Instance = this;
            _skip = new InputAction("SkipLine", InputActionType.Button);
            _skip.AddBinding("<XRController>{LeftHand}/primaryButton");
            _skip.AddBinding("<XRController>{RightHand}/primaryButton");
            _skip.AddBinding("<Keyboard>/space");
        }
        void OnEnable() { _skip.Enable(); }
        void OnDisable() { _skip.Disable(); }
        void OnDestroy() { if (Instance == this) Instance = null; _skip?.Dispose(); }

        /// <summary>Play by id. Returns false if unknown, over its play limit, cooling down, or dropped by priority.</summary>
        public static bool Play(string id, Action onDone = null)
        {
            if (Instance != null) return Instance.PlayInternal(id, onDone);
            onDone?.Invoke(); // no voice/system must never block registration or ending
            return false;
        }

        /// <summary>True if this dialogue would still play (unknown ids → false).</summary>
        public static bool CanPlay(string id)
        {
            var d = Instance && Instance.library ? Instance.library.Find(id) : null;
            return d != null && MuseumSession.CanPlayDialogue(id, d.maxPlayCount);
        }

        public static void StopAll() { if (Instance) { Instance.Stop(); Instance._queue.Clear(); } }

        /// <summary>음성 안내 컨트롤 (피드백 06): 지금 대사를 처음부터 다시 듣기 — 재생 중이 아니면 마지막 대사를 다시 들려준다(콜백 없이).</summary>
        public static void Replay()
        {
            if (Instance == null) return;
            if (Instance._current != null) { Instance._line = -1; Instance.NextLine(); return; }
            if (Instance._last != null) { Instance._current = Instance._last; Instance._onDone = null; Instance._line = -1; Instance.NextLine(); }
        }
        /// <summary>건너뛰기 — 지금 문장을 넘긴다(건너뛸 수 있는 대사만).</summary>
        public static void Skip() { if (Instance && Instance._current != null && Instance._current.canSkip) Instance.NextLine(); }
        DialogueData _last;

        bool PlayInternal(string id, Action onDone)
        {
            var d = library ? library.Find(id) : null;
            if (d == null) { Debug.LogWarning("[Dialogue] unknown id: " + id); onDone?.Invoke(); return false; }
            if (!MuseumSession.CanPlayDialogue(id, d.maxPlayCount)) { onDone?.Invoke(); return false; }
            if (d.cooldown > 0f && _lastPlayed.TryGetValue(id, out float t) && Time.unscaledTime - t < d.cooldown) { onDone?.Invoke(); return false; }
            if (d.requiredCompletedCount >= 0 && MuseumSession.CompletedCount != d.requiredCompletedCount) { onDone?.Invoke(); return false; }

            if (_current != null)
            {
                if (d.priority > _current.priority) { var cb = _onDone; Stop(); cb?.Invoke(); }
                else if (d.kind == DialogueData.Kind.Reaction) { onDone?.Invoke(); return false; }   // never stack reactions
                else { _queue.Enqueue((d, onDone)); return true; }
            }
            Begin(d, onDone);
            return true;
        }

        void Begin(DialogueData d, Action onDone)
        {
            _current = d; _last = d; _onDone = onDone; _line = -1;
            MuseumSession.MarkDialogue(d.dialogueId);
            _lastPlayed[d.dialogueId] = Time.unscaledTime;
            NextLine();
        }

        void NextLine()
        {
            _line++;
            if (_current == null) return;
            if (_line >= _current.lines.Count) { Finish(); return; }
            var l = _current.lines[_line];
            float rate = MuseumSettings.VoiceRate;
            float dur = Mathf.Max(minLineSeconds / rate, (l.text?.Length ?? 0) * secondsPerChar / rate);
            if (voice)
            {
                voice.Stop();
                voice.pitch = MuseumSettings.VoicePitch;
                if (l.clip) { voice.clip = l.clip; voice.Play(); dur = Mathf.Max(dur * 0.6f, l.clip.length / voice.pitch + 0.15f); }
            }
            _lineEnd = Time.unscaledTime + dur;
            if (subtitle) subtitle.Show(_current.speaker, l.text, _current.canSkip, _line + 1, _current.lines.Count);
        }

        void Finish()
        {
            var cb = _onDone;
            _current = null; _onDone = null;
            if (subtitle) subtitle.Hide();
            _gap = gapSeconds;
            cb?.Invoke();
        }

        void Stop()
        {
            if (voice) voice.Stop();
            _current = null; _onDone = null;
            if (subtitle) subtitle.Hide();
        }

        void Update()
        {
            if (voice && voice.isPlaying)
            {
                voice.GetOutputData(_samples, 0);
                float sum = 0f; foreach (var s in _samples) sum += s * s;
                VoiceLevel = Mathf.Lerp(VoiceLevel, Mathf.Clamp01(Mathf.Sqrt(sum / _samples.Length) * 6f), 0.4f);
            }
            else VoiceLevel = Mathf.Lerp(VoiceLevel, IsPlaying ? 0.15f : 0f, 0.2f);
            if (subtitle) subtitle.SetLevel(VoiceLevel);

            if (_current == null)
            {
                if (_gap > 0f) { _gap -= Time.unscaledDeltaTime; return; }
                if (_queue.Count > 0) { var (d, cb) = _queue.Dequeue(); Begin(d, cb); }
                return;
            }
            if (_current.canSkip && (skipInputEnabled && _skip.WasPressedThisFrame())) { NextLine(); return; }
            if (Time.unscaledTime >= _lineEnd) NextLine();
        }
    }
}
