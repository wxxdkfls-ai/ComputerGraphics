using UnityEngine;

namespace MuseumOfLies.Common
{
    /// <summary>
    /// 각 전시실의 기록 발급 지점. Issue() → 모듈이 나타나고(잡을 수 있음) 전시실 관람 완료가 MuseumSession에 저장된다.
    /// 완료 처리는 모듈을 잡든 안 잡든 즉시 일어난다 (분실해도 진행 가능).
    /// </summary>
    public class RecordModuleIssuer : MonoBehaviour
    {
        public RecordModule prefab;
        public Transform spawnPoint;
        public AudioSource source;
        public AudioClip issueClip;
        public RecordModule Issued { get; private set; }

        public RecordModule Issue(string exhibitionId, bool taskSucceeded)
        {
            var info = MuseumExhibitions.Get(exhibitionId);
            MuseumSession.CompleteExhibition(exhibitionId, taskSucceeded);
            if (info == null || prefab == null) return null;
            if (Issued) Destroy(Issued.gameObject);
            var p = spawnPoint ? spawnPoint : transform;
            Issued = Instantiate(prefab, p.position, p.rotation);
            Issued.Setup(info, $"{info.code.Replace(" ", "")}-{MuseumSession.VisitorId ?? "LOCAL"}", false);
            if (source && issueClip) source.PlayOneShot(issueClip);
            return Issued;
        }
    }
}
