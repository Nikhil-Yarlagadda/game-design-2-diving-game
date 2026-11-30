using System.Collections;
using UnityEngine;

public class FadeIn : MonoBehaviour
{
    public float duration = 1f;

    IEnumerator Start()
    {
        var group = GetComponent<CanvasGroup>();
        group.alpha = 1f;
        group.blocksRaycasts = true;   // stop clicks while it's still dark

        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(1f, 0f, t / duration);
            yield return null;
        }

        group.alpha = 0f;
        group.blocksRaycasts = false;   // let clicks through afterward
    }
}