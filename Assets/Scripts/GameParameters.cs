using UnityEngine;

public static class GameParameters
{
    public const int StartingCorgiLength = 3;
    public const float CorgiMoveDuration = 0.12f;
    public const float CorgiGravityDuration = 0.1f;
    public const float MinimumAnimationDuration = 0.01f;
    public const float ZeroRotationDegrees = 0f;
    public const float QuarterTurnDegrees = 90f;
    public const float HalfTurnDegrees = 180f;
    public const float NegativeQuarterTurnDegrees = -90f;
    public const float StraightBodyAngleOffsetDegrees = 90f;
    public static float cameraSmoothTime = .2f;

    public static readonly Vector2 MapBottomLeft = new Vector2(-15, -12);
    public static readonly Vector2 MapTopRight = new Vector2(70, 25);
    public static readonly Vector3Int StartingBodyDirection = Vector3Int.left;
    public static readonly Vector3Int GravityDirection = Vector3Int.down;
    
    public const float AdvancingWallMinIntervalSeconds = 4f;
    public const float AdvancingWallMaxIntervalSeconds = 7f;
    public const float AdvancingWallFirstReductionSeconds = 4f;
    public const float AdvancingWallSecondReductionSeconds = 3f;
    public const float AdvancingWallSlideDuration = 0.3f;
    public const float AdvancingWallShakeDuration = 0.2f;
    public const float AdvancingWallShakeStrength = 0.08f;
    public const float AdvancingWallWarningThreshold = 2f;
    public const float AdvancingWallWarningScale = 1.15f;

    public const float CloudDriftDistance = 0.3f;
    public const float CloudDriftDuration = 5f;
    
    public const float MovementUndoDuration = 0.15f;
    public const float MovementLandingDuration = 0.22f;
}
