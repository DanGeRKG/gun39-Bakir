using System.Collections;
using UnityEngine;

public class CollectibleCube : MonoBehaviour
{
    public float respawnTime = 5f; 
    [HideInInspector] public bool isAvailable = true;

    private MeshRenderer _renderer;
    private Collider _collider;

    void Start()
    {
        _renderer = GetComponent<MeshRenderer>();
        _collider = GetComponent<Collider>();
    }

    public void Collect()
    {
        if (!isAvailable) return;
        StartCoroutine(RespawnRoutine());
    }

    private IEnumerator RespawnRoutine()
    {
        isAvailable = false;
        _renderer.enabled = false;
        _collider.enabled = false;

        yield return new WaitForSeconds(respawnTime);

        isAvailable = true;
        _renderer.enabled = true;
        _collider.enabled = true;
    }
}