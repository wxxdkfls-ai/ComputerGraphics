using System;
using System.Collections.Generic;
using UnityEngine;

namespace MuseumOfLies.Common
{
    /// <summary>
    /// One M.O.L. dialogue (마스터 §46). Lines are split sentence by sentence; each line can carry a voice clip.
    /// Edit text in the asset or in Common/Dialogue/mol_dialogue.json → Museum ▸ Build Narrative Kit.
    /// </summary>
    [CreateAssetMenu(menuName = "Museum/Dialogue")]
    public class DialogueData : ScriptableObject
    {
        public enum VoiceProfile { Legacy, Guidance, Normal, Record, Story, Internal, Safety }

        public enum Kind { Main, ExhibitionIntro, Instruction, Tutorial, Reaction, Completion, Safety, Final }

        [Serializable] public class Line { [TextArea] public string text; public AudioClip clip; [Tooltip("이 줄이 끝난 뒤의 의도적인 정적(초). JSON에서는 줄 끝에 [2]처럼 적는다.")] public float pauseAfter; public bool skipPlayback; }

        public VoiceProfile voiceProfile;
        public bool HasPlayableLines => lines.Exists(line => !line.skipPlayback);

        public string dialogueId;
        public string speaker = "M.O.L.";
        public Kind kind = Kind.Main;
        [Tooltip("Higher interrupts lower. Safety 4 > Main/Final 3 > Intro/Instruction/Completion 2 > Tutorial 1 > Reaction 0")]
        public int priority = 2;
        [Tooltip("0 = unlimited (per session)")]
        public int maxPlayCount = 0;
        public float cooldown = 0f;
        public bool canSkip = true;
        public string requiredExhibitionId;
        public int requiredCompletedCount = -1;
        public List<Line> lines = new List<Line>();
    }
}
