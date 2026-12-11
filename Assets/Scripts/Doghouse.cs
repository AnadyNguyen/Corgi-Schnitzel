using UnityEngine;

public class Doghouse : MonoBehaviour
{
    public Transform entrance;
    public GameObject winScreen;
    public AdvancingWall wallController;
    
    private bool hasWon;
    
    public bool TryWin(Vector3Int headCell, LevelGrid levelGrid)
    {
        if (hasWon)
        {
            return true;
        }

        Vector3Int entranceCell = levelGrid.grid.WorldToCell(entrance.position);

        if (headCell != entranceCell)
        {
            return false;
        }

        hasWon = true;
        wallController.enabled = false;
        winScreen.SetActive(true);
        return true;
    }
}
