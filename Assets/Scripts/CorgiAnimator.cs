using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CorgiAnimator
{
    public IEnumerator AnimateMovement(
        Transform head,
        IReadOnlyList<Transform> body,
        Vector3 headStart,
        Vector3 headEnd,
        Vector3[] starts,
        Vector3[] ends,
        float duration)
    {
        duration = Mathf.Max(GameParameters.MinimumAnimationDuration, duration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            t = Mathf.SmoothStep(0f, 1f, t);

            head.position = Vector3.Lerp(headStart, headEnd, t);

            for (int i = 0; i < body.Count; i++)
            {
                body[i].position = Vector3.Lerp(starts[i], ends[i], t);
            }

            yield return null;
        }

        head.position = headEnd;

        for (int i = 0; i < body.Count; i++)
        {
            body[i].position = ends[i];
        }
    }
}
