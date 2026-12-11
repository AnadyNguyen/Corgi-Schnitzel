
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.SceneManagement;
using DG.Tweening;

public class Movement : MonoBehaviour
{
    public LevelGrid levelGrid;
    public CorgiSprites corgiSprites;
    public Corgi corgi;
    public Doghouse doghouse;

    public Transform bodyPrefab;
    public Transform startingBody;
    public Transform tail;

    public Tilemap dangerWall;

    public float undoDuration = GameParameters.MovementUndoDuration;
    public float landingDuration = GameParameters.MovementLandingDuration;

    private readonly KeyboardInput keyboardInput =
        new KeyboardInput();

    private readonly CorgiAnimator corgiAnimator =
        new CorgiAnimator();
    
    private bool isMoving;
    private bool inputEnabled;

    private class MoveSnapshot
    {
        public Corgi.UndoState corgiState;
        public Treat[] treats;
        public bool[] treatActive;
    }

    private readonly Stack<MoveSnapshot> undoHistory =
        new Stack<MoveSnapshot>();

    void Start()
    {
        if (levelGrid == null ||
            levelGrid.grid == null ||
            levelGrid.solidGround == null)
        {
            Debug.LogError(
                "Assign Level Grid, Grid, and Solid Ground!",
                this
            );

            enabled = false;
            return;
        }

        corgi = new Corgi(
            transform,
            bodyPrefab,
            startingBody,
            tail,
            levelGrid
        );

        RefreshCorgiSprites();

        StartCoroutine(InitialGravity());
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            SceneManager.LoadScene(
                SceneManager.GetActiveScene().buildIndex
            );
            return;
        }

        if (!inputEnabled ||
            isMoving ||
            corgi == null ||
            corgi.IsDead)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Z))
        {
            StartCoroutine(UndoRoutine());
            return;
        }

        Vector3Int direction =
            keyboardInput.ReadDirection();

        if (direction != Vector3Int.zero)
        {
            TryMove(direction);
        }
    }

    void TryMove(Vector3Int direction)
    {
        Vector3Int nextCell =
            corgi.HeadCell + direction;

        if (!levelGrid.InsideMap(nextCell) ||
            levelGrid.solidGround.HasTile(nextCell))
        {
            return;
        }

        if (IsDangerCell(nextCell))
        {
            corgi.Die();
            return;
        }

        Treat collectedTreat =
            levelGrid.FindTreat(nextCell);

        bool willGrow =
            corgi.WillGrow(collectedTreat);

        if (corgi.Occupies(nextCell, willGrow))
        {
            return;
        }

        SaveUndoState();

        StartCoroutine(
            MoveRoutine(
                direction,
                collectedTreat,
                willGrow
            )
        );
    }

    IEnumerator MoveRoutine(
        Vector3Int direction,
        Treat collectedTreat,
        bool willGrow)
    {
        isMoving = true;

        bool keepLastSegmentStill =
            willGrow && corgi.Body.Count > 0;

        Vector3Int lastCellBeforeMove =
            corgi.PrepareMove(willGrow, levelGrid);

        Vector3[] starts =
            new Vector3[corgi.Body.Count];

        Vector3[] ends =
            new Vector3[corgi.Body.Count];

        Vector3 previous = transform.position;

        for (int i = 0; i < corgi.Body.Count; i++)
        {
            starts[i] = corgi.Body[i].position;
            ends[i] = previous;
            previous = starts[i];
        }

        if (keepLastSegmentStill)
        {
            int lastIndex = corgi.Body.Count - 1;
            ends[lastIndex] = starts[lastIndex];
        }

        Vector3 headStart = transform.position;

        Vector3Int nextCell =
            corgi.HeadCell + direction;

        Vector3 headEnd = levelGrid.GetWorld(nextCell);

        if (corgiSprites != null)
        {
            corgiSprites.RotateSegment(
                transform, direction
            );
        }

        yield return corgiAnimator.AnimateMovement(
            transform,
            corgi.Body,
            headStart,
            headEnd,
            starts,
            ends,
            GameParameters.CorgiMoveDuration
        );
        
        corgi.FinishMove(
            nextCell,
            keepLastSegmentStill,
            lastCellBeforeMove
        );

        RefreshCorgiSprites();

        if (willGrow)
        {
            if (collectedTreat != null)
            {
                collectedTreat.Collect();
            }
            else
            {
                corgi.UsePendingGrowth();
            }
        }
        
        if (doghouse.TryWin(corgi.HeadCell, levelGrid)) 
        {
            SetInputEnabled(false);
            isMoving = false;
            yield break;
        }

        CheckCurrentDangerWall();

        if (corgi.IsDead)
        {
            yield break;
        }

        yield return ApplyGravity();

        if (!corgi.IsDead)
        {
            isMoving = false;
        }
    }

    IEnumerator InitialGravity()
    {
        isMoving = true;

        yield return ApplyGravity();

        if (!corgi.IsDead)
        {
            isMoving = false;
        }
    }

    IEnumerator ApplyGravity()
    {
        bool fell = false;

        while (!HasSupport() && !corgi.IsDead)
        {
            if (corgi.BelowMap(levelGrid.MinCellY))
            {
                corgi.Die();
                yield break;
            }

            Vector3 headStart = transform.position;

            Vector3Int nextHead =
                corgi.HeadCell +
                GameParameters.GravityDirection;

            Vector3 headEnd =
                levelGrid.GetWorld(nextHead);

            Vector3[] starts =
                new Vector3[corgi.Body.Count];

            Vector3[] ends =
                new Vector3[corgi.Body.Count];

            for (int i = 0; i < corgi.Body.Count; i++)
            {
                starts[i] = corgi.Body[i].position;

                ends[i] = levelGrid.GetWorld(
                    corgi.BodyCells[i] +
                    GameParameters.GravityDirection
                );
            }

            yield return corgiAnimator.AnimateMovement(
                transform,
                corgi.Body,
                headStart,
                headEnd,
                starts,
                ends,
                GameParameters.CorgiGravityDuration
            );

            corgi.FallOneCell();
            fell = true;

            RefreshCorgiSprites();

            Treat collectedTreat =
                levelGrid.FindTreat(corgi.HeadCell);

            if (collectedTreat != null &&
                bodyPrefab != null)
            {
                corgi.QueueGrowth();
                collectedTreat.Collect();
            }

            CheckCurrentDangerWall();

            if (corgi.IsDead)
            {
                yield break;
            }
        }

        if (!corgi.IsDead &&
            corgi.BelowMap(levelGrid.MinCellY))
        {
            corgi.Die();
            yield break;
        }

        if (fell && !corgi.IsDead && HasSupport())
        {
            PlayLandingBounce();
        }
    }

    bool HasSupport()
    {
        if (levelGrid.IsSupportingCell(
            corgi.HeadCell +
            GameParameters.GravityDirection))
        {
            return true;
        }

        foreach (Vector3Int cell in corgi.BodyCells)
        {
            if (levelGrid.IsSupportingCell(
                cell + GameParameters.GravityDirection))
            {
                return true;
            }
        }

        return false;
    }

    bool HasSolidGroundSupport()
    {
        if (levelGrid.solidGround.HasTile(
            corgi.HeadCell +
            GameParameters.GravityDirection))
        {
            return true;
        }

        foreach (Vector3Int cell in corgi.BodyCells)
        {
            if (levelGrid.solidGround.HasTile(
                cell + GameParameters.GravityDirection))
            {
                return true;
            }
        }

        return false;
    }

    void SaveUndoState()
    {
        MoveSnapshot snapshot = new MoveSnapshot();

        snapshot.corgiState = corgi.CaptureState();

        snapshot.treats = FindObjectsByType<Treat>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        snapshot.treatActive =
            new bool[snapshot.treats.Length];

        for (int i = 0; i < snapshot.treats.Length; i++)
        {
            snapshot.treatActive[i] =
                snapshot.treats[i].gameObject.activeSelf;
        }

        undoHistory.Push(snapshot);
    }

    IEnumerator UndoRoutine()
    {
        if (undoHistory.Count == 0 ||
            !HasSolidGroundSupport())
        {
            yield break;
        }

        isMoving = true;

        Vector3 oldHeadPosition = transform.position;

        Dictionary<Transform, Vector3> oldPositions =
            new Dictionary<Transform, Vector3>();

        foreach (Transform segment in corgi.Body)
        {
            if (segment != null)
            {
                segment.DOKill(true);
                oldPositions[segment] = segment.position;
            }
        }

        transform.DOKill(true);

        MoveSnapshot snapshot = undoHistory.Pop();

        corgi.RestoreState(
            snapshot.corgiState,
            levelGrid
        );

        for (int i = 0; i < snapshot.treats.Length; i++)
        {
            if (snapshot.treats[i] != null)
            {
                snapshot.treats[i].gameObject.SetActive(
                    snapshot.treatActive[i]
                );
            }
        }

        CheckCurrentDangerWall();

        if (corgi.IsDead)
        {
            yield break;
        }

        Vector3 newHeadPosition = transform.position;

        transform.position = oldHeadPosition;

        Sequence sequence = DOTween.Sequence();

        sequence.Join(
            transform.DOMove(
                newHeadPosition,
                undoDuration
            ).SetEase(Ease.InOutSine)
        );

        foreach (Transform segment in corgi.Body)
        {
            if (segment == null)
            {
                continue;
            }

            Vector3 target = segment.position;

            if (oldPositions.TryGetValue(
                segment,
                out Vector3 oldPosition))
            {
                segment.position = oldPosition;

                sequence.Join(
                    segment.DOMove(
                        target,
                        undoDuration
                    ).SetEase(Ease.InOutSine)
                );
            }
        }

        yield return sequence.WaitForCompletion();

        RefreshCorgiSprites();

        CheckCurrentDangerWall();

        if (!corgi.IsDead)
        {
            isMoving = false;
        }
    }

    void PlayLandingBounce()
    {
        List<Transform> segments =
            new List<Transform>();

        segments.Add(transform);

        foreach (Transform segment in corgi.Body)
        {
            segments.Add(segment);
        }

        foreach (Transform segment in segments)
        {
            if (segment == null)
            {
                continue;
            }

            segment.DOKill(true);

            Vector3 scale = segment.localScale;

            segment.DOPunchScale(
                new Vector3(
                    scale.x * 0.06f,
                    -scale.y * 0.12f,
                    0f
                ),
                landingDuration,
                4,
                0.5f
            );
        }
    }

    void RefreshCorgiSprites()
    {
        if (corgiSprites == null)
        {
            return;
        }

        corgiSprites.RefreshSprites(
            transform,
            corgi.HeadCell,
            corgi.BodyCells,
            corgi.Body
        );
    }

    bool IsDangerCell(Vector3Int cell)
    {
        return dangerWall != null &&
               dangerWall.HasTile(cell);
    }

    void CheckCurrentDangerWall()
    {
        if (corgi == null ||
            corgi.IsDead ||
            dangerWall == null)
        {
            return;
        }

        if (IsDangerCell(corgi.HeadCell))
        {
            corgi.Die();
            return;
        }

        foreach (Vector3Int cell in corgi.BodyCells)
        {
            if (IsDangerCell(cell))
            {
                corgi.Die();
                return;
            }
        }
    }

    public void CheckWallCollision(int wallColumn)
    {
        if (corgi == null || corgi.IsDead)
        {
            return;
        }

        if (corgi.HeadCell.x <= wallColumn)
        {
            corgi.Die();
            return;
        }

        foreach (Vector3Int cell in corgi.BodyCells)
        {
            if (cell.x <= wallColumn)
            {
                corgi.Die();
                return;
            }
        }
    }

    public void SetInputEnabled(bool enabled)
    {
        inputEnabled = enabled;
    }
}
