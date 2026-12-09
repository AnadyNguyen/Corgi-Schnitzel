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

    public static readonly Vector2 MapBottomLeft = new Vector2(-10, -5);
    public static readonly Vector2 MapTopRight = new Vector2(9, 4);
    public static readonly Vector3Int StartingBodyDirection = Vector3Int.left;
    public static readonly Vector3Int GravityDirection = Vector3Int.down;
}
