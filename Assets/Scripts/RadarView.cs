using UnityEngine;
using Zenject;
using System.Collections.Generic;

public class RadarView : MonoBehaviour
{
    [SerializeField] private GameObject bonusDotPrefab; 
    [SerializeField] private float radarScale = 5f;     

    private PlayerView _player;
    private readonly List<Transform> _bonuses = new List<Transform>();
    private readonly List<RectTransform> _bonusDots = new List<RectTransform>();

    [Inject]
    public void Construct(PlayerView player)
    {
        _player = player;
    }

    private void Start()
    {
        GameObject[] bonusObjects = GameObject.FindGameObjectsWithTag("Bonus");

        foreach (GameObject b in bonusObjects)
        {
            _bonuses.Add(b.transform);

            GameObject dot = Instantiate(bonusDotPrefab, transform);
            _bonusDots.Add(dot.GetComponent<RectTransform>());
        }
    }

    private void Update()
    {
        if (_player == null) return;

        for (int i = 0; i < _bonuses.Count; i++)
        {
            if (_bonuses[i] == null)
            {
                if (_bonusDots[i].gameObject.activeSelf)
                {
                    _bonusDots[i].gameObject.SetActive(false);
                }
                continue;
            }

            Vector3 distance = _bonuses[i].position - _player.transform.position;

            Vector2 radarPos = new Vector2(distance.x, distance.z) * radarScale;

            _bonusDots[i].anchoredPosition = radarPos;
        }
    }
}