using System.Collections;
using UnityEngine;

public class Movement : MonoBehaviour
{
    public LevelGrid levelGrid;
    public CorgiSprites corgiSprites;

    public Transform bodyPrefab;
    public Transform startingBody;
    public Transform tail;

    private readonly KeyboardInput keyboardInput = new KeyboardInput();
    private readonly CorgiAnimator corgiAnimator = new CorgiAnimator();

    private Corgi corgi;
    private bool isMoving;

    void Start()
    {
        if (levelGrid == null || levelGrid.grid == null ||
            levelGrid.solidGround == null)
        {
            Debug.LogError("Assign Level Grid, Grid, and Solid Ground!", this);
            enabled = false;
            return;
        }

        corgi = new Corgi(transform, bodyPrefab, startingBody, tail, levelGrid);

        if (corgiSprites != null)
        {
            corgiSprites.RefreshSprites(transform, corgi.HeadCell, corgi.BodyCells, corgi.Body);
        }

        StartCoroutine(InitialGravity());
    }

    void Update()
    {
        if (isMoving || corgi.IsDead)
        {
            return;
        }

        Vector3Int direction = keyboardInput.ReadDirection();
        if (direction != Vector3Int.zero)
        {
            TryMove(direction);
        }
    }

    void TryMove(Vector3Int direction)
    {
        Vector3Int nextCell = corgi.HeadCell + direction;

        if (!levelGrid.InsideMap(nextCell) || levelGrid.solidGround.HasTile(nextCell))
        {
            return;
        }

        Treat collectedTreat = levelGrid.FindTreat(nextCell);
        bool willGrow = corgi.WillGrow(collectedTreat);

        if (corgi.Occupies(nextCell, willGrow))
        {
            return;
        }

        StartCoroutine(MoveRoutine(direction, collectedTreat, willGrow));
    }

    IEnumerator MoveRoutine(Vector3Int direction, Treat collectedTreat, bool willGrow)
    {
        isMoving = true;

        bool keepLastSegmentStill = willGrow && corgi.Body.Count > 0;
        Vector3Int lastCellBeforeMove = corgi.PrepareMove(willGrow, levelGrid);

        Vector3[] starts = new Vector3[corgi.Body.Count];
        Vector3[] ends = new Vector3[corgi.Body.Count];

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
        Vector3Int nextCell = corgi.HeadCell + direction;
        Vector3 headEnd = levelGrid.GetWorld(nextCell);

        if (corgiSprites != null)
        {
            corgiSprites.RotateSegment(transform, direction);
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

        corgi.FinishMove(nextCell, keepLastSegmentStill, lastCellBeforeMove);

        if (corgiSprites != null)
        {
            corgiSprites.RefreshSprites(transform, corgi.HeadCell, corgi.BodyCells, corgi.Body);
        }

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

        yield return ApplyGravity();
        isMoving = false;
    }

    IEnumerator InitialGravity()
    {
        isMoving = true;
        yield return ApplyGravity();
        isMoving = false;
    }

    IEnumerator ApplyGravity()
    {
        while (!HasSupport() && !corgi.IsDead)
        {
            if (corgi.EntirelyBelow(levelGrid.MinCellY))
            {
                corgi.Die();
                yield break;
            }

            Vector3 headStart = transform.position;
            Vector3Int nextHead = corgi.HeadCell + GameParameters.GravityDirection;
            Vector3 headEnd = levelGrid.GetWorld(nextHead);

            Vector3[] starts = new Vector3[corgi.Body.Count];
            Vector3[] ends = new Vector3[corgi.Body.Count];

            for (int i = 0; i < corgi.Body.Count; i++)
            {
                starts[i] = corgi.Body[i].position;
                ends[i] = levelGrid.GetWorld(corgi.BodyCells[i] + GameParameters.GravityDirection);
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

            Treat collectedTreat = levelGrid.FindTreat(corgi.HeadCell);
            if (collectedTreat != null && bodyPrefab != null)
            {
                corgi.QueueGrowth();
                collectedTreat.Collect();
            }
        }

        if (!corgi.IsDead && corgi.EntirelyBelow(levelGrid.MinCellY))
        {
            corgi.Die();
        }
    }

    bool HasSupport()
    {
        if (levelGrid.IsSupportingCell(corgi.HeadCell + GameParameters.GravityDirection))
        {
            return true;
        }

        foreach (Vector3Int cell in corgi.BodyCells)
        {
            if (levelGrid.IsSupportingCell(cell + GameParameters.GravityDirection))
            {
                return true;
            }
        }

        return false;
    }
}
