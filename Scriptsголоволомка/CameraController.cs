using UnityEngine;
using Zenject;

public class CameraController : MonoBehaviour
{
    private PlayerView _player;
    private Vector3 _offset;

    [Inject]
    public void Construct(PlayerView player)
    {
        _player = player;
    }

    private void Start()
    {
        _offset = new Vector3(0, 12f, -12f);

        transform.rotation = Quaternion.Euler(45f, 0f, 0f);
    }

    private void LateUpdate()
    {
        if (_player != null)
        {
            transform.position = _player.transform.position + _offset;
        }
    }
}