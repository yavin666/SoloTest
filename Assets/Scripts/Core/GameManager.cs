using System.Collections;
using UnityEngine;
using MRMatchBlaster.Core;
using MRMatchBlaster.Data;

namespace MRMatchBlaster.Core
{
    /// <summary>
    /// 游戏管理器 - 控制游戏状态机、分数系统和游戏流程
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [Header("游戏配置")]
        [SerializeField] private int winScore = 100;           // 胜利分数阈值
        [SerializeField] private float gameStartDelay = 1f;    // 游戏开始延迟
        [SerializeField] private bool autoStart = false;       // 是否自动开始
        
        [Header("计分规则")]
        [SerializeField] private int scoreFor3Match = 10;      // 3个匹配的分数
        [SerializeField] private int scoreFor4Match = 20;      // 4个匹配的分数
        [SerializeField] private int scoreFor5PlusMatch = 40;  // 5个以上匹配的分数
        
        // 游戏状态
        private GameState currentState = GameState.Initializing;
        private int currentScore = 0;
        private int totalShapesDestroyed = 0;
        private int totalMatches = 0;
        
        // 单例模式
        public static GameManager Instance { get; private set; }
        
        // 属性访问器
        public GameState CurrentState => currentState;
        public int CurrentScore => currentScore;
        public int WinScore => winScore;
        public int TotalShapesDestroyed => totalShapesDestroyed;
        public int TotalMatches => totalMatches;
        public bool IsPlaying => currentState == GameState.Playing;
        public bool IsGameOver => currentState == GameState.GameOver;
        
        #region Unity生命周期
        
        private void Awake()
        {
            // 单例模式实现
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeGame();
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        private void Start()
        {
            if (autoStart)
            {
                StartCoroutine(AutoStartGame());
            }
        }
        
        private void OnEnable()
        {
            // 订阅事件
            GameEvents.OnShapesMatched += HandleShapesMatched;
            GameEvents.OnShapesDestroyed += HandleShapesDestroyed;
        }
        
        private void OnDisable()
        {
            // 取消订阅事件
            GameEvents.OnShapesMatched -= HandleShapesMatched;
            GameEvents.OnShapesDestroyed -= HandleShapesDestroyed;
        }
        
        #endregion
        
        #region 游戏状态管理
        
        /// <summary>
        /// 初始化游戏
        /// </summary>
        private void InitializeGame()
        {
            Debug.Log("[GameManager] 初始化游戏...");
            
            currentScore = 0;
            totalShapesDestroyed = 0;
            totalMatches = 0;
            
            ChangeState(GameState.Initializing);
            
            // 等待其他系统初始化完成
            StartCoroutine(WaitForInitialization());
        }
        
        /// <summary>
        /// 等待初始化完成
        /// </summary>
        private IEnumerator WaitForInitialization()
        {
            yield return new WaitForSeconds(0.5f);
            ChangeState(GameState.Ready);
        }
        
        /// <summary>
        /// 自动开始游戏
        /// </summary>
        private IEnumerator AutoStartGame()
        {
            yield return new WaitForSeconds(gameStartDelay);
            if (currentState == GameState.Ready)
            {
                StartGame();
            }
        }
        
        /// <summary>
        /// 开始游戏
        /// </summary>
        public void StartGame()
        {
            if (currentState != GameState.Ready)
            {
                Debug.LogWarning("[GameManager] 无法开始游戏，当前状态: " + currentState);
                return;
            }
            
            Debug.Log("[GameManager] 开始游戏!");
            ChangeState(GameState.Playing);
            GameEvents.TriggerGameStarted();
        }
        
        /// <summary>
        /// 暂停游戏
        /// </summary>
        public void PauseGame()
        {
            if (currentState == GameState.Playing)
            {
                Time.timeScale = 0f;
                GameEvents.TriggerGamePaused();
                Debug.Log("[GameManager] 游戏暂停");
            }
        }
        
        /// <summary>
        /// 恢复游戏
        /// </summary>
        public void ResumeGame()
        {
            if (currentState == GameState.Playing)
            {
                Time.timeScale = 1f;
                GameEvents.TriggerGameResumed();
                Debug.Log("[GameManager] 游戏恢复");
            }
        }
        
        /// <summary>
        /// 结束游戏
        /// </summary>
        public void EndGame()
        {
            if (currentState == GameState.Playing)
            {
                Debug.Log($"[GameManager] 游戏结束! 最终分数: {currentScore}");
                ChangeState(GameState.GameOver);
                GameEvents.TriggerGameOver(currentScore);
            }
        }
        
        /// <summary>
        /// 重新开始游戏
        /// </summary>
        public void RestartGame()
        {
            Debug.Log("[GameManager] 重新开始游戏");
            Time.timeScale = 1f;
            InitializeGame();
        }
        
        /// <summary>
        /// 改变游戏状态
        /// </summary>
        private void ChangeState(GameState newState)
        {
            if (currentState == newState) return;
            
            GameState previousState = currentState;
            currentState = newState;
            
            Debug.Log($"[GameManager] 状态改变: {previousState} -> {newState}");
            GameEvents.TriggerGameStateChanged(newState);
        }
        
        #endregion
        
        #region 分数系统
        
        /// <summary>
        /// 添加分数
        /// </summary>
        public void AddScore(int points)
        {
            if (currentState != GameState.Playing) return;
            
            int oldScore = currentScore;
            currentScore += points;
            
            Debug.Log($"[GameManager] 分数增加: +{points}, 总分: {currentScore}");
            
            GameEvents.TriggerScoreAdded(points);
            GameEvents.TriggerScoreChanged(currentScore);
            
            // 检查是否达到胜利条件
            if (currentScore >= winScore)
            {
                EndGame();
            }
        }
        
        /// <summary>
        /// 根据匹配数量计算分数
        /// </summary>
        public int CalculateScore(int matchCount)
        {
            if (matchCount < 3) return 0;
            
            if (matchCount == 3)
                return scoreFor3Match;
            else if (matchCount == 4)
                return scoreFor4Match;
            else
                return scoreFor5PlusMatch;
        }
        
        /// <summary>
        /// 重置分数
        /// </summary>
        public void ResetScore()
        {
            currentScore = 0;
            totalShapesDestroyed = 0;
            totalMatches = 0;
            GameEvents.TriggerScoreChanged(currentScore);
        }
        
        #endregion
        
        #region 事件处理
        
        /// <summary>
        /// 处理形状匹配事件
        /// </summary>
        private void HandleShapesMatched(int matchCount)
        {
            if (currentState != GameState.Playing) return;
            
            totalMatches++;
            int scoreToAdd = CalculateScore(matchCount);
            
            if (scoreToAdd > 0)
            {
                AddScore(scoreToAdd);
                Debug.Log($"[GameManager] 匹配成功! 数量: {matchCount}, 获得分数: {scoreToAdd}");
            }
        }
        
        /// <summary>
        /// 处理形状销毁事件
        /// </summary>
        private void HandleShapesDestroyed(GameObject[] destroyedShapes)
        {
            if (destroyedShapes != null)
            {
                totalShapesDestroyed += destroyedShapes.Length;
                Debug.Log($"[GameManager] 销毁了 {destroyedShapes.Length} 个形状, 总计: {totalShapesDestroyed}");
            }
        }
        
        #endregion
        
        #region 公共方法
        
        /// <summary>
        /// 获取游戏统计信息
        /// </summary>
        public string GetGameStats()
        {
            return $"分数: {currentScore}/{winScore}, 匹配次数: {totalMatches}, 销毁形状: {totalShapesDestroyed}";
        }
        
        /// <summary>
        /// 检查游戏是否可以开始
        /// </summary>
        public bool CanStartGame()
        {
            return currentState == GameState.Ready;
        }
        
        /// <summary>
        /// 检查游戏是否正在进行
        /// </summary>
        public bool IsGameActive()
        {
            return currentState == GameState.Playing;
        }
        
        #endregion
        
        #region 调试方法
        
        [ContextMenu("添加测试分数")]
        private void AddTestScore()
        {
            AddScore(10);
        }
        
        [ContextMenu("强制结束游戏")]
        private void ForceEndGame()
        {
            EndGame();
        }
        
        [ContextMenu("打印游戏状态")]
        private void PrintGameState()
        {
            Debug.Log($"[GameManager] 当前状态: {currentState}, {GetGameStats()}");
        }
        
        #endregion
    }
}