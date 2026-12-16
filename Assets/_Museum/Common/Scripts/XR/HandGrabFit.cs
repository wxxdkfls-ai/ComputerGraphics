using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace MuseumOfLies.Common
{
    /// <summary>손바닥(공통 손 모델의 피벗 = 추적 컨트롤러)과 물체 콜라이더의 겹침 계산 — MuseumGrabInteractable · WeightCube가 함께 쓴다.</summary>
    public static class HandGrabFit
    {
        /// <summary>손바닥 반두께 + 여유 (m). 공통 손 모델 손바닥 반두께 0.016 m</summary>
        public const float PalmRadius = 0.022f;

        /// <summary>손바닥 중심 = 추적 컨트롤러 위치 (공통 손 모델의 피벗).</summary>
        public static Vector3 Palm(IXRInteractor interactor)
        {
            for (var t = interactor.transform; t; t = t.parent)
                if (t.name == "Left Controller" || t.name == "Right Controller") return t.position;
            return interactor.transform.position;
        }

        /// <summary>
        /// 손바닥 구(palm, radius)와 콜라이더가 겹치지 않으려면 물체를 얼마나(월드) 옮겨야 하는지. 겹치지 않으면 0.
        /// BoxCollider · SphereCollider를 정확히, 그 외는 bounds로 근사한다.
        /// </summary>
        public static Vector3 Separation(System.Collections.Generic.IList<Collider> colliders, Vector3 palm, float radius)
        {
            Vector3 best = Vector3.zero;
            if (colliders == null) return best;
            foreach (var c in colliders)
            {
                if (!c || c.isTrigger) continue;
                var v = Separation(c, palm, radius);
                if (v.sqrMagnitude > best.sqrMagnitude) best = v;
            }
            return best;
        }

        public static Vector3 Separation(Collider c, Vector3 palm, float radius)
        {
            if (c is BoxCollider b)
            {
                var t = b.transform; var s = t.lossyScale;
                var sa = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
                var p = Vector3.Scale(t.InverseTransformPoint(palm) - b.center, sa);          // 상자 축 기준, 미터
                var h = Vector3.Scale(b.size * 0.5f, sa);
                bool inside = Mathf.Abs(p.x) < h.x && Mathf.Abs(p.y) < h.y && Mathf.Abs(p.z) < h.z;
                Vector3 dirLocal; float move;
                if (inside)
                {
                    var pen = new Vector3(h.x - Mathf.Abs(p.x), h.y - Mathf.Abs(p.y), h.z - Mathf.Abs(p.z));
                    int a = pen.x < pen.y ? (pen.x < pen.z ? 0 : 2) : (pen.y < pen.z ? 1 : 2);
                    dirLocal = Vector3.zero; dirLocal[a] = p[a] >= 0f ? 1f : -1f;
                    move = pen[a] + radius;
                }
                else
                {
                    var q = new Vector3(Mathf.Clamp(p.x, -h.x, h.x), Mathf.Clamp(p.y, -h.y, h.y), Mathf.Clamp(p.z, -h.z, h.z));
                    var d = p - q; float dist = d.magnitude;
                    if (dist >= radius || dist < 1e-6f) return Vector3.zero;
                    dirLocal = d / dist; move = radius - dist;
                }
                var dirWorld = (t.rotation * dirLocal).normalized;   // 손바닥이 나가야 할 방향
                return -dirWorld * move;                              // 물체는 반대로
            }
            if (c is SphereCollider sp)
            {
                var t = sp.transform; var s = t.lossyScale;
                float r = sp.radius * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
                var center = t.TransformPoint(sp.center);
                var d = palm - center; float dist = d.magnitude;
                float need = r + radius;
                if (dist >= need) return Vector3.zero;
                var dir = dist > 1e-5f ? d / dist : Vector3.up;
                return -dir * (need - dist);
            }
            var bb = c.bounds;
            var cp = bb.ClosestPoint(palm);
            if (cp == palm)
            {
                var dd = palm - bb.center; var ext = bb.extents;
                var pen = new Vector3(ext.x - Mathf.Abs(dd.x), ext.y - Mathf.Abs(dd.y), ext.z - Mathf.Abs(dd.z));
                int a = pen.x < pen.y ? (pen.x < pen.z ? 0 : 2) : (pen.y < pen.z ? 1 : 2);
                var dir = Vector3.zero; dir[a] = dd[a] >= 0f ? 1f : -1f;
                return -dir * (pen[a] + radius);
            }
            var o = palm - cp; float od = o.magnitude;
            return od >= radius ? Vector3.zero : -(o / od) * (radius - od);
        }
    }
}
