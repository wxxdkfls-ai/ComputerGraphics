using System.Collections;
using MuseumOfLies.Common;
using UnityEngine;

namespace MuseumOfLies.TruthRoom
{
    public partial class TruthRoomController
    {
        public bool AtMark(Vector3 position)
        {
            Vector3 local = marker.InverseTransformPoint(position);
            return Mathf.Abs(local.x) <= .42f && Mathf.Abs(local.z) <= .4f && local.y > .35f && local.y < 2.6f;
        }

        IEnumerator Start()
        {
            if (!MuseumSession.FinalUnlocked && !Debug.isDebugBuild)
            {
                SceneTransition.Load("CentralHall");
                yield break;
            }
            if (MuseumSession.Record("Registration.exhibit") == "complete")
            {
                ShowTitle();
                yield break;
            }
            DialogueManager.Play("case_enter");
            while (!rig.head || !AtMark(rig.head.position) || Time.timeScale == 0) yield return null;
            // One coroutine per visit. Only virtual locomotion is suspended.
            rig.SetLocomotionActive(false);
            var subtitles = DialogueManager.Instance.subtitle;
            if (subtitles)
            {
                subtitles.distance = .55f;
                subtitles.drop = .21f;
                subtitles.transform.localScale *= .4f;
            }
            DialogueManager.StopAll();
            float start = Time.time;
            sound.PlayOneShot(ProceduralSfx.Ding());
            monitor.text = "APPLICANT   A-0123\n<size=43>FINAL REGISTRATION IN PROGRESS</size>";
            DialogueManager.Play("case_position");
            yield return new WaitForSeconds(2.3f);
            sound.PlayOneShot(ProceduralSfx.DoorWhoosh(2.3f));
            for (float t = 0; t < 2.4f; t += Time.deltaTime)
            {
                SetClosure(Mathf.SmoothStep(0,1,t/2.4f));
                yield return null;
            }
            SetClosure(1);
            sound.PlayOneShot(ProceduralSfx.Knock());
            while (DialogueManager.Instance && DialogueManager.Instance.IsPlaying) yield return null;
            DialogueManager.Play("case_lock");
            yield return new WaitForSeconds(1);
            monitor.text = "APPLICANT\n↓\n<size=100>EXHIBIT</size>";
            yield return new WaitForSeconds(1.7f);
            monitor.text = "<size=110>A-0123</size>\nHUMAN REPLICA\n인간 모사 개체\n<size=43>REGISTRATION COMPLETE    전시 등록 완료</size>";
            spotlight.intensity = 4;
            yield return new WaitForSeconds(3.2f);
            SceneTransition.FadeToBlack(.45f);
            yield return new WaitForSeconds(.5f);
            room.SetActive(false);
            Present(screen);
            SceneTransition.FadeFromBlack(.45f);
            yield return new WaitForSeconds(4);
            bool finished = false;
            if (DialogueManager.Play("case_end", () => finished = true))
                while (!finished) yield return null;
            SceneTransition.FadeToBlack(.55f);
            yield return new WaitForSeconds(.6f);
            ShowTitle();
            SceneTransition.FadeFromBlack(.45f);
            MuseumSession.SetRecord("Registration.exhibit", "complete");
            MuseumSession.SetRecord("Registration.ending_seconds", Time.time - start);
            MuseumSession.FinishMuseum();
        }

        public void SetClosure(float amount)
        {
            left.localPosition = new Vector3(-1.53f + amount, 1.32f, -1.1f);
            right.localPosition = new Vector3(1.53f - amount, 1.32f, -1.1f);
            spotlight.intensity = Mathf.Lerp(.6f, 2.8f, amount);
            if (ambient) ambient.intensity = Mathf.Lerp(.38f, .08f, amount);
            if (amount >= 1) exterior.SetActive(false);
        }

        void Present(GameObject panel)
        {
            var head = rig.head;
            var forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < .01f) forward = Vector3.forward;
            panel.transform.SetPositionAndRotation(head.position + forward * 1.85f, Quaternion.LookRotation(forward));
            panel.SetActive(true);
            var camera = head.GetComponentInChildren<Camera>();
            if (camera) { camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black; }
        }

        void ShowTitle()
        {
            rig.SetLocomotionActive(false);
            room.SetActive(false);
            screen.SetActive(false);
            Present(title);
        }

        public void NewVisit()
        {
            MuseumSession.Begin();
            SceneTransition.Load("Entrance");
        }
    }
}
