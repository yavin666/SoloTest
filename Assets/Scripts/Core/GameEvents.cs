using System;
using UnityEngine;

namespace MRMatchBlaster.Core
{
    /// <summary>
    /// 游戏事件系统定义
    /// </summary>
    public static class GameEvents
    {
        // 游戏状态事件
        public static event Action<GameState> OnGameStateChanged;
        public static event Action OnGameStarted;
        public static event Action OnGamePaused;
        public static event Action OnGameResumed;
        public static event Action<int> OnGameOver; // 传递最终分数
        
        // 分数事件
        public static event Action<int> OnScoreChanged; // 传递新分数
        public static event Action<int> OnScoreAdded; // 传递增加的分数
        
        // 匹配和消除事件
        public static event Action<Vector3> OnShapeHit; // 传递碰撞位置
        public static event Action<int> OnShapesMatched; // 传递匹配数量
        public static event Action<GameObject, Vector3> OnShapeMatched; // 传递匹配的物体和位置
        public static event Action<GameObject[]> OnShapesDestroyed; // 传递被销毁的物体数组
        public static event Action<GameObject> OnShapeDestroyed; // 传递单个被销毁的物体
        
        // 发射事件
        public static event Action<Vector3, Vector3> OnProjectileFired; // 传递发射位置和方向
        public static event Action<GameObject> OnProjectileHit; // 传递被击中的物体
        
        // UI事件
        public static event Action<string> OnUIStateChanged; // 传递UI状态名称
        
        // 事件触发方法
        public static void TriggerGameStateChanged(GameState newState)
        {
            OnGameStateChanged?.Invoke(newState);
        }
        
        public static void TriggerGameStarted()
        {
            OnGameStarted?.Invoke();
        }
        
        public static void TriggerGamePaused()
        {
            OnGamePaused?.Invoke();
        }
        
        public static void TriggerGameResumed()
        {
            OnGameResumed?.Invoke();
        }
        
        public static void TriggerGameOver(int finalScore)
        {
            OnGameOver?.Invoke(finalScore);
        }
        
        public static void TriggerScoreChanged(int newScore)
        {
            OnScoreChanged?.Invoke(newScore);
        }
        
        public static void TriggerScoreAdded(int addedScore)
        {
            OnScoreAdded?.Invoke(addedScore);
        }
        
        public static void TriggerShapeHit(Vector3 hitPosition)
        {
            OnShapeHit?.Invoke(hitPosition);
        }
        
        public static void TriggerShapesMatched(int matchCount)
        {
            OnShapesMatched?.Invoke(matchCount);
        }
        
        public static void TriggerShapeMatched(GameObject shape, Vector3 position)
        {
            OnShapeMatched?.Invoke(shape, position);
        }
        
        public static void TriggerShapeDestroyed(GameObject destroyedShape)
        {
            OnShapeDestroyed?.Invoke(destroyedShape);
        }
        
        public static void TriggerShapesDestroyed(GameObject[] destroyedShapes)
        {
            OnShapesDestroyed?.Invoke(destroyedShapes);
        }
        
        public static void TriggerProjectileFired(Vector3 position, Vector3 direction)
        {
            OnProjectileFired?.Invoke(position, direction);
        }
        
        public static void TriggerProjectileHit(GameObject hitObject)
        {
            OnProjectileHit?.Invoke(hitObject);
        }
        
        public static void TriggerUIStateChanged(string uiState)
        {
            OnUIStateChanged?.Invoke(uiState);
        }
        
        /// <summary>
        /// 清除所有事件订阅（用于场景切换时清理）
        /// </summary>
        public static void ClearAllEvents()
        {
            OnGameStateChanged = null;
            OnGameStarted = null;
            OnGamePaused = null;
            OnGameResumed = null;
            OnGameOver = null;
            OnScoreChanged = null;
            OnScoreAdded = null;
            OnShapeHit = null;
            OnShapesMatched = null;
            OnShapeMatched = null;
            OnShapesDestroyed = null;
            OnShapeDestroyed = null;
            OnProjectileFired = null;
            OnProjectileHit = null;
            OnUIStateChanged = null;
        }
    }
    
    /// <summary>
    /// 游戏状态枚举
    /// </summary>
    public enum GameState
    {
        Initializing,  // 初始化场景与资源
        Ready,         // 等待开始
        Playing,       // 启用输入 + 生成物体 + 匹配检测
        GameOver       // 禁用输入，显示最终分数
    }
}