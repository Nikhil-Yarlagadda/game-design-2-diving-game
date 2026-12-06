using System.Collections;
using UnityEngine;

public class FadeOut : MonoBehaviour
{
    public float duration = 1f;
    public float holdTime = 3f;

    IEnumerator Start()
    {
        var group = GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = true;

        yield return new WaitForSecondsRealtime(holdTime);

        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(0f, 1f, t / duration);
            yield return null;
        }

        group.alpha = 1f;
    }
}