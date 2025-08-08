using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using MRMatchBlaster.Core;
using MRMatchBlaster.Data;

namespace MRMatchBlaster.Systems
{
    /// <summary>
    /// 形状生成器 - 负责生成和管理漂浮的几何体
    /// </summary>
    public class ShapeSpawner : MonoBehaviour
    {
        [Header("生成配置")]
        [SerializeField] private ShapeConfig shapeConfig;          // 形状配置
        [SerializeField] private int initialShapeCount = 20;       // 初始形状数量
        [SerializeField] private int maxShapeCount = 30;           // 最大形状数量
        [SerializeField] private float spawnInterval = 2f;         // 生成间隔
        [SerializeField] private bool autoSpawn = true;            // 是否自动生成
        
        [Header("生成区域")]
        [SerializeField] private Vector3 spawnAreaCenter = Vector3.zero;   // 生成区域中心
        [SerializeField] private Vector3 spawnAreaSize = new Vector3(10f, 5f, 10f); // 生成区域大小
        [SerializeField] private float minDistanceFromPlayer = 3f; // 距离玩家最小距离
        
        [Header("物理属性")]
        [SerializeField] private float floatForce = 2f;            // 漂浮力度
        [SerializeField] private float randomForceRange = 1f;      // 随机力度范围
        [SerializeField] private bool enableGravity = false;       // 是否启用重力
        
        [Header("对象池配置")]
        [SerializeField] private int poolSize = 50;                // 对象池大小
        [SerializeField] private Transform poolParent;             // 对象池父物体
        
        // 对象池
        private Dictionary<ShapeType, Queue<GameObject>> shapePools;
        private List<GameObject> activeShapes;
        private Coroutine spawnCoroutine;
        
        // 组件引用
        private Camera playerCamera;
        
        #region Unity生命周期
        
        private void Awake()
        {
            InitializeObjectPools();
            activeShapes = new List<GameObject>();
            
            // 获取主摄像机
            playerCamera = Camera.main;
            if (playerCamera == null)
                playerCamera = FindObjectOfType<Camera>();
        }
        
        private void Start()
        {
            // 创建对象池父物体
            if (poolParent == null)
            {
                GameObject poolContainer = new GameObject("ShapePool");
                poolParent = poolContainer.transform;
                poolParent.SetParent(transform);
            }
            
            // 生成初始形状
            StartCoroutine(SpawnInitialShapes());
        }
        
        private void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
            GameEvents.OnShapesDestroyed += HandleShapesDestroyed;
        }
        
        private void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            GameEvents.OnShapesDestroyed -= HandleShapesDestroyed;
            
            if (spawnCoroutine != null)
            {
                StopCoroutine(spawnCoroutine);
            }
        }
        
        private void OnDrawGizmosSelected()
        {
            // 绘制生成区域
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(spawnAreaCenter, spawnAreaSize);
            
            // 绘制玩家安全区域
            if (playerCamera != null)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(playerCamera.transform.position, minDistanceFromPlayer);
            }
        }
        
        #endregion
        
        #region 对象池管理
        
        /// <summary>
        /// 初始化对象池
        /// </summary>
        private void InitializeObjectPools()
        {
            shapePools = new Dictionary<ShapeType, Queue<GameObject>>();
            
            // 为每种形状类型创建对象池
            foreach (ShapeType shapeType in System.Enum.GetValues(typeof(ShapeType)))
            {
                shapePools[shapeType] = new Queue<GameObject>();
                
                // 预创建对象
                for (int i = 0; i < poolSize / 3; i++)
                {
                    GameObject prefab = shapeConfig.GetPrefab(shapeType);
                    if (prefab != null)
                    {
                        GameObject pooledObject = CreatePooledShape(prefab, shapeType);
                        shapePools[shapeType].Enqueue(pooledObject);
                    }
                }
            }
            
            Debug.Log($"[ShapeSpawner] 对象池初始化完成，总计: {GetTotalPooledObjects()} 个对象");
        }
        
        /// <summary>
        /// 创建池化的形状对象
        /// </summary>
        private GameObject CreatePooledShape(GameObject prefab, ShapeType shapeType)
        {
            GameObject obj = Instantiate(prefab, poolParent);
            obj.name = $"Pooled_{shapeType}";
            obj.SetActive(false);
            
            // 确保有必要的组件
            if (obj.GetComponent<Rigidbody>() == null)
                obj.AddComponent<Rigidbody>();
            
            if (obj.GetComponent<Collider>() == null)
            {
                // 根据形状类型添加合适的碰撞体
                switch (shapeType)
                {
                    case ShapeType.Cube:
                        obj.AddComponent<BoxCollider>();
                        break;
                    case ShapeType.Sphere:
                        obj.AddComponent<SphereCollider>();
                        break;
                    case ShapeType.Triangle:
                        obj.AddComponent<MeshCollider>();
                        break;
                }
            }
            
            // 添加HitHandler组件
            if (obj.GetComponent<HitHandler>() == null)
                obj.AddComponent<HitHandler>();
            
            return obj;
        }
        
        /// <summary>
        /// 从对象池获取形状
        /// </summary>
        private GameObject GetPooledShape(ShapeType shapeType)
        {
            if (shapePools[shapeType].Count > 0)
            {
                return shapePools[shapeType].Dequeue();
            }
            
            // 如果池中没有可用对象，创建新的
            GameObject prefab = shapeConfig.GetPrefab(shapeType);
            if (prefab != null)
            {
                return CreatePooledShape(prefab, shapeType);
            }
            
            return null;
        }
        
        /// <summary>
        /// 将形状返回对象池
        /// </summary>
        private void ReturnToPool(GameObject shape, ShapeType shapeType)
        {
            if (shape != null)
            {
                shape.SetActive(false);
                shape.transform.SetParent(poolParent);
                shapePools[shapeType].Enqueue(shape);
                activeShapes.Remove(shape);
            }
        }
        
        /// <summary>
        /// 获取对象池中的总对象数
        /// </summary>
        private int GetTotalPooledObjects()
        {
            int total = 0;
            foreach (var pool in shapePools.Values)
            {
                total += pool.Count;
            }
            return total;
        }
        
        #endregion
        
        #region 形状生成
        
        /// <summary>
        /// 生成初始形状
        /// </summary>
        private IEnumerator SpawnInitialShapes()
        {
            Debug.Log($"[ShapeSpawner] 开始生成 {initialShapeCount} 个初始形状");
            
            for (int i = 0; i < initialShapeCount; i++)
            {
                SpawnRandomShape();
                yield return new WaitForSeconds(0.1f); // 避免同时生成造成性能问题
            }
            
            Debug.Log($"[ShapeSpawner] 初始形状生成完成，当前活跃形状: {activeShapes.Count}");
        }
        
        /// <summary>
        /// 开始自动生成
        /// </summary>
        private void StartAutoSpawn()
        {
            if (autoSpawn && spawnCoroutine == null)
            {
                spawnCoroutine = StartCoroutine(AutoSpawnCoroutine());
                Debug.Log("[ShapeSpawner] 开始自动生成形状");
            }
        }
        
        /// <summary>
        /// 停止自动生成
        /// </summary>
        private void StopAutoSpawn()
        {
            if (spawnCoroutine != null)
            {
                StopCoroutine(spawnCoroutine);
                spawnCoroutine = null;
                Debug.Log("[ShapeSpawner] 停止自动生成形状");
            }
        }
        
        /// <summary>
        /// 自动生成协程
        /// </summary>
        private IEnumerator AutoSpawnCoroutine()
        {
            while (true)
            {
                yield return new WaitForSeconds(spawnInterval);
                
                if (activeShapes.Count < maxShapeCount)
                {
                    SpawnRandomShape();
                }
            }
        }
        
        /// <summary>
        /// 生成随机形状
        /// </summary>
        public GameObject SpawnRandomShape()
        {
            ShapeData randomShapeData = ShapeData.CreateRandom();
            Vector3 spawnPosition = GetRandomSpawnPosition();
            return SpawnShape(randomShapeData, spawnPosition);
        }
        
        /// <summary>
        /// 在指定位置生成形状
        /// </summary>
        public GameObject SpawnShape(ShapeData shapeData, Vector3 position)
        {
            GameObject shape = GetPooledShape(shapeData.shapeType);
            if (shape == null)
            {
                Debug.LogWarning($"[ShapeSpawner] 无法获取形状: {shapeData.shapeType}");
                return null;
            }
            
            // 设置位置和旋转
            shape.transform.position = position;
            shape.transform.rotation = Random.rotation;
            shape.transform.localScale = Vector3.one * shapeData.scale;
            
            // 设置材质和颜色
            Renderer renderer = shape.GetComponent<Renderer>();
            if (renderer != null)
            {
                Material material = shapeConfig.GetMaterial(shapeData.colorID);
                if (material != null)
                {
                    renderer.material = material;
                }
                else
                {
                    renderer.material.color = ShapeData.GetColorValue(shapeData.colorID);
                }
            }
            
            // 设置标签
            shape.tag = shapeData.matchTag;
            
            // 设置物理属性
            Rigidbody rb = shape.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.mass = shapeData.mass;
                rb.useGravity = enableGravity;
                rb.linearDamping = 0.5f;
                rb.angularDamping = 0.5f;
                
                // 添加随机漂浮力
                Vector3 randomForce = new Vector3(
                    Random.Range(-randomForceRange, randomForceRange),
                    floatForce,
                    Random.Range(-randomForceRange, randomForceRange)
                );
                rb.AddForce(randomForce, ForceMode.Impulse);
            }
            
            // 设置HitHandler的形状数据
            HitHandler hitHandler = shape.GetComponent<HitHandler>();
            if (hitHandler != null)
            {
                hitHandler.SetShapeData(shapeData);
            }
            
            shape.SetActive(true);
            activeShapes.Add(shape);
            
            Debug.Log($"[ShapeSpawner] 生成形状: {shapeData.GetDisplayName()} 在位置 {position}");
            return shape;
        }
        
        /// <summary>
        /// 获取随机生成位置
        /// </summary>
        private Vector3 GetRandomSpawnPosition()
        {
            Vector3 randomPosition;
            int attempts = 0;
            const int maxAttempts = 10;
            
            do
            {
                randomPosition = spawnAreaCenter + new Vector3(
                    Random.Range(-spawnAreaSize.x / 2, spawnAreaSize.x / 2),
                    Random.Range(-spawnAreaSize.y / 2, spawnAreaSize.y / 2),
                    Random.Range(-spawnAreaSize.z / 2, spawnAreaSize.z / 2)
                );
                attempts++;
            }
            while (IsPositionTooCloseToPlayer(randomPosition) && attempts < maxAttempts);
            
            return randomPosition;
        }
        
        /// <summary>
        /// 检查位置是否距离玩家太近
        /// </summary>
        private bool IsPositionTooCloseToPlayer(Vector3 position)
        {
            if (playerCamera == null) return false;
            
            float distance = Vector3.Distance(position, playerCamera.transform.position);
            return distance < minDistanceFromPlayer;
        }
        
        #endregion
        
        #region 形状管理
        
        /// <summary>
        /// 销毁形状
        /// </summary>
        public void DestroyShape(GameObject shape)
        {
            if (shape == null || !activeShapes.Contains(shape)) return;
            
            // 获取形状类型
            HitHandler hitHandler = shape.GetComponent<HitHandler>();
            ShapeType shapeType = ShapeType.Cube; // 默认值
            
            ShapeComponent shapeComponent = shape.GetComponent<ShapeComponent>();
            if (shapeComponent != null && shapeComponent.shapeData != null)
            {
                shapeType = shapeComponent.shapeData.shapeType;
            }
            
            // 返回对象池
            ReturnToPool(shape, shapeType);
        }
        
        /// <summary>
        /// 销毁多个形状
        /// </summary>
        public void DestroyShapes(GameObject[] shapes)
        {
            if (shapes == null) return;
            
            foreach (GameObject shape in shapes)
            {
                DestroyShape(shape);
            }
        }
        
        /// <summary>
        /// 清除所有活跃形状
        /// </summary>
        public void ClearAllShapes()
        {
            GameObject[] shapesToClear = activeShapes.ToArray();
            foreach (GameObject shape in shapesToClear)
            {
                DestroyShape(shape);
            }
            
            Debug.Log("[ShapeSpawner] 清除所有形状");
        }
        
        /// <summary>
        /// 获取活跃形状数量
        /// </summary>
        public int GetActiveShapeCount()
        {
            return activeShapes.Count;
        }
        
        /// <summary>
        /// 获取所有活跃形状
        /// </summary>
        public List<GameObject> GetActiveShapes()
        {
            return new List<GameObject>(activeShapes);
        }
        
        #endregion
        
        #region 事件处理
        
        /// <summary>
        /// 处理游戏状态改变
        /// </summary>
        private void HandleGameStateChanged(GameState newState)
        {
            switch (newState)
            {
                case GameState.Playing:
                    StartAutoSpawn();
                    break;
                case GameState.GameOver:
                case GameState.Ready:
                    StopAutoSpawn();
                    break;
                case GameState.Initializing:
                    ClearAllShapes();
                    break;
            }
        }
        
        /// <summary>
        /// 处理形状销毁事件
        /// </summary>
        private void HandleShapesDestroyed(GameObject[] destroyedShapes)
        {
            DestroyShapes(destroyedShapes);
        }
        
        #endregion
        
        #region 公共方法
        
        /// <summary>
        /// 设置生成区域
        /// </summary>
        public void SetSpawnArea(Vector3 center, Vector3 size)
        {
            spawnAreaCenter = center;
            spawnAreaSize = size;
        }
        
        /// <summary>
        /// 设置生成间隔
        /// </summary>
        public void SetSpawnInterval(float interval)
        {
            spawnInterval = Mathf.Max(0.1f, interval);
        }
        
        /// <summary>
        /// 设置最大形状数量
        /// </summary>
        public void SetMaxShapeCount(int count)
        {
            maxShapeCount = Mathf.Max(1, count);
        }
        
        #endregion
    }
}