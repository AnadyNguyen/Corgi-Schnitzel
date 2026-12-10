using UnityEngine;
using UnityEngine.Tilemaps;

public class LevelGrid : MonoBehaviour
{
    public Grid grid;
    public Tilemap solidGround;

    private Vector3Int minCell;
    private Vector3Int maxCell;

    public int MinCellX => minCell.x;
    public int MaxCellX => maxCell.x;
    public int MinCellY => minCell.y;
    public int MaxCellY => maxCell.y;

    void Awake()
    {
        if (grid != null)
        {
            minCell = grid.WorldToCell(GameParameters.MapBottomLeft);
            maxCell = grid.WorldToCell(GameParameters.MapTopRight);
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
