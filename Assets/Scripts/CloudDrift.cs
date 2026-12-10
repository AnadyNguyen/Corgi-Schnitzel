using UnityEngine;
using DG.Tweening;

public class CloudDrift : MonoBehaviour
{
    public float driftDistance = GameParameters.CloudDriftDistance;
    public float driftDuration = GameParameters.CloudDriftDuration;

    private Vector3 startPosition;
    private Tween driftTween;

    void Start()
    {
        startPosition = transform.localPosition;

        driftTween = transform.DOLocalMoveX(
                startPosition.x + driftDistance,
                driftDuration
            )
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo);
    }

    void OnDisable()
    {
        driftTween?.Kill();

        transform.localPosition = startPosition;
    }
}