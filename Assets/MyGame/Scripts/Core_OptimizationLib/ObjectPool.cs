using System.Collections.Generic;
using UnityEngine;

namespace MyGame.Optimization
{
    public class ObjectPool : MonoBehaviour
    {
        public static ObjectPool Instance { get; private set; }

        [System.Serializable]
        public struct PoolConfig
        {
            public string poolName;
            public GameObject prefab;
            public int initialSize;
        }

        [Header("Предустановленные пулы (Инспектор)")]
        [SerializeField] private List<PoolConfig> prewarmedPools = new List<PoolConfig>();

        private readonly Dictionary<GameObject, Queue<GameObject>> _poolDictionary = new Dictionary<GameObject, Queue<GameObject>>();
        private readonly Dictionary<GameObject, GameObject> _instanceToPrefabMap = new Dictionary<GameObject, GameObject>();

        private Transform _poolParent;

        private void Awake()
        {

            transform.SetParent(null); 
            DontDestroyOnLoad(gameObject);

            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            _poolParent = new GameObject("--- OBJECT POOL CONTAINER ---").transform;
            _poolParent.SetParent(transform);

            InitPrewarmedPools();
        }

        private void InitPrewarmedPools()
        {
            foreach (var pool in prewarmedPools)
            {
                if (pool.prefab == null) continue;
                CreatePool(pool.prefab, pool.initialSize);
            }
        }

        public void CreatePool(GameObject prefab, int initialSize)
        {
            if (prefab == null) return;

            if (!_poolDictionary.ContainsKey(prefab))
            {
                _poolDictionary[prefab] = new Queue<GameObject>();
            }

            for (int i = 0; i < initialSize; i++)
            {
                GameObject obj = CreateNewInstance(prefab);
                obj.SetActive(false);
                _poolDictionary[prefab].Enqueue(obj);
            }
        }

        public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if (prefab == null)
            {
                Debug.LogError("[ObjectPool] Попытка заспавнить пустой префаб (Null)!");
                return null;
            }

            if (!_poolDictionary.ContainsKey(prefab))
            {
                CreatePool(prefab, 5);
            }

            Queue<GameObject> objectQueue = _poolDictionary[prefab];
            GameObject objToSpawn;

            if (objectQueue.Count > 0)
            {
                objToSpawn = objectQueue.Dequeue();
            }
            else
            {
                objToSpawn = CreateNewInstance(prefab);
            }

            objToSpawn.transform.position = position;
            objToSpawn.transform.rotation = rotation;
            objToSpawn.SetActive(true);

            return objToSpawn;
        }

        public void Despawn(GameObject instance)
        {
            if (instance == null) return;

            if (!_instanceToPrefabMap.TryGetValue(instance, out GameObject prefab))
            {
                Debug.LogWarning($"[ObjectPool] Объект '{instance.name}' не зарегистирован в пуле. Уничтожаем через стандартный Destroy.");
                Destroy(instance);
                return;
            }

            instance.SetActive(false);
            instance.transform.SetParent(_poolParent);
            _poolDictionary[prefab].Enqueue(instance);
        }

        private GameObject CreateNewInstance(GameObject prefab)
        {
            GameObject obj = Instantiate(prefab, _poolParent);
            _instanceToPrefabMap[obj] = prefab;
            return obj;
        }
    }
}