using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MuseumOfLies.Common
{
    /// <summary>
    /// Scene change with a short fade (≈0.4 s) on a black quad in front of the eyes.
    /// No camera movement — the view only darkens and comes back (comfort guideline).
    /// </summary>
    public class SceneTransition : MonoBehaviour
    {
        public float fadeSeconds = 0.4f;
        static SceneTransition _instance;
        Material _mat;
        Transform _quad;
        float _alpha;
        bool loading;

        public static bool CanLoad(string scene) => Application.CanStreamedLevelBeLoaded(scene);

        public static void Load(string scene)
        {
            if (!CanLoad(scene)) { Debug.LogWarning("Scene not available: " + scene); return; }
            if (_instance != null && _instance.loading) return;
            if (_instance == null)
            {
                var go = new GameObject("[SceneTransition]");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<SceneTransition>();
            }
            _instance.loading = true;
            _instance.StartCoroutine(_instance.Run(scene));
        }

        /// <summary>PROLOGUE 각성: 검은 화면에서 천천히 밝아진다 (카메라 이동 없음, 점멸 없음).</summary>
        public static void FadeFromBlack(float seconds)
        {
            if (_instance == null)
            {
                var go = new GameObject("[SceneTransition]");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<SceneTransition>();
            }
            _instance.StartCoroutine(_instance.Wake(seconds));
        }

        /// <summary>장면 안에서 화면만 천천히 어두워진다 (예: 조작 확인 → 본 콘텐츠 시작). 다음 FadeFromBlack으로 밝아진다.</summary>
        public static void FadeToBlack(float seconds)
        {
            if (_instance == null)
            {
                var go = new GameObject("[SceneTransition]");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<SceneTransition>();
            }
            _instance.StartCoroutine(_instance.Dim(seconds));
        }

        IEnumerator Dim(float seconds)
        {
            float from = _alpha;
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                SetAlpha(Mathf.Lerp(from, 1f, Mathf.SmoothStep(0f, 1f, t / seconds)));
                yield return null;
            }
            SetAlpha(1f);
        }

        IEnumerator Wake(float seconds)
        {
            SetAlpha(1f);
            yield return null;                       // camera ready
            SetAlpha(1f);
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                SetAlpha(1f - Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            SetAlpha(0f);
        }

        IEnumerator Run(string scene)
        {
            yield return Fade(0f, 1f);
            var op = SceneManager.LoadSceneAsync(scene);
            while (!op.isDone) yield return null;
            yield return null; // let the new rig/camera initialise
            yield return Fade(1f, 0f);
            loading = false;
        }

        IEnumerator Fade(float from, float to)
        {
            for (float t = 0; t < fadeSeconds; t += Time.unscaledDeltaTime)
            {
                SetAlpha(Mathf.Lerp(from, to, t / fadeSeconds));
                yield return null;
            }
            SetAlpha(to);
        }

        void SetAlpha(float a)
        {
            _alpha = a;
            EnsureQuad();
            if (_quad == null) return;
            _quad.gameObject.SetActive(a > 0.001f);
            _mat.SetColor("_BaseColor", new Color(0, 0, 0, a));
        }

        void EnsureQuad()
        {
            var cam = Camera.main;
            if (cam == null) return;
            if (_quad != null && _quad.parent == cam.transform) return;
            if (_mat == null)
            {
                _mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                _mat.SetFloat("_Surface", 1f);            // transparent
                _mat.SetFloat("_Blend", 0f);
                _mat.SetFloat("_ZWrite", 0f);
                _mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                _mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                _mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                _mat.renderQueue = 4000;
                _mat.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
            }
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.name = "FadeQuad";
            q.GetComponent<Renderer>().sharedMaterial = _mat;
            q.transform.SetParent(cam.transform, false);
            q.transform.localPosition = new Vector3(0, 0, Mathf.Max(cam.nearClipPlane * 1.5f, 0.06f));
            q.transform.localScale = Vector3.one * 2f;
            _quad = q.transform;
        }
    }
}
