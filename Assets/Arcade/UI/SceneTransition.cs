using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Arcade.UI
{
    public sealed class SceneTransition : MonoBehaviour
    {
        public static void Load(string path)
        {
            if (FindAnyObjectByType<SceneTransition>()) return;
            if (!Application.CanStreamedLevelBeLoaded(path))
            {
                Debug.LogError("Scene missing from Build Profiles: " + path);
                return;
            }
            var overlay = new GameObject("Scene transition", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasGroup), typeof(GraphicRaycaster), typeof(SceneTransition));
            DontDestroyOnLoad(overlay);
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var shade = new GameObject("Shade", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            shade.color = new Color32(16, 20, 38, 255);
            shade.rectTransform.SetParent(overlay.transform, false);
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.one;
            shade.rectTransform.sizeDelta = Vector2.zero;
            var runner = overlay.GetComponent<SceneTransition>();
            runner.StartCoroutine(runner.Switch(path));
        }

        IEnumerator Switch(string path)
        {
            var group = GetComponent<CanvasGroup>();
            group.alpha = 0;
            while (group.alpha < 1)
            {
                group.alpha = Mathf.MoveTowards(group.alpha, 1, Time.unscaledDeltaTime * 5);
                yield return null;
            }
            yield return SceneManager.LoadSceneAsync(path);
            yield return null;
            while (group.alpha > 0)
            {
                group.alpha = Mathf.MoveTowards(group.alpha, 0, Time.unscaledDeltaTime * 4);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
