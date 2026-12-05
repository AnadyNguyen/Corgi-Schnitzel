using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Movement : MonoBehaviour
{
    public float moveDuration = GameParameters.CorgiMoveDuration;
    public float gravityDuration = GameParameters.CorgiGravityDuration;

    public LevelGrid levelGrid;
    public CorgiSprites corgiSprites;

    public Transform bodyPrefab;
    public Transform startingBody;
    public Transform tail;

    private List<Transform> body = new List<Transform>();
    private List<Vector3Int> bodyCells = new List<Vector3Int>();

    private readonly KeyboardInput keyboardInput = new KeyboardInput();

    private Vector3Int headCell;

    private bool isMoving = false;
    private bool isResetting = false;

    private int pendingGrowth;

    void Start()
    {
        if (levelGrid == null || levelGrid.grid == null || levelGrid.solidGround == null)
        {
            Debug.LogError("Assign Level Grid, Grid, and Solid Ground!", this);
            enabled = false;
            return;
        }

        headCell = levelGrid.grid.WorldToCell(transform.position);
        transform.position = levelGrid.GetWorld(headCell);

        if (startingBody != null)
        {
            body.Add(startingBody);
        }

        if (tail != null)
        {
            body.Add(tail);
        }

        for (int i = 0; i < body.Count; i++)
        {
            Vector3Int cell =
                headCell + Vector3Int.left * (i + 1);

            bodyCells.Add(cell);
            body[i].position = levelGrid.GetWorld(cell);
        }
        
        if (corgiSprites != null)
        {
            corgiSprites.RefreshSprites(transform, headCell, bodyCells, body);
        }
        
        StartCoroutine(InitialGravity());
    }

    void Update()
    {
        if (isMoving || isResetting)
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
        Vector3Int nextCell = headCell + direction;

        if (!levelGrid.InsideMap(nextCell))
        {
            return;
        }

        if (levelGrid.solidGround.HasTile(nextCell))
        {
            return;
        }

        Treat collectedTreat = levelGrid.FindTreat(nextCell);

        bool willGrow = bodyPrefab != null &&
                        (collectedTreat != null || pendingGrowth > 0);

        int collisionLimit = bodyCells.Count;

        if (!willGrow && collisionLimit > 0)
        {
            collisionLimit--;
        }

        for (int i = 0; i < collisionLimit; i++)
        {
            if (bodyCells[i] == nextCell)
            {
                return;
            }
        }

        StartCoroutine(MoveRoutine(direction, collectedTreat, willGrow));
    }

    IEnumerator MoveRoutine(Vector3Int direction, Treat collectedTreat, bool willGrow)
    {
        isMoving = true;

        bool keepLastSegmentStill = willGrow && body.Count > 0;
        Vector3Int lastCellBeforeMove = headCell;

        if (willGrow)
        {
            int newIndex = Mathf.Max(0, body.Count - 1);

            if (keepLastSegmentStill)
            {
                lastCellBeforeMove = bodyCells[bodyCells.Count - 1];
            }
            
            Transform newSegment = Instantiate(bodyPrefab, levelGrid.GetWorld(lastCellBeforeMove), Quaternion.identity);
            
            body.Insert(newIndex, newSegment);
            bodyCells.Insert(newIndex, lastCellBeforeMove);
        }

        Vector3[] starts = new Vector3[body.Count];
        Vector3[] ends = new Vector3[body.Count];

        Vector3 previous = transform.position;

        for (int i = 0; i < body.Count; i++)
        {
            starts[i] = body[i].position;
            ends[i] = previous;
            previous = starts[i];
        }

        if (keepLastSegmentStill)
        {
            int lastIndex = body.Count - 1;
            ends[lastIndex] = starts[lastIndex];
        }

        Vector3 headStart = transform.position;
        Vector3Int nextCell = headCell + direction;
        Vector3 headEnd = levelGrid.GetWorld(nextCell);

        if (corgiSprites != null)
        {
            corgiSprites.RotateSegment(transform, direction);
        }

        yield return AnimateMovement(
            headStart,
            headEnd,
            starts,
            ends,
            moveDuration
        );

        for (int i = bodyCells.Count - 1; i > 0; i--)
        {
            bodyCells[i] = bodyCells[i - 1];
        }

        if (bodyCells.Count > 0)
        {
            bodyCells[0] = headCell;
        }

        if (keepLastSegmentStill)
        {
            bodyCells[bodyCells.Count - 1] = lastCellBeforeMove;
        }
        
        headCell = nextCell;

        if (corgiSprites != null)
        {
            corgiSprites.RefreshSprites(transform, headCell, bodyCells, body);
        }

        if (willGrow)
        {
            if (collectedTreat != null)
            {
                Destroy(collectedTreat.gameObject);
                Debug.Log("Treat collected!");
            }
            else
            {
                pendingGrowth--;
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
        while (!HasSupport() && !isResetting)
        {
            if (EntireCorgiBelowMap())
            {
                ResetLevel();
                yield break;
            }

            Vector3 headStart = transform.position;
            Vector3Int nextHead = headCell + Vector3Int.down;
            Vector3 headEnd = levelGrid.GetWorld(nextHead);

            Vector3[] starts = new Vector3[body.Count];
            Vector3[] ends = new Vector3[body.Count];

            for (int i = 0; i < body.Count; i++)
            {
                starts[i] = body[i].position;
                ends[i] = levelGrid.GetWorld(
                    bodyCells[i] + Vector3Int.down
                );
            }

            yield return AnimateMovement(
                headStart,
                headEnd,
                starts,
                ends,
                gravityDuration
            );

            headCell = nextHead;

            for (int i = 0; i < bodyCells.Count; i++)
            {
                bodyCells[i] += Vector3Int.down;
            }

            Treat collectedTreat = levelGrid.FindTreat(headCell);

            if (collectedTreat != null && bodyPrefab != null)
            {
                pendingGrowth++;
                Destroy(collectedTreat.gameObject);
                Debug.Log("Treat collected!");
            }
        }

        if (!isResetting && EntireCorgiBelowMap())
        {
            ResetLevel();
        }
    }

    bool EntireCorgiBelowMap()
    {
        if (headCell.y >= levelGrid.MinCellY)
        {
            return false;
        }

        foreach (Vector3Int cell in bodyCells)
        {
            if (cell.y >= levelGrid.MinCellY)
            {
                return false;
            }
        }

        return true;
    }

    bool HasSupport()
    {
        if (levelGrid.IsSupportingCell(headCell + Vector3Int.down))
        {
            return true;
        }

        foreach (Vector3Int cell in bodyCells)
        {
            if (levelGrid.IsSupportingCell(cell + Vector3Int.down))
            {
                return true;
            }
        }

        return false;
    }

    IEnumerator AnimateMovement(
        Vector3 headStart,
        Vector3 headEnd,
        Vector3[] starts,
        Vector3[] ends,
        float duration)
    {
        duration = Mathf.Max(0.01f, duration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            t = Mathf.SmoothStep(0f, 1f, t);

            transform.position = Vector3.Lerp(
                headStart, headEnd, t
            );

            for (int i = 0; i < body.Count; i++)
            {
                body[i].position = Vector3.Lerp(
                    starts[i], ends[i], t
                );
            }

            yield return null;
        }

        transform.position = headEnd;

        for (int i = 0; i < body.Count; i++)
        {
            body[i].position = ends[i];
        }
    }

    void ResetLevel()
    {
        if (isResetting)
        {
            return;
        }

        isResetting = true;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }
}
