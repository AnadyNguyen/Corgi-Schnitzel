using UnityEngine;

public class Treat : MonoBehaviour
{
    public void Collect()
    {
        gameObject.SetActive(false);
        Debug.Log("Treat collected!");
    }
}