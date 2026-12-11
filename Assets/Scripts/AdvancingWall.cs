
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using TMPro;
using DG.Tweening;

public class AdvancingWall : MonoBehaviour
{
    public LevelGrid levelGrid;
    public Movement playerMovement;

    public Tilemap dangerWallTilemap;
    public TileBase wallTile;

    public Tilemap warningTilemap;

    public TMP_Text timerText;

    public float minInterval = GameParameters.AdvancingWallMinIntervalSeconds;
    public float maxInterval = GameParameters.AdvancingWallMaxIntervalSeconds;

    public float slideDuration = GameParameters.AdvancingWallSlideDuration;

    public Transform mainCamera;
    public float shakeDuration = GameParameters.AdvancingWallShakeDuration;
    public float shakeStrength = GameParameters.AdvancingWallShakeStrength;

    public float warningThreshold = GameParameters.AdvancingWallWarningThreshold;
    public float warningScale = GameParameters.AdvancingWallWarningScale;

    private float timeRemaining;
    private int currentWallColumn;

    private Tween wallTween;
    private Tween shakeTween;
    private Tween timerPulse;
    private Tween timerColorTween;
    private Tween warningTween;

    private Vector3 originalTimerScale;
    private Color originalTimerColor;
    private Color originalWarningColor;

    private bool warningActive;
    private bool hasFlashed;
    private bool gameStarted;

    void Start()
    {
        if (levelGrid == null ||
            playerMovement == null ||
            dangerWallTilemap == null ||
            wallTile == null ||
            warningTilemap == null ||
            timerText == null)
        {
            Debug.LogError(
                "Assign all AdvancingWall references!",
                this
            );

            enabled = false;
            return;
        }

        dangerWallTilemap.ClearAllTiles();
        warningTilemap.ClearAllTiles();

        currentWallColumn = levelGrid.MinCellX - 1;

        minInterval = Mathf.Max(0.1f, minInterval);
        maxInterval = Mathf.Max(minInterval, maxInterval);

        timeRemaining = Random.Range(
            minInterval, maxInterval
        );

        originalTimerScale = timerText.transform.localScale;
        originalTimerColor = timerText.color;

        originalWarningColor = warningTilemap.color;

        UpdateTimer();
        timerText.gameObject.SetActive(false);
    }

    void Update()
    {
        if (!gameStarted)
        {
            return;
        }

        timeRemaining -= Time.deltaTime;

        if (timeRemaining <= 1f && !hasFlashed)
        {
            hasFlashed = true;
            FlashNextColumn();
        }

        if (timeRemaining <= 0f)
        {
            AdvanceWall();

            timeRemaining = Random.Range(minInterval, maxInterval);
            
            Corgi corgi = playerMovement.corgi;
            
            if (corgi.Size >= 12)
            {
                timeRemaining = GameParameters.AdvancingWallSecondReductionSeconds;
            }
            else if (corgi.Size >= 8)
            {
                timeRemaining = GameParameters.AdvancingWallFirstReductionSeconds;
            }

            hasFlashed = false;
        }

        UpdateTimer();

        playerMovement.CheckWallCollision(
            currentWallColumn
        );
    }

    void AdvanceWall()
    {
        if (currentWallColumn >= levelGrid.MaxCellX)
        {
            return;
        }

        ClearWarning();

        if (wallTween != null && wallTween.IsActive())
        {
            wallTween.Kill(true);
        }

        currentWallColumn++;

        List<Vector3Int> newColumn =
            new List<Vector3Int>();

        // Distance between adjacent cell centers.
        float cellWidth = Vector3.Distance(
            levelGrid.grid.GetCellCenterWorld(
                new Vector3Int(currentWallColumn, 0, 0)
            ),
            levelGrid.grid.GetCellCenterWorld(
                new Vector3Int(currentWallColumn - 1, 0, 0)
            )
        );

        for (int y = levelGrid.MinCellY;
             y <= levelGrid.MaxCellY;
             y++)
        {
            Vector3Int cell = new Vector3Int(
                currentWallColumn, y, 0
            );

            dangerWallTilemap.SetTile(cell, wallTile);

            dangerWallTilemap.SetTileFlags(
                cell, TileFlags.None
            );

            newColumn.Add(cell);
        }

        SetColumnOffset(newColumn, -cellWidth);

        wallTween = DOVirtual.Float(
            -cellWidth,
            0f,
            Mathf.Max(0.01f, slideDuration),
            offset =>
            {
                SetColumnOffset(newColumn, offset);
            }
        )
        .SetEase(Ease.OutCubic)
        .OnComplete(() =>
        {
            SetColumnOffset(newColumn, 0f);
        });

        ShakeCamera();

        Debug.Log(
            "Wall advanced to column: " +
            currentWallColumn
        );

        playerMovement.CheckWallCollision(
            currentWallColumn
        );
    }

    void SetColumnOffset(
        List<Vector3Int> cells,
        float offset)
    {
        Matrix4x4 matrix = Matrix4x4.TRS(
            new Vector3(offset, 0f, 0f),
            Quaternion.identity,
            Vector3.one
        );

        foreach (Vector3Int cell in cells)
        {
            dangerWallTilemap.SetTransformMatrix(
                cell, matrix
            );
        }
    }

    void FlashNextColumn()
    {
        int nextColumn = currentWallColumn + 1;

        if (nextColumn > levelGrid.MaxCellX)
        {
            return;
        }

        ClearWarning();

        for (int y = levelGrid.MinCellY;
             y <= levelGrid.MaxCellY;
             y++)
        {
            Vector3Int cell = new Vector3Int(
                nextColumn, y, 0
            );

            warningTilemap.SetTile(cell, wallTile);
        }

        // Tint the warning column red.
        Color red = Color.red;
        red.a = 0f;
        warningTilemap.color = red;

        // Animate transparency from 0 to 0.6.
        warningTween = DOTween.To(
                () => warningTilemap.color.a,
                alpha =>
                {
                    Color color = warningTilemap.color;
                    color.a = alpha;
                    warningTilemap.color = color;
                },
                0.6f,
                0.15f
            )
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo);
    }

    void ClearWarning()
    {
        warningTween?.Kill();
        warningTween = null;

        if (warningTilemap != null)
        {
            warningTilemap.ClearAllTiles();
            warningTilemap.color = originalWarningColor;
        }
    }

    void ShakeCamera()
    {
        if (mainCamera == null)
        {
            return;
        }

        if (shakeTween != null && shakeTween.IsActive())
        {
            shakeTween.Kill(true);
        }

        Vector3 cameraPosition = mainCamera.position;

        shakeTween = mainCamera.DOShakePosition(
            shakeDuration,
            shakeStrength,
            10,
            90f,
            false,
            true
        )
        .OnComplete(() =>
        {
            mainCamera.position = cameraPosition;
        });
    }

    void UpdateTimer()
    {
        int seconds = Mathf.CeilToInt(
            Mathf.Max(0f, timeRemaining)
        );

        timerText.text = "WALL ADVANCES IN: " + seconds;

        if (timeRemaining <= warningThreshold)
        {
            StartTimerWarning();
        }
        else
        {
            StopTimerWarning();
        }
    }

    void StartTimerWarning()
    {
        if (warningActive)
        {
            return;
        }

        warningActive = true;

        timerPulse = timerText.transform
            .DOScale(
                originalTimerScale * warningScale,
                0.25f
            )
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo);

        timerColorTween = DOTween.To(
            () => timerText.color,
            color => timerText.color = color,
            Color.red,
            0.2f
        );
    }

    void StopTimerWarning()
    {
        if (!warningActive)
        {
            return;
        }

        warningActive = false;

        timerPulse?.Kill();
        timerColorTween?.Kill();

        timerText.transform.localScale =
            originalTimerScale;

        timerText.color = originalTimerColor;
    }

    public bool IsDangerCell(Vector3Int cell)
    {
        return cell.x <= currentWallColumn;
    }

    public void CheckForPlayerAfterMove()
    {
        playerMovement.CheckWallCollision(
            currentWallColumn
        );
    }

    public void BeginGame()
    {
        gameStarted = true;
        UpdateTimer();
        timerText.gameObject.SetActive(true);
    }

    void OnDisable()
    {
        wallTween?.Kill();
        shakeTween?.Kill();
        timerPulse?.Kill();
        timerColorTween?.Kill();
        warningTween?.Kill();

        if (timerText != null)
        {
            timerText.transform.localScale =
                originalTimerScale;

            timerText.color = originalTimerColor;
        }

        if (warningTilemap != null)
        {
            warningTilemap.ClearAllTiles();
            warningTilemap.color = originalWarningColor;
        }
    }
}
