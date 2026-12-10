
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Corgi
{
    private readonly Transform head;
    private readonly Transform bodyPrefab;
    private readonly Transform tail;
    private readonly List<Transform> body = new List<Transform>();
    private readonly List<Vector3Int> bodyCells = new List<Vector3Int>();

    private int pendingGrowth;

    public Vector3Int HeadCell { get; private set; }
    public IReadOnlyList<Transform> Body => body;
    public IReadOnlyList<Vector3Int> BodyCells => bodyCells;
    public int Size => body.Count + 1;
    public bool IsDead { get; private set; }

    public Corgi(
        Transform head,
        Transform bodyPrefab,
        Transform startingBody,
        Transform tail,
        LevelGrid levelGrid)
    {
        this.head = head;
        this.bodyPrefab = bodyPrefab;
        this.tail = tail;
        HeadCell = levelGrid.grid.WorldToCell(head.position);
        head.position = levelGrid.GetWorld(HeadCell);

        int desiredBodySegments = Mathf.Max(1, GameParameters.StartingCorgiLength) - 1;
        bool includeTail = tail != null && desiredBodySegments > 0;

        if (startingBody != null && desiredBodySegments > 1)
        {
            body.Add(startingBody);
        }
        else if (startingBody != null)
        {
            startingBody.gameObject.SetActive(false);
        }

        if (includeTail)
        {
            body.Add(tail);
        }
        else if (tail != null)
        {
            tail.gameObject.SetActive(false);
        }

        while (body.Count < desiredBodySegments && bodyPrefab != null)
        {
            Transform segment = Object.Instantiate(bodyPrefab, head.position, Quaternion.identity);
            int insertionIndex = includeTail ? body.Count - 1 : body.Count;
            body.Insert(insertionIndex, segment);
        }

        for (int i = 0; i < body.Count; i++)
        {
            Vector3Int cell =
                HeadCell +
                GameParameters.StartingBodyDirection * (i + 1);

            bodyCells.Add(cell);
            body[i].position = levelGrid.GetWorld(cell);
        }
    }

    public bool WillGrow(Treat treat)
    {
        return bodyPrefab != null &&
               (treat != null || pendingGrowth > 0);
    }

    public bool Occupies(Vector3Int cell, bool willGrow)
    {
        int collisionLimit = bodyCells.Count;

        if (!willGrow && collisionLimit > 0)
        {
            collisionLimit--;
        }

        for (int i = 0; i < collisionLimit; i++)
        {
            if (bodyCells[i] == cell)
            {
                return true;
            }
        }

        return false;
    }

    public Vector3Int PrepareMove(
        bool willGrow,
        LevelGrid levelGrid)
    {
        Vector3Int lastCell = HeadCell;

        if (!willGrow)
        {
            return lastCell;
        }

        bool keepLastSegmentStill = body.Count > 0;

        if (keepLastSegmentStill)
        {
            lastCell = bodyCells[bodyCells.Count - 1];
        }

        Transform segment;
        if (body.Count == 0 && tail != null)
        {
            segment = tail;
            segment.position = levelGrid.GetWorld(lastCell);
            segment.gameObject.SetActive(true);
        }
        else
        {
            segment = Object.Instantiate(bodyPrefab, levelGrid.GetWorld(lastCell), Quaternion.identity);
        }
        int newIndex = Mathf.Max(0, body.Count - 1);

        body.Insert(newIndex, segment);
        bodyCells.Insert(newIndex, lastCell);

        return lastCell;
    }

    public void FinishMove(
        Vector3Int nextCell,
        bool keepLastSegmentStill,
        Vector3Int lastCell)
    {
        for (int i = bodyCells.Count - 1; i > 0; i--)
        {
            bodyCells[i] = bodyCells[i - 1];
        }

        if (bodyCells.Count > 0)
        {
            bodyCells[0] = HeadCell;
        }

        if (keepLastSegmentStill)
        {
            bodyCells[bodyCells.Count - 1] = lastCell;
        }

        HeadCell = nextCell;
    }

    public void FallOneCell()
    {
        HeadCell += GameParameters.GravityDirection;

        for (int i = 0; i < bodyCells.Count; i++)
        {
            bodyCells[i] += GameParameters.GravityDirection;
        }
    }

    public void QueueGrowth()
    {
        if (bodyPrefab != null)
        {
            pendingGrowth++;
        }
    }

    public void UsePendingGrowth()
    {
        if (pendingGrowth > 0)
        {
            pendingGrowth--;
        }
    }

    public bool EntirelyBelow(int minimumY)
    {
        if (HeadCell.y >= minimumY)
        {
            return false;
        }

        foreach (Vector3Int cell in bodyCells)
        {
            if (cell.y >= minimumY)
            {
                return false;
            }
        }

        return true;
    }

    public class UndoState
    {
        public Vector3Int headCell;
        public Vector3Int[] segmentCells;
        public Transform[] segments;

        public Quaternion headRotation;
        public bool headFlipX;
        public bool headFlipY;

        public int pendingGrowth;
    }

    public UndoState CaptureState()
    {
        SpriteRenderer sprite =
            head.GetComponent<SpriteRenderer>();

        return new UndoState
        {
            headCell = HeadCell,
            segmentCells = bodyCells.ToArray(),
            segments = body.ToArray(),
            headRotation = head.rotation,
            headFlipX = sprite != null && sprite.flipX,
            headFlipY = sprite != null && sprite.flipY,
            pendingGrowth = pendingGrowth
        };
    }

    public void RestoreState(
        UndoState state,
        LevelGrid levelGrid)
    {
        HashSet<Transform> original =
            new HashSet<Transform>(state.segments);

        foreach (Transform segment in body)
        {
            if (!original.Contains(segment))
            {
                segment.gameObject.SetActive(false);
                if (segment != tail)
                {
                    Object.Destroy(segment.gameObject);
                }
            }
        }

        body.Clear();
        body.AddRange(state.segments);

        bodyCells.Clear();
        bodyCells.AddRange(state.segmentCells);

        HeadCell = state.headCell;
        pendingGrowth = state.pendingGrowth;

        head.position = levelGrid.GetWorld(HeadCell);
        head.rotation = state.headRotation;

        SpriteRenderer sprite =
            head.GetComponent<SpriteRenderer>();

        if (sprite != null)
        {
            sprite.flipX = state.headFlipX;
            sprite.flipY = state.headFlipY;
        }

        for (int i = 0; i < body.Count; i++)
        {
            body[i].position =
                levelGrid.GetWorld(bodyCells[i]);
        }
    }

    public void Die()
    {
        if (IsDead)
        {
            return;
        }

        IsDead = true;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }
}
