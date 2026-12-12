using UnityEngine;
using MuseumOfLies.DoNothing;

namespace MuseumOfLies.Common
{
    /// <summary>Shared narrative/module adapter; the hall keeps ownership of its minigame.</summary>
    public class ExhibitionFlow : MonoBehaviour
    {
        public string exhibitionId;
        public RecordModuleIssuer issuer;
        bool issued;
        AudioSource confirmation;
        AudioClip chime;
        void Start()
        {
            confirmation = gameObject.AddComponent<AudioSource>();
            confirmation.playOnAwake = false;
            chime = ProceduralSfx.Ding();
            MuseumSession.EnsureStarted();
            if (MuseumSession.CurrentHall != exhibitionId) MuseumSession.EnterExhibition(exhibitionId);
            DialogueManager.Play(exhibitionId.ToLowerInvariant() + "_intro");
        }
        void Update()
        {
            if (exhibitionId != "DoNothing" || !XRRig.Instance) return;
            var g = GetComponent<DoNothingGame>();
            var o = GetComponent<ObservationGame>();
            bool challenge = (g && (g.CurrentState == DoNothingGame.State.Ready || g.CurrentState == DoNothingGame.State.Running || g.CurrentState == DoNothingGame.State.ResetFeedback || g.CurrentState == DoNothingGame.State.RetryReady))
                          || (o && o.LocksLocomotion);
            XRRig.Instance.SetLocomotionActive(!challenge);
        }
        public static void Issue(string id, bool succeeded)
        {
            if (!succeeded && (id == "Weight" || id == "Ability"))
            {
                MuseumSession.SetRecord(id + ".interruption", "safety_exit");
                MuseumSession.Export();
                DialogueManager.StopAll();
                DialogueManager.Play(id.ToLowerInvariant() + "_exit");
                return;
            }
            var flows = FindObjectsByType<ExhibitionFlow>(FindObjectsSortMode.None);
            foreach (var f in flows) if (f.exhibitionId == id) { f.IssueInternal(succeeded); return; }
            MuseumSession.CompleteExhibition(id, succeeded);
        }
        void IssueInternal(bool succeeded)
        {
            if (issued) return;
            issued = true;
            if (issuer) issuer.Issue(exhibitionId, succeeded);
            else MuseumSession.CompleteExhibition(exhibitionId, succeeded);
            DialogueManager.StopAll();
            if (!issuer || !issuer.source || !issuer.issueClip)
                confirmation.PlayOneShot(chime, .65f);
            DialogueManager.Play(exhibitionId.ToLowerInvariant() + "_complete");
        }
    }
}
