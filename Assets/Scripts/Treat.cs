using UnityEngine;

public class Treat : MonoBehaviour
{
    public void Collect()
    {
        Destroy(gameObject);
        Debug.Log("Treat collected!");
    }
}
