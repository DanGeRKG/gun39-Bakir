using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SwingDestructibleDoor : MonoBehaviour
{
    [Header("Настройки сетки")]
    public int gridWidth = 25;
    public int gridHeight = 40;

    [Header("Физические размеры двери")]
    public float doorWidth = 2f;
    public float doorHeight = 3f;
    public float doorThickness = 0.1f;
    public Material cubeMaterial;
    public Material handleMaterial;

    [Header("Настройки оружия")]
    public int hitsToBreak = 5;
    public float maxLineDistanceCells = 10f;
    public int rifleImpactRadius = 1;
    public int shotgunRadius = 4;
    public int sniperBreakRadius = 6;
    public int sniperIndentRadius = 9;

    [Header("Настройки разрушения")]
    public float mechanismBreakThreshold = 0.3f;
    public float zoneClearThreshold = 0.95f;

    [Header("Настройки распахивания (Hinge)")]
    public float openAngle = 90f;
    public float peekAngle = 15f;
    public float kickedAngle = 120f; 
    public float normalSpeed = 5f;
    public float kickSpeed = 15f;

    [Header("Общие настройки и Визуал")]
    public float indentDepth = 0.015f;
    public AudioClip doorSound;
    public AudioClip kickSound;
    public float chunkLifetime = 15f;
    public GameObject breakParticles;

    private GameObject[,] _cubes;
    private int[,] _indentStatus;
    private List<List<Vector2Int>> _hitClusters = new List<List<Vector2Int>>();

    private BoxCollider _topCollider, _midCollider, _bottomCollider;
    private int _cubesInZone;
    private int _brokenBottom, _brokenMid, _brokenTop;

    private enum DoorState { Closed, Open, Peek, Kicked }
    private DoorState _currentState = DoorState.Closed;

    private Quaternion _closedRotation;
    private Quaternion _targetRotation;
    private float _currentDirMultiplier = 1f; 

    private bool _isDestroyed = false;
    private AudioSource _audioSource;
    private bool[,] _visited;
    private Queue<Vector2Int> _queue;
    private bool _needsStructuralCheck = false;
    private Vector3 _lastHitDirection;
    private float _currentPushZ;

    void Start()
    {
        _audioSource = gameObject.AddComponent<AudioSource>();
        _audioSource.spatialBlend = 1f;
        _closedRotation = transform.rotation;
        _targetRotation = _closedRotation;

        _cubesInZone = gridWidth * (gridHeight / 3);
        _visited = new bool[gridWidth, gridHeight];
        _queue = new Queue<Vector2Int>(gridWidth * gridHeight);

        SetupZoneColliders();
        GenerateDoor();
        GenerateHandle();
        CreateFakeShadow();
    }

    void SetupZoneColliders()
    {
        float zoneHeight = doorHeight / 3f;
        _bottomCollider = gameObject.AddComponent<BoxCollider>();
        _bottomCollider.size = new Vector3(doorWidth, zoneHeight, doorThickness);
        _bottomCollider.center = new Vector3(doorWidth / 2f, -doorHeight / 3f, 0);

        _midCollider = gameObject.AddComponent<BoxCollider>();
        _midCollider.size = new Vector3(doorWidth, zoneHeight, doorThickness);
        _midCollider.center = new Vector3(doorWidth / 2f, 0, 0);

        _topCollider = gameObject.AddComponent<BoxCollider>();
        _topCollider.size = new Vector3(doorWidth, zoneHeight, doorThickness);
        _topCollider.center = new Vector3(doorWidth / 2f, doorHeight / 3f, 0);
    }

    void Update()
    {
        if (!_isDestroyed)
        {
            float speed = (_currentState == DoorState.Kicked) ? kickSpeed : normalSpeed;
            Quaternion finalTarget = (_currentState == DoorState.Closed) ? _closedRotation : _targetRotation;
            transform.rotation = Quaternion.Slerp(transform.rotation, finalTarget, Time.deltaTime * speed);
        }

        if (_needsStructuralCheck && !_isDestroyed)
        {
            CheckFloatingChunks(_lastHitDirection);
            CheckZoneColliders();
            _needsStructuralCheck = false;
        }
    }

    public void Interact(Vector3 hitPoint, Vector3 hitDirection)
    {
        if (_isDestroyed) return;

        Vector3 localHit = transform.InverseTransformPoint(hitPoint);
        float normX = localHit.x / doorWidth;
        float normY = (localHit.y + doorHeight / 2f) / doorHeight;

        if (_currentState == DoorState.Closed)
        {
            float dot = Vector3.Dot(transform.forward, hitDirection);
            _currentDirMultiplier = (dot > 0) ? 1f : -1f;
        }

        if (normY < 0.25f) // Пинок
        {
            _currentState = DoorState.Kicked;
            _targetRotation = _closedRotation * Quaternion.Euler(0, kickedAngle * _currentDirMultiplier, 0);
            if (kickSound != null) _audioSource.PlayOneShot(kickSound);
        }
        else if (normY > 0.45f && normY < 0.55f && normX > 0.7f) // Ручка
        {
            if (_currentState == DoorState.Peek) _currentState = DoorState.Closed;
            else
            {
                _currentState = DoorState.Peek;
                _targetRotation = _closedRotation * Quaternion.Euler(0, peekAngle * _currentDirMultiplier, 0);
            }
            if (doorSound != null) _audioSource.PlayOneShot(doorSound);
        }
        else // Обычное открытие
        {
            if (_currentState == DoorState.Open || _currentState == DoorState.Kicked)
                _currentState = DoorState.Closed;
            else
            {
                _currentState = DoorState.Open;
                _targetRotation = _closedRotation * Quaternion.Euler(0, openAngle * _currentDirMultiplier, 0);
            }
            if (doorSound != null) _audioSource.PlayOneShot(doorSound);
        }
    }

    void GenerateHandle()
    {
        int hx = gridWidth - 2;
        int hy = gridHeight / 2;
        for (int zDir = -1; zDir <= 1; zDir += 2)
        {
            GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(handle.GetComponent<BoxCollider>());
            if (handleMaterial != null) handle.GetComponent<MeshRenderer>().material = handleMaterial;
            else if (cubeMaterial != null) handle.GetComponent<MeshRenderer>().material = cubeMaterial;
            handle.transform.SetParent(transform);
            float cellW = doorWidth / gridWidth;
            float cellH = doorHeight / gridHeight;
            handle.transform.localScale = new Vector3(cellW * 2, cellH * 2, doorThickness * 1.5f);
            handle.transform.localPosition = new Vector3((hx * cellW) + (cellW / 2f), (hy * cellH) - (doorHeight / 2f) + (cellH / 2f), zDir * (doorThickness * 1.2f));
        }
    }

    void CreateFakeShadow()
    {
        GameObject shadowCaster = GameObject.CreatePrimitive(PrimitiveType.Cube);
        shadowCaster.transform.SetParent(transform);
        shadowCaster.transform.localPosition = new Vector3(doorWidth / 2f, 0, 0);
        shadowCaster.transform.localScale = new Vector3(doorWidth, doorHeight, doorThickness);
        MeshRenderer smr = shadowCaster.GetComponent<MeshRenderer>();
        smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        Destroy(shadowCaster.GetComponent<BoxCollider>());
    }

    void GenerateDoor()
    {
        _cubes = new GameObject[gridWidth, gridHeight];
        _indentStatus = new int[gridWidth, gridHeight];
        float cellW = doorWidth / gridWidth;
        float cellH = doorHeight / gridHeight;
        for (int x = 0; x < gridWidth; x++)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(cube.GetComponent<BoxCollider>());
                MeshRenderer mr = cube.GetComponent<MeshRenderer>();
                if (cubeMaterial != null) mr.material = cubeMaterial;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                cube.transform.SetParent(transform);
                cube.transform.localScale = new Vector3(cellW, cellH, doorThickness);
                cube.transform.localPosition = new Vector3((x * cellW) + (cellW / 2f), (y * cellH) - (doorHeight / 2f) + (cellH / 2f), 0f);
                _cubes[x, y] = cube;
            }
        }
    }

    public void TakeDamage(Vector3 hitPoint, Vector3 hitDirection, string weaponType)
    {
        if (weaponType == "melee" || weaponType == "throwable") return;
        float dotProduct = Vector3.Dot(transform.forward, hitDirection);
        _currentPushZ = (dotProduct > 0) ? indentDepth : -indentDepth;
        Vector3 localHit = transform.InverseTransformPoint(hitPoint);
        float normX = localHit.x / doorWidth;
        float normY = (localHit.y + doorHeight / 2f) / doorHeight;
        int hitX = Mathf.Clamp(Mathf.FloorToInt(normX * gridWidth), 0, gridWidth - 1);
        int hitY = Mathf.Clamp(Mathf.FloorToInt(normY * gridHeight), 0, gridHeight - 1);

        if (weaponType == "sniper") HandleSniperHit(hitX, hitY, hitDirection, hitPoint);
        else if (weaponType == "shotgun") HandleShotgunHit(hitX, hitY, hitDirection, hitPoint);
        else HandleRifleHit(hitX, hitY, hitDirection, hitPoint);

        _lastHitDirection = hitDirection;
        _needsStructuralCheck = true;
    }

    void PlayBreakEffect(Vector3 worldPos)
    {
        if (breakParticles != null)
        {
            GameObject fx = Instantiate(breakParticles, worldPos, Quaternion.identity);
            Destroy(fx, 2f);
        }
    }

    void HandleRifleHit(int hitX, int hitY, Vector3 hitDirection, Vector3 worldHitPoint)
    {
        Vector2Int currentHit = new Vector2Int(hitX, hitY);
        IndentArea(hitX, hitY, rifleImpactRadius);
        List<Vector2Int> bestCluster = null;
        float minDist = maxLineDistanceCells;
        foreach (var cluster in _hitClusters)
        {
            Vector2Int lastHitInCluster = cluster[cluster.Count - 1];
            float dist = Vector2.Distance(lastHitInCluster, currentHit);
            if (dist <= minDist) { minDist = dist; bestCluster = cluster; }
        }
        if (bestCluster != null)
        {
            IndentLine(bestCluster[bestCluster.Count - 1], currentHit);
            bestCluster.Add(currentHit);
            if (bestCluster.Count >= hitsToBreak)
            {
                GameObject chunk = StartChunk();
                BreakPolygon(bestCluster, hitDirection, chunk);
                EndChunk(chunk, hitDirection);
                PlayBreakEffect(worldHitPoint);
                _hitClusters.Remove(bestCluster);
            }
        }
        else
        {
            List<Vector2Int> newCluster = new List<Vector2Int>();
            newCluster.Add(currentHit);
            _hitClusters.Add(newCluster);
        }
    }

    void IndentArea(int cx, int cy, int radius)
    {
        for (int x = cx - radius; x <= cx + radius; x++)
        {
            for (int y = cy - radius; y <= cy + radius; y++)
            {
                if (x >= 0 && x < gridWidth && y >= 0 && y < gridHeight)
                {
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= radius * radius) IndentCube(x, y);
                }
            }
        }
    }

    void HandleShotgunHit(int hitX, int hitY, Vector3 hitDirection, Vector3 worldHitPoint)
    {
        GameObject chunk = StartChunk();
        bool brokeSomething = false;
        for (int x = hitX - shotgunRadius; x <= hitX + shotgunRadius; x++)
        {
            for (int y = hitY - shotgunRadius; y <= hitY + shotgunRadius; y++)
            {
                if (x < 0 || x >= gridWidth || y < 0 || y >= gridHeight) continue;
                if ((x - hitX) * (x - hitX) + (y - hitY) * (y - hitY) > shotgunRadius * shotgunRadius) continue;
                if (_indentStatus[x, y] == 1) { BreakCube(x, y, chunk); brokeSomething = true; }
                else if (_indentStatus[x, y] == 0) IndentCube(x, y);
            }
        }
        EndChunk(chunk, hitDirection);
        if (brokeSomething) PlayBreakEffect(worldHitPoint);
    }

    void HandleSniperHit(int hitX, int hitY, Vector3 hitDirection, Vector3 worldHitPoint)
    {
        GameObject chunk = StartChunk();
        bool brokeSomething = false;
        for (int x = hitX - sniperIndentRadius; x <= hitX + sniperIndentRadius; x++)
        {
            for (int y = hitY - sniperIndentRadius; y <= hitY + sniperIndentRadius; y++)
            {
                if (x < 0 || x >= gridWidth || y < 0 || y >= gridHeight) continue;
                int distSq = (x - hitX) * (x - hitX) + (y - hitY) * (y - hitY);
                if (distSq <= sniperBreakRadius * sniperBreakRadius) { BreakCube(x, y, chunk); brokeSomething = true; }
                else if (distSq <= sniperIndentRadius * sniperIndentRadius) IndentCube(x, y);
            }
        }
        EndChunk(chunk, hitDirection);
        if (brokeSomething) PlayBreakEffect(worldHitPoint);
    }

    void IndentCube(int x, int y)
    {
        if (_indentStatus[x, y] != 0) return;
        _indentStatus[x, y] = 1;
        GameObject cube = _cubes[x, y];
        if (cube != null)
        {
            Vector3 pos = cube.transform.localPosition;
            pos.z += _currentPushZ;
            cube.transform.localPosition = pos;
        }
    }

    void IndentLine(Vector2Int p0, Vector2Int p1)
    {
        int dx = Mathf.Abs(p1.x - p0.x), sx = p0.x < p1.x ? 1 : -1;
        int dy = -Mathf.Abs(p1.y - p0.y), sy = p0.y < p1.y ? 1 : -1;
        int err = dx + dy, e2;
        while (true)
        {
            IndentCube(p0.x, p0.y);
            if (p0.x == p1.x && p0.y == p1.y) break;
            e2 = 2 * err;
            if (e2 >= dy) { err += dy; p0.x += sx; }
            if (e2 <= dx) { err += dx; p0.y += sy; }
        }
    }

    void BreakPolygon(List<Vector2Int> points, Vector3 hitDirection, GameObject chunk)
    {
        Vector2 centroid = Vector2.zero;
        foreach (var p in points) centroid += p;
        centroid /= points.Count;
        points.Sort((a, b) => Mathf.Atan2(a.y - centroid.y, a.x - centroid.x).CompareTo(Mathf.Atan2(b.y - centroid.y, b.x - centroid.x)));
        int minX = gridWidth, maxX = 0, minY = gridHeight, maxY = 0;
        foreach (var p in points)
        {
            if (p.x < minX) minX = p.x;
            if (p.x > maxX) maxX = p.x;
            if (p.y < minY) minY = p.y;
            if (p.y > maxY) maxY = p.y;
        }
        minX = Mathf.Clamp(minX, 0, gridWidth - 1);
        maxX = Mathf.Clamp(maxX, 0, gridWidth - 1);
        minY = Mathf.Clamp(minY, 0, gridHeight - 1);
        maxY = Mathf.Clamp(maxY, 0, gridHeight - 1);
        for (int x = minX; x <= maxX; x++)
        {
            for (int y = minY; y <= maxY; y++)
            {
                if (_indentStatus[x, y] != 2 && IsPointInPolygon(new Vector2Int(x, y), points)) BreakCube(x, y, chunk);
            }
        }
    }

    bool IsPointInPolygon(Vector2Int p, List<Vector2Int> poly)
    {
        bool inside = false;
        for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
        {
            if ((poly[i].y > p.y) != (poly[j].y > p.y) && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (float)(poly[j].y - poly[i].y) + poly[i].x) inside = !inside;
        }
        return inside;
    }

    void CheckFloatingChunks(Vector3 hitDirection)
    {
        System.Array.Clear(_visited, 0, _visited.Length);
        _queue.Clear();
        for (int x = 0; x < gridWidth; x++)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                if (_indentStatus[x, y] != 2 && (x == 0 || x == gridWidth - 1 || y == 0 || y == gridHeight - 1))
                {
                    _queue.Enqueue(new Vector2Int(x, y));
                    _visited[x, y] = true;
                }
            }
        }
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        while (_queue.Count > 0)
        {
            Vector2Int curr = _queue.Dequeue();
            foreach (var d in dirs)
            {
                int nx = curr.x + d.x; int ny = curr.y + d.y;
                if (nx >= 0 && nx < gridWidth && ny >= 0 && ny < gridHeight && _indentStatus[nx, ny] != 2 && !_visited[nx, ny])
                {
                    _visited[nx, ny] = true;
                    _queue.Enqueue(new Vector2Int(nx, ny));
                }
            }
        }
        GameObject floatingChunk = StartChunk();
        bool hasFloating = false;
        for (int x = 0; x < gridWidth; x++)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                if (_indentStatus[x, y] != 2 && !_visited[x, y]) { BreakCube(x, y, floatingChunk); hasFloating = true; }
            }
        }
        if (hasFloating)
        {
            EndChunk(floatingChunk, hitDirection * 0.5f);
            PlayBreakEffect(floatingChunk.transform.position);
        }
        else Destroy(floatingChunk);
    }

    GameObject StartChunk()
    {
        GameObject chunk = new GameObject("BrokenDoorChunk");
        chunk.transform.position = transform.position;
        chunk.transform.rotation = transform.rotation;
        return chunk;
    }

    void BreakCube(int x, int y, GameObject chunk)
    {
        if (_indentStatus[x, y] == 2) return;
        _indentStatus[x, y] = 2;
        GameObject cube = _cubes[x, y];
        if (cube == null) return;
        cube.transform.SetParent(chunk.transform);
        if (y < gridHeight / 3) _brokenBottom++;
        else if (y < (gridHeight / 3) * 2) _brokenMid++;
        else _brokenTop++;
    }

    void EndChunk(GameObject chunk, Vector3 hitDirection)
    {
        int childCount = chunk.transform.childCount;
        if (childCount == 0) { Destroy(chunk); return; }
        Bounds bounds = new Bounds(chunk.transform.GetChild(0).localPosition, Vector3.zero);
        for (int i = 0; i < childCount; i++) bounds.Encapsulate(chunk.transform.GetChild(i).localPosition);
        BoxCollider chunkCollider = chunk.AddComponent<BoxCollider>();
        chunkCollider.center = bounds.center;
        chunkCollider.size = bounds.size;
        Rigidbody rb = chunk.AddComponent<Rigidbody>();
        rb.mass = childCount * 0.1f;
        rb.AddForce(hitDirection * 2f + Vector3.down * 1.5f, ForceMode.Impulse);
        rb.AddTorque(Random.insideUnitSphere * 5f);
        Destroy(chunk, chunkLifetime);
    }

    void CheckZoneColliders()
    {
        int totalBroken = _brokenBottom + _brokenMid + _brokenTop;
        int totalCubes = gridWidth * gridHeight;
        if (!_isDestroyed && ((float)totalBroken / totalCubes) >= mechanismBreakThreshold) _isDestroyed = true;
        if (_bottomCollider != null && (float)_brokenBottom / _cubesInZone > zoneClearThreshold) Destroy(_bottomCollider);
        if (_midCollider != null && (float)_brokenMid / _cubesInZone > zoneClearThreshold) Destroy(_midCollider);
        if (_topCollider != null && (float)_brokenTop / _cubesInZone > zoneClearThreshold) Destroy(_topCollider);
    }
}