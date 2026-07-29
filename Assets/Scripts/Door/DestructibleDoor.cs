using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DestructibleDoor : MonoBehaviour
{
    public enum DoorType { SlideUp, Swing }

    [Header("ТИП ДВЕРИ")]
    public DoorType doorType = DoorType.Swing;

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
    public int hitsToBreak = 3;
    public float maxLineDistanceCells = 10f;
    public int rifleImpactRadius = 1;
    public int shotgunRadius = 4;
    public float sniperBreakRadius = 6f;
    public float sniperIndentRadius = 9f;

    [Header("Настройки разрушения")]
    public float mechanismBreakThreshold = 0.3f;
    public float zoneClearThreshold = 0.95f;

    [Header("Настройки Swing (Распашной)")]
    public float openAngle = 90f;
    public float peekAngle = 15f;
    public float kickedAngle = 110f;
    public float swingSpeed = 6f;
    public float kickSpeed = 18f;

    [Header("Настройки SlideUp (Подъемной)")]
    public float slideSpeed = 5f;
    public Vector3 openOffset = new Vector3(0, 3f, 0);

    [Header("Общие настройки и Визуал")]
    public float indentDepth = 0.05f;
    public AudioClip doorSound;
    public AudioClip kickSound;
    public float chunkLifetime = 15f;
    public GameObject breakParticles;

    private GameObject[,] _cubes;
    private int[,] _indentStatus;
    private List<List<Vector2Int>> _hitClusters = new List<List<Vector2Int>>();

    private BoxCollider _topCollider, _midCollider, _bottomCollider;
    private int _cubesInZone, _brokenBottom, _brokenMid, _brokenTop;

    private enum DoorState { Closed, Open, Peek, Kicked }
    private DoorState _currentState = DoorState.Closed;

    private Quaternion _closedRotation, _targetRotation;
    private Vector3 _closedPosition, _targetPosition;
    private float _currentDirMultiplier = 1f;

    private bool _isDestroyed = false;
    private AudioSource _audioSource;
    private bool[,] _visited;
    private Queue<Vector2Int> _queue;
    private bool _needsStructuralCheck = false;

    private Vector3 _lastHitDirection;
    private Vector3 _lastHitPoint;
    private float _currentPushZ;

    private GameObject _templateCube;

    void Start()
    {
        _closedPosition = transform.position;
        _targetPosition = _closedPosition;
        _closedRotation = transform.rotation;
        _targetRotation = _closedRotation;

        _audioSource = gameObject.AddComponent<AudioSource>();
        _audioSource.spatialBlend = 1f;

        _cubesInZone = gridWidth * (gridHeight / 3);
        _visited = new bool[gridWidth, gridHeight];
        _queue = new Queue<Vector2Int>(gridWidth * gridHeight);

        SetupZoneColliders();
        GenerateDoor();
        if (doorType == DoorType.Swing) GenerateHandle();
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
            if (doorType == DoorType.SlideUp)
            {
                transform.position = Vector3.Lerp(transform.position, _targetPosition, Time.deltaTime * slideSpeed);
            }
            else
            {
                float speed = (_currentState == DoorState.Kicked) ? kickSpeed : swingSpeed;
                transform.rotation = Quaternion.Slerp(transform.rotation, _targetRotation, Time.deltaTime * speed);
            }
        }

        if (_needsStructuralCheck && !_isDestroyed)
        {
            CheckFloatingChunks(_lastHitDirection, _lastHitPoint);
            CheckZoneColliders();
            _needsStructuralCheck = false;
        }
    }

    public void Interact()
    {
        if (_isDestroyed) return;

        if (doorType == DoorType.SlideUp)
        {
            _currentState = (_currentState == DoorState.Closed) ? DoorState.Open : DoorState.Closed;
            _targetPosition = (_currentState == DoorState.Open) ? _closedPosition + openOffset : _closedPosition;
            if (doorSound != null) _audioSource.PlayOneShot(doorSound);
            return;
        }

        Vector3 playerPos = Camera.main.transform.position;
        Vector3 localPlayerPos = transform.InverseTransformPoint(playerPos);

        if (_currentState == DoorState.Closed)
        {
            _currentDirMultiplier = (localPlayerPos.z > 0) ? 1f : -1f;
        }

        Ray ray = new Ray(playerPos, Camera.main.transform.forward);
        bool hitFound = false;
        Vector3 localHit = Vector3.zero;

        foreach (var col in GetComponents<Collider>())
        {
            if (col.Raycast(ray, out RaycastHit hit, 5f))
            {
                localHit = transform.InverseTransformPoint(hit.point);
                hitFound = true;
                break;
            }
        }

        if (hitFound)
        {
            float normX = localHit.x / doorWidth;
            float normY = (localHit.y + doorHeight / 2f) / doorHeight;

            if (normY < 0.25f)
            {
                _currentState = DoorState.Kicked;
                _targetRotation = _closedRotation * Quaternion.Euler(0, kickedAngle * _currentDirMultiplier, 0);
                if (kickSound != null) _audioSource.PlayOneShot(kickSound);
            }
            else if (normY > 0.45f && normY < 0.55f && normX > 0.7f)
            {
                _currentState = (_currentState == DoorState.Peek) ? DoorState.Closed : DoorState.Peek;
                _targetRotation = (_currentState == DoorState.Peek) ? _closedRotation * Quaternion.Euler(0, peekAngle * _currentDirMultiplier, 0) : _closedRotation;
                if (doorSound != null) _audioSource.PlayOneShot(doorSound);
            }
            else
            {
                ToggleSwingDoor();
            }
        }
        else ToggleSwingDoor();
    }

    void ToggleSwingDoor()
    {
        if (_currentState == DoorState.Open || _currentState == DoorState.Kicked) _currentState = DoorState.Closed;
        else _currentState = DoorState.Open;

        _targetRotation = (_currentState == DoorState.Open) ? _closedRotation * Quaternion.Euler(0, openAngle * _currentDirMultiplier, 0) : _closedRotation;
        if (doorSound != null) _audioSource.PlayOneShot(doorSound);
    }

    void GenerateHandle()
    {
        int hx = gridWidth - 2;
        int hy = gridHeight / 2;
        for (int zDir = -1; zDir <= 1; zDir += 2)
        {
            GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(handle.GetComponent<BoxCollider>());

            MeshRenderer mr = handle.GetComponent<MeshRenderer>();
            if (handleMaterial != null) mr.sharedMaterial = handleMaterial;
            else if (cubeMaterial != null) mr.sharedMaterial = cubeMaterial;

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
        DestroyImmediate(shadowCaster.GetComponent<BoxCollider>());

        shadowCaster.transform.SetParent(transform);
        shadowCaster.transform.localPosition = new Vector3(doorWidth / 2f, 0, 0);
        shadowCaster.transform.localScale = new Vector3(doorWidth, doorHeight, doorThickness);
        MeshRenderer smr = shadowCaster.GetComponent<MeshRenderer>();
        smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
    }

    void GenerateDoor()
    {
        _cubes = new GameObject[gridWidth, gridHeight];
        _indentStatus = new int[gridWidth, gridHeight];
        float cellW = doorWidth / gridWidth;
        float cellH = doorHeight / gridHeight;

        _templateCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        DestroyImmediate(_templateCube.GetComponent<BoxCollider>());

        MeshRenderer templateMr = _templateCube.GetComponent<MeshRenderer>();
        if (cubeMaterial != null) templateMr.sharedMaterial = cubeMaterial;

        templateMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        templateMr.receiveShadows = false;
        _templateCube.SetActive(false);

        for (int x = 0; x < gridWidth; x++)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                GameObject cube = Instantiate(_templateCube, transform);
                cube.SetActive(true);
                cube.transform.localScale = new Vector3(cellW, cellH, doorThickness);
                cube.transform.localPosition = new Vector3((x * cellW) + (cellW / 2f), (y * cellH) - (doorHeight / 2f) + (cellH / 2f), 0f);
                _cubes[x, y] = cube;
            }
        }
    }

    void SpawnFakeDebris(Vector3 hitPoint, Vector3 hitDirection, string weaponType)
    {
        if (_templateCube == null) return;

        int count = weaponType == "shotgun" ? 6 : (weaponType == "sniper" ? 8 : 3);

        for (int i = 0; i < count; i++)
        {
            Vector3 randomOffset = Random.insideUnitSphere * 0.1f;
            GameObject fake = Instantiate(_templateCube, hitPoint + randomOffset, Random.rotation);
            fake.SetActive(true);

            float scaleBase = (doorWidth / gridWidth) * Random.Range(0.4f, 0.9f);
            fake.transform.localScale = new Vector3(scaleBase, scaleBase, doorThickness * 0.5f);

            BoxCollider col = fake.AddComponent<BoxCollider>();
            Rigidbody rb = fake.AddComponent<Rigidbody>();

            rb.mass = 0.05f;
            rb.drag = 0.1f;
            rb.angularDrag = 0.2f;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

            float push = Random.Range(1f, 4f);
            float explosion = Random.Range(5f, 15f);

            float dirMult = (Random.value > 0.4f) ? 1f : -0.8f; 
            Vector3 finalPush = (hitDirection * (push * dirMult)) + (Vector3.up * Random.Range(1f, 2.5f));

            rb.AddForce(finalPush, ForceMode.Impulse);
            rb.AddExplosionForce(explosion, hitPoint + hitDirection * 0.05f, 1.5f, 0.2f, ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere * push, ForceMode.Impulse);

            Destroy(fake, Random.Range(1.5f, 3f));
        }
    }

    public void TakeDamage(Vector3 hitPoint, Vector3 hitDirection, string weaponType)
    {
        if (weaponType == "melee" || weaponType == "throwable") return;

        float dotProduct = Vector3.Dot(transform.forward, hitDirection);
        _currentPushZ = (dotProduct > 0) ? indentDepth : -indentDepth;

        float angleFactor = Mathf.Abs(dotProduct);

        Vector3 localHit = transform.InverseTransformPoint(hitPoint);
        float normX = localHit.x / doorWidth;
        float normY = (localHit.y + doorHeight / 2f) / doorHeight;

        int hitX = Mathf.Clamp(Mathf.FloorToInt(normX * gridWidth), 0, gridWidth - 1);
        int hitY = Mathf.Clamp(Mathf.FloorToInt(normY * gridHeight), 0, gridHeight - 1);

        if (weaponType == "sniper") HandleSniperHit(hitX, hitY, hitDirection, hitPoint, angleFactor);
        else if (weaponType == "shotgun") HandleShotgunHit(hitX, hitY, hitDirection, hitPoint, angleFactor);
        else HandleRifleHit(hitX, hitY, hitDirection, hitPoint, angleFactor);

        SpawnFakeDebris(hitPoint, hitDirection, weaponType);

        _lastHitDirection = hitDirection;
        _lastHitPoint = hitPoint;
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

    void HandleRifleHit(int hitX, int hitY, Vector3 hitDirection, Vector3 worldHitPoint, float angleFactor)
    {
        Vector2Int currentHit = new Vector2Int(hitX, hitY);
        IndentArea(hitX, hitY, rifleImpactRadius);

        List<Vector2Int> bestCluster = null;
        float minDist = maxLineDistanceCells * Mathf.Clamp(angleFactor + 0.3f, 0.4f, 1f);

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

            int requiredHits = angleFactor < 0.3f ? hitsToBreak + 3 : hitsToBreak;

            if (bestCluster.Count >= requiredHits)
            {
                GameObject chunk = StartChunk();
                BreakPolygon(bestCluster, chunk);
                EndChunk(chunk, hitDirection, worldHitPoint, "rifle");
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

    void HandleShotgunHit(int hitX, int hitY, Vector3 hitDirection, Vector3 worldHitPoint, float angleFactor)
    {
        int numChunks = 7;
        GameObject[] chunks = new GameObject[numChunks];
        for (int i = 0; i < numChunks; i++) chunks[i] = StartChunk();

        bool brokeSomething = false;
        float effRadius = shotgunRadius * Mathf.Clamp(angleFactor + 0.2f, 0.5f, 1f);

        for (int x = hitX - shotgunRadius; x <= hitX + shotgunRadius; x++)
        {
            for (int y = hitY - shotgunRadius; y <= hitY + shotgunRadius; y++)
            {
                if (x < 0 || x >= gridWidth || y < 0 || y >= gridHeight) continue;

                float distSq = (x - hitX) * (x - hitX) + (y - hitY) * (y - hitY);
                if (distSq > effRadius * effRadius) continue;

                if (_indentStatus[x, y] == 1)
                {
                    int chunkIdx = (Random.value > 0.3f)
                        ? ((x > hitX ? 1 : 0) + (y > hitY ? 2 : 0))
                        : Random.Range(4, numChunks);

                    BreakCube(x, y, chunks[chunkIdx]);
                    brokeSomething = true;
                }
                else if (_indentStatus[x, y] == 0) IndentCube(x, y);
            }
        }

        foreach (var chunk in chunks) EndChunk(chunk, hitDirection, worldHitPoint, "shotgun");
        if (brokeSomething) PlayBreakEffect(worldHitPoint);
    }

    void HandleSniperHit(int hitX, int hitY, Vector3 hitDirection, Vector3 worldHitPoint, float angleFactor)
    {
        int numChunks = 8;
        GameObject[] chunks = new GameObject[numChunks];
        for (int i = 0; i < numChunks; i++) chunks[i] = StartChunk();

        bool brokeSomething = false;

        float effBreak = sniperBreakRadius * Mathf.Clamp(angleFactor + 0.3f, 0.5f, 1f);
        float effIndent = sniperIndentRadius * Mathf.Clamp(angleFactor + 0.3f, 0.5f, 1f);
        int checkRadius = Mathf.CeilToInt(effIndent) + 2;

        for (int x = hitX - checkRadius; x <= hitX + checkRadius; x++)
        {
            for (int y = hitY - checkRadius; y <= hitY + checkRadius; y++)
            {
                if (x < 0 || x >= gridWidth || y < 0 || y >= gridHeight) continue;

                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(hitX, hitY));
                float jaggedLimit = effBreak + Random.Range(-1.5f, 1.5f);

                if (dist <= jaggedLimit)
                {
                    int chunkIdx = (Random.value > 0.3f)
                        ? ((x > hitX ? 1 : 0) + (y > hitY ? 2 : 0))
                        : Random.Range(4, numChunks);

                    BreakCube(x, y, chunks[chunkIdx]);
                    brokeSomething = true;
                }
                else if (dist <= effIndent)
                {
                    IndentCube(x, y);
                }
            }
        }

        foreach (var chunk in chunks) EndChunk(chunk, hitDirection, worldHitPoint, "sniper");
        if (brokeSomething) PlayBreakEffect(worldHitPoint);
    }

    void EndChunk(GameObject chunk, Vector3 hitDirection, Vector3 hitPoint, string weaponType)
    {
        int childCount = chunk.transform.childCount;
        if (childCount == 0) { Destroy(chunk); return; }

        Bounds bounds = new Bounds(chunk.transform.GetChild(0).localPosition, Vector3.zero);
        for (int i = 0; i < childCount; i++) bounds.Encapsulate(chunk.transform.GetChild(i).localPosition);

        BoxCollider chunkCollider = chunk.AddComponent<BoxCollider>();
        chunkCollider.center = bounds.center;
        chunkCollider.size = bounds.size;

        Rigidbody rb = chunk.AddComponent<Rigidbody>();

        rb.mass = Mathf.Clamp(childCount * 0.05f, 0.1f, 2f);

        rb.drag = 0.1f;
        rb.angularDrag = 0.1f;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        float pushForce = 2f;
        float explosionForce = 8f;
        float explosionRadius = 2f;

        if (weaponType == "shotgun")
        {
            pushForce = 4f;
            explosionForce = 15f;
            explosionRadius = 3f;
        }
        else if (weaponType == "sniper")
        {
            pushForce = 6f;
            explosionForce = 25f;
            explosionRadius = 4f;
        }
        else if (weaponType == "gravity")
        {
            pushForce = 0.5f;
            explosionForce = 2f;
            explosionRadius = 1f;
        }

        float directionMultiplier = (Random.value > 0.2f) ? 1f : -0.5f;
        Vector3 explosionCenter = hitPoint + hitDirection * 0.1f;
        Vector3 finalPush = (hitDirection * (pushForce * directionMultiplier)) + (Vector3.up * 1.5f);

        rb.AddForce(finalPush, ForceMode.Impulse);
        rb.AddExplosionForce(explosionForce, explosionCenter, explosionRadius, 0.5f, ForceMode.Impulse);
        rb.AddTorque(Random.insideUnitSphere * pushForce, ForceMode.Impulse);

        Destroy(chunk, chunkLifetime);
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

    void BreakPolygon(List<Vector2Int> points, GameObject chunk)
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

    void CheckFloatingChunks(Vector3 hitDirection, Vector3 hitPoint)
    {
        System.Array.Clear(_visited, 0, _visited.Length);
        _queue.Clear();
        for (int x = 0; x < gridWidth; x++)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                if (_indentStatus[x, y] != 2)
                {
                    bool isAnchor = false;
                    if (doorType == DoorType.SlideUp)
                    {
                        if (x == 0 || x == gridWidth - 1 || y == 0 || y == gridHeight - 1) isAnchor = true;
                    }
                    else
                    {
                        if (x == 0) isAnchor = true;
                    }

                    if (isAnchor)
                    {
                        _queue.Enqueue(new Vector2Int(x, y));
                        _visited[x, y] = true;
                    }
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
            EndChunk(floatingChunk, hitDirection, hitPoint, "gravity");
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