using UnityEngine;
using UnityEngine.Tilemaps;

public class LevelGrid : MonoBehaviour
{
    public Grid grid;
    public Tilemap solidGround;

    public Vector2 bottomLeft = new Vector2(-10, -5);
    public Vector2 topRight = new Vector2(9, 4);

    private Vector3Int minCell;
    private Vector3Int maxCell;

    public int MinCellY => minCell.y;

    void Awake()
    {
        if (grid != null)
        {
            minCell = grid.WorldToCell(bottomLeft);
            maxCell = grid.WorldToCell(topRight);
        }
    }

    public bool InsideMap(Vector3Int cell)
    {
        return cell.x >= minCell.x && cell.x <= maxCell.x && cell.y >= minCell.y && cell.y <= maxCell.y;
    }

    public Treat FindTreat(Vector3Int cell)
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

    public bool IsSupportingCell(Vector3Int cell)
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

    public Vector3 GetWorld(Vector3Int cell)
    {
        return grid.GetCellCenterWorld(cell);
    }
}
