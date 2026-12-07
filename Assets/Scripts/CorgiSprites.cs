using System.Collections.Generic;
using UnityEngine;

public class CorgiSprites : MonoBehaviour
{
    public SpriteRenderer straightBodyPrefab;
    public Sprite cornerSprite;
    public Sprite cornerAltSprite;

    public void RefreshSprites(Transform head, Vector3Int headCell, IReadOnlyList<Vector3Int> bodyCells, IReadOnlyList<Transform> body)
    {
        Vector3Int bellySide = Vector3Int.RoundToInt(head.rotation * Vector3.down);

        Vector3Int frontCell = headCell;

        for (int i = 0; i < body.Count; i++)
        {
            Transform segment = body[i];
            Vector3Int currentCell = bodyCells[i];
            Vector3Int towardHead = frontCell - currentCell;
            frontCell = currentCell;

            SpriteRenderer spriteRenderer = segment.GetComponent<SpriteRenderer>();

            if (i == body.Count - 1)
            {
                if (spriteRenderer != null)
                {
                    RotateSegment(segment, towardHead);

                    Vector3Int tailBellySide = Vector3Int.RoundToInt(
                        segment.rotation * Vector3.down
                    );

                    spriteRenderer.flipY = tailBellySide == -bellySide;
                }

                break;
            }

            Vector3Int towardTail = bodyCells[i + 1] - currentCell;
            Vector3Int bend = towardHead + towardTail;

            if (bend.x != 0 && bend.y != 0)
            {
                Sprite corner = cornerAltSprite;

                if (bellySide == towardTail)
                {
                    corner = cornerSprite;
                    bellySide = towardHead;
                }
                else
                {
                    bellySide = -towardHead;
                }

                if (spriteRenderer != null)
                {
                    spriteRenderer.sprite = corner;
                    spriteRenderer.flipX = false;
                    spriteRenderer.flipY = false;
                    segment.rotation = Quaternion.Euler(0f, 0f, GetCornerAngle(bend));
                }

                continue;
            }

            if (spriteRenderer != null)
            {
                float angle = Mathf.Atan2(bellySide.y, bellySide.x) * Mathf.Rad2Deg
                    + GameParameters.StraightBodyAngleOffsetDegrees;

                spriteRenderer.sprite = straightBodyPrefab.sprite;
                spriteRenderer.flipX = false;
                spriteRenderer.flipY = false;
                segment.rotation = Quaternion.Euler(0f, 0f, angle);
            }
        }
    }

    private float GetCornerAngle(Vector3Int bend)
    {
        // Rotate the corner piece depending on how the angle should be
        // Connects a piece to the right and down
        if (bend.x > 0 && bend.y < 0)
        {
            return GameParameters.QuarterTurnDegrees;
        }

        // Connects a piece to the right and up
        if (bend.x > 0 && bend.y > 0)
        {
            return GameParameters.HalfTurnDegrees;
        }

        // Connects a piece to the left and up
        if (bend.x < 0 && bend.y > 0)
        {
            return GameParameters.NegativeQuarterTurnDegrees;
        }

        // Connects a piece to the left and down
        return GameParameters.ZeroRotationDegrees;
    }

    public void RotateSegment(Transform segment, Vector3Int direction)
    {
        SpriteRenderer spriteRenderer = segment.GetComponent<SpriteRenderer>();

        // Early return
        if (spriteRenderer == null || direction == Vector3Int.zero)
        {
            return;
        }

        // 0 degrees is the default, with the head facing the right
        float angle = GameParameters.ZeroRotationDegrees;
        
        if (direction.y > 0)
        {
            angle = GameParameters.QuarterTurnDegrees; // Turns right to up
        }
        else if (direction.y < 0)
        {
            angle = GameParameters.NegativeQuarterTurnDegrees; // Turns right to down
        }
        
        spriteRenderer.flipX = direction.x < 0;
        spriteRenderer.flipY = false;
        segment.rotation = Quaternion.Euler(0f, 0f, angle);
    }
}
