using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using MRMatchBlaster.Core;
using MRMatchBlaster.Data;

namespace MRMatchBlaster.Systems
{
    /// <summary>
    /// 匹配系统 - 处理三消匹配检测和消除逻辑
    /// </summary>
    public class MatchSystem : MonoBehaviour
    {
        [Header("匹配配置")]
        [SerializeField] private float matchRadius = 1.5f;         // 匹配检测半径
        [SerializeField] private int minMatchCount = 3;            // 最小匹配数量
        [SerializeField] private LayerMask shapeLayerMask = -1;    // 几何体层级
        [SerializeField] private bool enableChainMatching = true;  // 启用连锁匹配
        [SerializeField] private float chainMatchDelay = 0.5f;     // 连锁匹配延迟
        
        [Header("消除配置")]
        [SerializeField] private float eliminationDelay = 0.2f;    // 消除延迟
        [SerializeField] private bool showMatchPreview = true;     // 显示匹配预览
        [SerializeField] private Color matchPreviewColor = Color.yellow; // 匹配预览颜色
        [SerializeField] private float previewDuration = 1f;       // 预览持续时间
        
        [Header("特效配置")]
        [SerializeField] private GameObject matchEffectPrefab;     // 匹配特效预制件
        [SerializeField] private GameObject eliminationEffectPrefab; // 消除特效预制件
        [SerializeField] private AudioClip matchSound;            // 匹配音效
        [SerializeField] private AudioClip eliminationSound;     // 消除音效
        
        [Header("调试配置")]
        [SerializeField] private bool enableDebugVisualization = true; // 启用调试可视化
        [SerializeField] private bool logMatchDetails = true;      // 记录匹配详情
        
        // 私有变量
        private AudioSource audioSource;
        private List<GameObject> currentMatches = new List<GameObject>();
        private List<GameObject> pendingElimination = new List<GameObject>();
        private bool isProcessingMatches = false;
        private int chainLevel = 0;
        
        // 匹配数据结构
        private Dictionary<string, List<GameObject>> matchGroups = new Dictionary<string, List<GameObject>>();
        private HashSet<GameObject> processedShapes = new HashSet<GameObject>();
        
        #region Unity生命周期
        
        private void Awake()
        {
            // 获取或添加AudioSource
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f; // 2D音效
            }
        }
        
        private void Start()
        {
            // 初始化匹配组字典
            InitializeMatchGroups();
        }
        
        private void OnEnable()
        {
            GameEvents.OnShapeMatched += HandleShapeMatched;
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
        }
        
        private void OnDisable()
        {
            GameEvents.OnShapeMatched -= HandleShapeMatched;
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
        }
        
        #endregion
        
        #region 匹配检测
        
        /// <summary>
        /// 处理几何体匹配事件
        /// </summary>
        private void HandleShapeMatched(GameObject shape, Vector3 position)
        {
            if (isProcessingMatches) return;
            if (shape == null) return;
            
            Debug.Log($"[MatchSystem] 开始检测匹配: {shape.name} 在位置 {position}");
            
            StartCoroutine(ProcessMatchDetection(shape, position));
        }
        
        /// <summary>
        /// 处理匹配检测协程
        /// </summary>
        private IEnumerator ProcessMatchDetection(GameObject triggerShape, Vector3 position)
        {
            isProcessingMatches = true;
            chainLevel = 0;
            
            // 清理之前的匹配数据
            ClearMatchData();
            
            // 检测匹配
            List<GameObject> matches = DetectMatches(triggerShape, position);
            
            if (matches.Count >= minMatchCount)
            {
                // 显示匹配预览
                if (showMatchPreview)
                {
                    ShowMatchPreview(matches);
                    yield return new WaitForSeconds(previewDuration);
                }
                
                // 处理匹配消除
                yield return StartCoroutine(ProcessMatchElimination(matches));
                
                // 检查连锁匹配
                if (enableChainMatching)
                {
                    yield return StartCoroutine(ProcessChainMatching());
                }
            }
            else
            {
                Debug.Log($"[MatchSystem] 未找到足够的匹配 (需要{minMatchCount}个，找到{matches.Count}个)");
            }
            
            isProcessingMatches = false;
        }
        
        /// <summary>
        /// 检测匹配
        /// </summary>
        private List<GameObject> DetectMatches(GameObject triggerShape, Vector3 position)
        {
            List<GameObject> matches = new List<GameObject>();
            ShapeData triggerData = triggerShape.GetComponent<ShapeData>();
            
            if (triggerData == null)
            {
                Debug.LogWarning($"[MatchSystem] 触发几何体没有ShapeData组件: {triggerShape.name}");
                return matches;
            }
            
            // 使用OverlapSphere检测附近的几何体
            Collider[] nearbyColliders = Physics.OverlapSphere(position, matchRadius, shapeLayerMask);
            
            // 筛选匹配的几何体
            foreach (Collider col in nearbyColliders)
            {
                GameObject shape = col.gameObject;
                if (shape == null) continue;
                
                ShapeData shapeData = shape.GetComponent<ShapeData>();
                if (shapeData == null) continue;
                
                // 检查是否匹配
                if (IsShapeMatch(triggerData, shapeData))
                {
                    matches.Add(shape);
                }
            }
            
            if (logMatchDetails)
            {
                Debug.Log($"[MatchSystem] 检测到 {matches.Count} 个匹配的几何体，类型: {triggerData.shapeType}, 颜色: {triggerData.colorID}");
            }
            
            return matches;
        }
        
        /// <summary>
        /// 检查两个几何体是否匹配
        /// </summary>
        private bool IsShapeMatch(ShapeData shape1, ShapeData shape2)
        {
            if (shape1 == null || shape2 == null) return false;
            
            // 检查形状类型和颜色是否匹配
            bool shapeMatch = shape1.shapeType == shape2.shapeType;
            bool colorMatch = shape1.colorID == shape2.colorID;
            
            // 可以根据需要调整匹配规则
            return shapeMatch && colorMatch;
        }
        
        /// <summary>
        /// 使用连通性算法检测匹配组
        /// </summary>
        private List<GameObject> DetectConnectedMatches(GameObject startShape)
        {
            List<GameObject> connectedMatches = new List<GameObject>();
            Queue<GameObject> toProcess = new Queue<GameObject>();
            HashSet<GameObject> visited = new HashSet<GameObject>();
            
            ShapeData startData = startShape.GetComponent<ShapeData>();
            if (startData == null) return connectedMatches;
            
            toProcess.Enqueue(startShape);
            visited.Add(startShape);
            
            while (toProcess.Count > 0)
            {
                GameObject current = toProcess.Dequeue();
                connectedMatches.Add(current);
                
                // 检测附近的连接几何体
                Collider[] nearby = Physics.OverlapSphere(current.transform.position, matchRadius, shapeLayerMask);
                
                foreach (Collider col in nearby)
                {
                    GameObject neighbor = col.gameObject;
                    if (visited.Contains(neighbor)) continue;
                    
                    ShapeData neighborData = neighbor.GetComponent<ShapeData>();
                    if (neighborData == null) continue;
                    
                    if (IsShapeMatch(startData, neighborData))
                    {
                        toProcess.Enqueue(neighbor);
                        visited.Add(neighbor);
                    }
                }
            }
            
            return connectedMatches;
        }
        
        #endregion
        
        #region 匹配消除
        
        /// <summary>
        /// 处理匹配消除
        /// </summary>
        private IEnumerator ProcessMatchElimination(List<GameObject> matches)
        {
            if (matches.Count < minMatchCount) yield break;
            
            chainLevel++;
            
            // 播放匹配音效
            PlayMatchSound();
            
            // 显示匹配特效
            ShowMatchEffects(matches);
            
            // 计算分数
            int score = CalculateMatchScore(matches.Count, chainLevel);
            
            // 触发分数事件
            GameEvents.TriggerScoreChanged(score);
            
            // 等待消除延迟
            yield return new WaitForSeconds(eliminationDelay);
            
            // 消除几何体
            EliminateShapes(matches);
            
            Debug.Log($"[MatchSystem] 消除了 {matches.Count} 个几何体，获得 {score} 分，连锁等级: {chainLevel}");
        }
        
        /// <summary>
        /// 消除几何体
        /// </summary>
        private void EliminateShapes(List<GameObject> shapes)
        {
            foreach (GameObject shape in shapes)
            {
                if (shape == null) continue;
                
                // 显示消除特效
                ShowEliminationEffect(shape.transform.position);
                
                // 触发几何体销毁事件
                GameEvents.TriggerShapeDestroyed(shape);
                
                // 销毁几何体
                Destroy(shape);
            }
            
            // 播放消除音效
            PlayEliminationSound();
        }
        
        /// <summary>
        /// 计算匹配分数
        /// </summary>
        private int CalculateMatchScore(int matchCount, int chainLevel)
        {
            int baseScore = 0;
            
            // 根据匹配数量计算基础分数
            switch (matchCount)
            {
                case 3:
                    baseScore = 100;
                    break;
                case 4:
                    baseScore = 200;
                    break;
                case 5:
                    baseScore = 400;
                    break;
                default:
                    baseScore = 400 + (matchCount - 5) * 100;
                    break;
            }
            
            // 连锁倍数
            float chainMultiplier = 1f + (chainLevel - 1) * 0.5f;
            
            return Mathf.RoundToInt(baseScore * chainMultiplier);
        }
        
        #endregion
        
        #region 连锁匹配
        
        /// <summary>
        /// 处理连锁匹配
        /// </summary>
        private IEnumerator ProcessChainMatching()
        {
            yield return new WaitForSeconds(chainMatchDelay);
            
            // 检查是否有新的匹配产生
            List<GameObject> allShapes = FindAllShapes();
            bool foundNewMatches = false;
            
            foreach (GameObject shape in allShapes)
            {
                if (shape == null || processedShapes.Contains(shape)) continue;
                
                List<GameObject> chainMatches = DetectConnectedMatches(shape);
                
                if (chainMatches.Count >= minMatchCount)
                {
                    foundNewMatches = true;
                    
                    // 标记为已处理
                    foreach (GameObject match in chainMatches)
                    {
                        processedShapes.Add(match);
                    }
                    
                    // 处理连锁消除
                    yield return StartCoroutine(ProcessMatchElimination(chainMatches));
                    
                    break; // 一次只处理一个连锁匹配
                }
            }
            
            // 如果找到新匹配，继续检查连锁
            if (foundNewMatches && enableChainMatching)
            {
                yield return StartCoroutine(ProcessChainMatching());
            }
        }
        
        /// <summary>
        /// 查找所有几何体
        /// </summary>
        private List<GameObject> FindAllShapes()
        {
            List<GameObject> shapes = new List<GameObject>();
            
            // 查找所有带有HitHandler组件的几何体
            HitHandler[] hitHandlers = FindObjectsOfType<HitHandler>();
            
            foreach (HitHandler handler in hitHandlers)
            {
                if (handler.gameObject != null)
                {
                    shapes.Add(handler.gameObject);
                }
            }
            
            return shapes;
        }
        
        #endregion
        
        #region 特效和音效
        
        /// <summary>
        /// 显示匹配预览
        /// </summary>
        private void ShowMatchPreview(List<GameObject> matches)
        {
            foreach (GameObject match in matches)
            {
                if (match == null) continue;
                
                Renderer renderer = match.GetComponent<Renderer>();
                if (renderer != null)
                {
                    StartCoroutine(FlashShape(renderer, matchPreviewColor, previewDuration));
                }
            }
        }
        
        /// <summary>
        /// 几何体闪烁效果
        /// </summary>
        private IEnumerator FlashShape(Renderer renderer, Color flashColor, float duration)
        {
            if (renderer == null) yield break;
            
            Color originalColor = renderer.material.color;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                float t = Mathf.PingPong(elapsed * 4f, 1f);
                renderer.material.color = Color.Lerp(originalColor, flashColor, t);
                
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            renderer.material.color = originalColor;
        }
        
        /// <summary>
        /// 显示匹配特效
        /// </summary>
        private void ShowMatchEffects(List<GameObject> matches)
        {
            if (matchEffectPrefab == null) return;
            
            foreach (GameObject match in matches)
            {
                if (match == null) continue;
                
                GameObject effect = Instantiate(matchEffectPrefab, match.transform.position, Quaternion.identity);
                Destroy(effect, 2f);
            }
        }
        
        /// <summary>
        /// 显示消除特效
        /// </summary>
        private void ShowEliminationEffect(Vector3 position)
        {
            if (eliminationEffectPrefab == null) return;
            
            GameObject effect = Instantiate(eliminationEffectPrefab, position, Quaternion.identity);
            Destroy(effect, 2f);
        }
        
        /// <summary>
        /// 播放匹配音效
        /// </summary>
        private void PlayMatchSound()
        {
            if (audioSource != null && matchSound != null)
            {
                audioSource.PlayOneShot(matchSound);
            }
        }
        
        /// <summary>
        /// 播放消除音效
        /// </summary>
        private void PlayEliminationSound()
        {
            if (audioSource != null && eliminationSound != null)
            {
                audioSource.PlayOneShot(eliminationSound);
            }
        }
        
        #endregion
        
        #region 数据管理
        
        /// <summary>
        /// 初始化匹配组
        /// </summary>
        private void InitializeMatchGroups()
        {
            matchGroups.Clear();
            
            // 为每种形状类型和颜色组合创建匹配组
            foreach (ShapeType shapeType in System.Enum.GetValues(typeof(ShapeType)))
            {
                foreach (ColorID colorID in System.Enum.GetValues(typeof(ColorID)))
                {
                    string key = $"{shapeType}_{colorID}";
                    matchGroups[key] = new List<GameObject>();
                }
            }
        }
        
        /// <summary>
        /// 清理匹配数据
        /// </summary>
        private void ClearMatchData()
        {
            currentMatches.Clear();
            pendingElimination.Clear();
            processedShapes.Clear();
            
            foreach (var group in matchGroups.Values)
            {
                group.Clear();
            }
        }
        
        /// <summary>
        /// 处理游戏状态改变
        /// </summary>
        private void HandleGameStateChanged(GameState newState)
        {
            switch (newState)
            {
                case GameState.GameOver:
                case GameState.Ready:
                    // 停止所有匹配处理
                    StopAllCoroutines();
                    isProcessingMatches = false;
                    ClearMatchData();
                    break;
            }
        }
        
        #endregion
        
        #region 公共方法
        
        /// <summary>
        /// 手动触发匹配检测
        /// </summary>
        public void TriggerMatchDetection(GameObject shape)
        {
            if (shape != null)
            {
                HandleShapeMatched(shape, shape.transform.position);
            }
        }
        
        /// <summary>
        /// 设置匹配半径
        /// </summary>
        public void SetMatchRadius(float radius)
        {
            matchRadius = Mathf.Max(0.5f, radius);
        }
        
        /// <summary>
        /// 设置最小匹配数量
        /// </summary>
        public void SetMinMatchCount(int count)
        {
            minMatchCount = Mathf.Max(2, count);
        }
        
        /// <summary>
        /// 获取当前是否正在处理匹配
        /// </summary>
        public bool IsProcessingMatches()
        {
            return isProcessingMatches;
        }
        
        /// <summary>
        /// 获取当前连锁等级
        /// </summary>
        public int GetChainLevel()
        {
            return chainLevel;
        }
        
        #endregion
        
        #region 调试
        
        private void OnDrawGizmosSelected()
        {
            if (!enableDebugVisualization) return;
            
            // 绘制匹配检测范围
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, matchRadius);
            
            // 绘制当前匹配的几何体
            Gizmos.color = Color.yellow;
            foreach (GameObject match in currentMatches)
            {
                if (match != null)
                {
                    Gizmos.DrawWireCube(match.transform.position, Vector3.one * 0.5f);
                }
            }
        }
        
        #endregion
    }
}