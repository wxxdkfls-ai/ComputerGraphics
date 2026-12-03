using System.Collections.Generic;
using UnityEngine;

namespace MuseumOfLies.Common
{
    [CreateAssetMenu(menuName = "Museum/Dialogue Library")]
    public class DialogueLibrary : ScriptableObject
    {
        public List<DialogueData> dialogues = new List<DialogueData>();
        Dictionary<string, DialogueData> _map;

        public DialogueData Find(string id)
        {
            if (_map == null || _map.Count != dialogues.Count)
            {
                _map = new Dictionary<string, DialogueData>();
                foreach (var d in dialogues) if (d && !string.IsNullOrEmpty(d.dialogueId)) _map[d.dialogueId] = d;
            }
            return _map.TryGetValue(id, out var r) ? r : null;
        }
    }
}
