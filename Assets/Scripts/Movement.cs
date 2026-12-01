using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.SceneManagement;

public class Movement : MonoBehaviour
{
    public float moveDuration = GameParameters.CorgiMoveDuration;
    public float gravityDuration = GameParameters.CorgiGravityDuration;

    public Grid grid;
    public Tilemap solidGround;

    public Transform bodyPrefab;
    public Transform startingBody;
    public Transform tail;

    public Vector2 bottomLeft = new Vector2(-10, -5);
    public Vector2 topRight = new Vector2(9, 4);

    private List<Transform> body = new List<Transform>();
    private List<Vector3Int> bodyCells = new List<Vector3Int>();

    private Vector3Int headCell;
    private Vector3Int minCell;
    private Vector3Int maxCell;

    private bool isMoving = false;
    private bool isResetting = false;

    private int pendingGrowth;

    void Start()
    {
        if (grid == null || solidGround == null)
        {
            Debug.LogError("Assign Grid and Solid Ground!");
            enabled = false;
            return;
        }

        minCell = grid.WorldToCell(bottomLeft);
        maxCell = grid.WorldToCell(topRight);

        headCell = grid.WorldToCell(transform.position);
        transform.position = GetWorld(headCell);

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
            body[i].position = GetWorld(cell);
        }

        StartCoroutine(InitialGravity());
    }

    void Update()
    {
        if (isMoving || isResetting)
        {
            return;
        }

        Vector3Int direction = Vector3Int.zero;

        if (Input.GetKeyDown(KeyCode.W) ||
            Input.GetKeyDown(KeyCode.UpArrow))
        {
            direction = Vector3Int.up;
        }
        else if (Input.GetKeyDown(KeyCode.S) ||
                 Input.GetKeyDown(KeyCode.DownArrow))
        {
            direction = Vector3Int.down;
        }
        else if (Input.GetKeyDown(KeyCode.A) ||
                 Input.GetKeyDown(KeyCode.LeftArrow))
        {
            direction = Vector3Int.left;
        }
        else if (Input.GetKeyDown(KeyCode.D) ||
                 Input.GetKeyDown(KeyCode.RightArrow))
        {
            direction = Vector3Int.right;
        }

        if (direction != Vector3Int.zero)
        {
            TryMove(direction);
        }
    }

    void TryMove(Vector3Int direction)
    {
        Vector3Int nextCell = headCell + direction;

        if (!InsideMap(nextCell))
        {
            return;
        }

        if (solidGround.HasTile(nextCell))
        {
            return;
        }

        Treat collectedTreat = FindTreat(nextCell);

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
            
            Transform newSegment = Instantiate(bodyPrefab, GetWorld(lastCellBeforeMove), Quaternion.identity);
            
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

            Vector3 frontEnd;

            if (lastIndex > 0)
            {
                frontEnd = ends[lastIndex - 1];
            }
            else
            {
                frontEnd = transform.position;
            }
            
            RotateSegment(body[lastIndex], frontEnd - ends[lastIndex]);
        }

        Vector3 headStart = transform.position;
        Vector3Int nextCell = headCell + direction;
        Vector3 headEnd = GetWorld(nextCell);

        RotateSegment(transform, direction);

        for (int i = 0; i < body.Count; i++)
        {
            Vector3 movement = ends[i] - starts[i];

            if (movement != Vector3.zero)
            {
                RotateSegment(body[i], movement);
            }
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
            Vector3 headEnd = GetWorld(nextHead);

            Vector3[] starts = new Vector3[body.Count];
            Vector3[] ends = new Vector3[body.Count];

            for (int i = 0; i < body.Count; i++)
            {
                starts[i] = body[i].position;
                ends[i] = GetWorld(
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

            Treat collectedTreat = FindTreat(headCell);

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
        if (headCell.y >= minCell.y)
        {
            return false;
        }

        foreach (Vector3Int cell in bodyCells)
        {
            if (cell.y >= minCell.y)
            {
                return false;
            }
        }

        return true;
    }

    bool HasSupport()
    {
        if (IsSupportingCell(headCell + Vector3Int.down))
        {
            return true;
        }

        foreach (Vector3Int cell in bodyCells)
        {
            if (IsSupportingCell(cell + Vector3Int.down))
            {
                return true;
            }
        }

        return false;
    }

    bool IsSupportingCell(Vector3Int cell)
    {
        if (solidGround.HasTile(cell))
        {
            return true;
        }

        if (FindTreat(cell) != null)
        {
            return true;
        }

        return false;
    }

    bool InsideMap(Vector3Int cell)
    {
        return cell.x >= minCell.x &&
               cell.x <= maxCell.x &&
               cell.y >= minCell.y &&
               cell.y <= maxCell.y;
    }

    Treat FindTreat(Vector3Int cell)
    {
        Treat[] treats = FindObjectsByType<Treat>(
            FindObjectsSortMode.None
        );

        foreach (Treat treat in treats)
        {
            if (grid.WorldToCell(treat.transform.position) == cell)
            {
                return treat;
            }
        }

        return null;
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

    Vector3 GetWorld(Vector3Int cell)
    {
        return grid.GetCellCenterWorld(cell);
    }

    void RotateSegment(Transform segment, Vector3 movement)
    {
        SpriteRenderer sprite =
            segment.GetComponent<SpriteRenderer>();

        if (sprite == null)
        {
            return;
        }

        if (movement.x < 0)
        {
            segment.rotation = Quaternion.identity;
            sprite.flipX = true;
        }
        else if (movement.x > 0)
        {
            segment.rotation = Quaternion.identity;
            sprite.flipX = false;
        }
        else if (movement.y > 0)
        {
            segment.rotation = Quaternion.Euler(0, 0, 90);
            sprite.flipX = false;
        }
        else if (movement.y < 0)
        {
            segment.rotation = Quaternion.Euler(0, 0, -90);
            sprite.flipX = false;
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
