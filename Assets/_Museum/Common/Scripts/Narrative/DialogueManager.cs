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
        public bool IsPlaying => _current != null && !_suspended;
        public string CurrentId => _current?.dialogueId;
        public float VoiceLevel { get; private set; }

        static readonly HashSet<InstructionPanel> VisibleInstructions = new HashSet<InstructionPanel>();

        AudioSource _labVoice;
        double _labVoiceStarts;
        bool _suspended;
        float _suspendedAt;

        DialogueData _current;
        int _line;
        float _lineEnd, _speechEnd, _gap;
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

        public static void SetInstructionVisible(InstructionPanel panel, bool visible)
        {
            if (visible) VisibleInstructions.Add(panel);
            else VisibleInstructions.Remove(panel);
            if (Instance && visible) Instance.RefreshGuidancePriority();
        }

        public static void PlayLabGuide(AudioSource source, AudioClip clip, AudioClip cue = null)
        {
            if (!source || !clip || !source.isActiveAndEnabled) return;
            float delay = cue ? 0.7f : 0f;
            source.Stop();
            source.clip = clip;
            if (Instance)
            {
                Instance._labVoice = source;
                Instance._labVoiceStarts = AudioSettings.dspTime + delay;
                Instance.Suspend();
            }
            if (cue)
            {
                source.PlayOneShot(cue, 0.6f);
                source.PlayDelayed(delay);
            }
            else source.Play();
        }

        bool LabGuidanceActive => VisibleInstructions.Count > 0 ||
            (_labVoice && _labVoice.isActiveAndEnabled &&
                (_labVoice.isPlaying || AudioSettings.dspTime < _labVoiceStarts));

        bool RefreshGuidancePriority()
        {
            if (LabGuidanceActive)
            {
                Suspend();
                return true;
            }
            if (_suspended)
            {
                _suspended = false;
                if (_current != null)
                {
                    _lineEnd += Time.unscaledTime - _suspendedAt;
                    _speechEnd += Time.unscaledTime - _suspendedAt;
                    if (voice) voice.UnPause();
                    ShowCurrentSubtitle();
                }
            }
            return false;
        }

        void Suspend()
        {
            if (_suspended) return;
            _suspended = true;
            _suspendedAt = Time.unscaledTime;
            if (voice) voice.Pause();
            if (subtitle) subtitle.HideImmediately();
            VoiceLevel = 0f;
        }

        /// <summary>Play by id. Returns false if unknown, over its play limit, cooling down, or dropped by priority.</summary>
        /// <summary>현재 재생 중인 대사의 줄 번호 (재생 중이 아니면 -1). 화면 표시를 대사와 맞출 때 쓴다.</summary>
        public int CurrentLine => _current != null ? _line : -1;

        public static bool Play(string id, Action onDone = null)
        {
            if (Instance != null) return Instance.PlayInternal(id, onDone);
            onDone?.Invoke(); // no voice/system must never block registration or ending
            return false;
        }

        /// <summary>
        /// 실행 중에 만든 한 줄 대사(실제 기록 수치 포함)를 재생한다. clip이 없으면 자막만 표시.
        /// 다른 대사가 재생 중이면 끝난 뒤 재생된다(호출자는 onDone을 기다린다).
        /// </summary>
        public static bool PlayComposed(string id, string text, AudioClip clip, Action onDone = null, float pauseAfter = 0f)
        {
            if (Instance == null) { onDone?.Invoke(); return false; }
            var d = ScriptableObject.CreateInstance<DialogueData>();
            d.dialogueId = id; d.kind = DialogueData.Kind.Final; d.priority = 3; d.canSkip = true;
            d.voiceProfile = DialogueData.VoiceProfile.Record;
            d.lines.Add(new DialogueData.Line { text = text, clip = clip, pauseAfter = pauseAfter });
            Instance.StartCoroutine(Instance.ComposedWhenFree(d, onDone));
            return true;
        }
        System.Collections.IEnumerator ComposedWhenFree(DialogueData d, Action onDone)
        {
            while (_current != null || _queue.Count > 0 || LabGuidanceActive) yield return null;
            Begin(d, onDone);
        }

        /// <summary>True if this dialogue would still play (unknown ids → false).</summary>
        public static bool CanPlay(string id)
        {
            var d = Instance && Instance.library ? Instance.library.Find(id) : null;
            return d != null && d.HasPlayableLines && MuseumSession.CanPlayDialogue(id, d.maxPlayCount);
        }

        public static void StopAll() { if (Instance) { Instance.Stop(); Instance._queue.Clear(); } }

        /// <summary>음성 안내 컨트롤 (피드백 06): 지금 대사를 처음부터 다시 듣기 — 재생 중이 아니면 마지막 대사를 다시 들려준다(콜백 없이).</summary>
        public static void Replay()
        {
            if (Instance == null || Instance.RefreshGuidancePriority()) return;
            if (Instance._current != null) { Instance._line = -1; Instance.NextLine(); return; }
            if (Instance._last != null) { Instance._current = Instance._last; Instance._onDone = null; Instance._line = -1; Instance.NextLine(); }
        }
        /// <summary>건너뛰기 — 지금 문장을 넘긴다(건너뛸 수 있는 대사만).</summary>
        public static void Skip() { if (Instance && !Instance.RefreshGuidancePriority() && Instance._current != null && Instance._current.canSkip) Instance.NextLine(); }
        DialogueData _last;

        bool PlayInternal(string id, Action onDone)
        {
            var d = library ? library.Find(id) : null;
            if (d == null) { Debug.LogWarning("[Dialogue] unknown id: " + id); onDone?.Invoke(); return false; }
            if (!d.HasPlayableLines || !MuseumSession.CanPlayDialogue(id, d.maxPlayCount)) { onDone?.Invoke(); return false; }
            if (d.cooldown > 0f && _lastPlayed.TryGetValue(id, out float t) && Time.unscaledTime - t < d.cooldown) { onDone?.Invoke(); return false; }
            if (d.requiredCompletedCount >= 0 && MuseumSession.CompletedCount != d.requiredCompletedCount) { onDone?.Invoke(); return false; }

            if (RefreshGuidancePriority())
            {
                _queue.Enqueue((d, onDone));
                return true;
            }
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
            if (_current == null) return;
            do { _line++; }
            while (_line < _current.lines.Count && _current.lines[_line].skipPlayback);
            if (_line >= _current.lines.Count) { Finish(); return; }
            var l = _current.lines[_line];
            var profile = _current.voiceProfile;
            float baseRate = profile switch
            {
                DialogueData.VoiceProfile.Guidance => 1.15f,
                DialogueData.VoiceProfile.Record => 0.98f,
                DialogueData.VoiceProfile.Story => 0.95f,
                DialogueData.VoiceProfile.Legacy => MuseumSettings.ClipBaseRate,
                _ => 1f
            };
            float rate = baseRate * MuseumSettings.VoiceRate / MuseumSettings.ClipBaseRate;
            float dur = Mathf.Max(minLineSeconds / rate, (l.text?.Length ?? 0) * secondsPerChar / rate);
            if (voice)
            {
                voice.Stop();
                voice.pitch = rate / MuseumSettings.ClipBaseRate;
                if (l.clip)
                {
                    voice.clip = l.clip;
                    voice.Play();
                    dur = l.clip.length / voice.pitch;
                }
            }
            float gap = profile switch
            {
                DialogueData.VoiceProfile.Guidance => 0.3f,
                DialogueData.VoiceProfile.Record => 0.8f,
                DialogueData.VoiceProfile.Story => 1.2f,
                DialogueData.VoiceProfile.Internal => 0.4f,
                DialogueData.VoiceProfile.Safety => 0.7f,
                DialogueData.VoiceProfile.Normal => 0.5f,
                _ => 0f
            };
            _speechEnd = Time.unscaledTime + dur;
            _lineEnd = _speechEnd + (l.pauseAfter > 0f ? l.pauseAfter : gap);
            ShowCurrentSubtitle();
        }

        void ShowCurrentSubtitle()
        {
            if (!subtitle || Time.unscaledTime >= _speechEnd) return;
            int position = 0, total = 0;
            for (int i = 0; i < _current.lines.Count; i++)
            {
                if (_current.lines[i].skipPlayback) continue;
                total++;
                if (i <= _line) position++;
            }
            subtitle.Show(_current.speaker, _current.lines[_line].text, _current.canSkip, position, total);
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
            if (RefreshGuidancePriority()) return;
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
                if (_queue.Count > 0) { var (d, cb) = _queue.Dequeue(); PlayInternal(d.dialogueId, cb); }
                return;
            }
            if (_current.canSkip && (skipInputEnabled && _skip.WasPressedThisFrame())) { NextLine(); return; }
            if (Time.unscaledTime >= _lineEnd) NextLine();
            else if (subtitle && Time.unscaledTime >= _speechEnd && Time.unscaledTime - Time.unscaledDeltaTime < _speechEnd)
                subtitle.Hide();
        }
    }
}
