using UnityEngine;
using MRMatchBlaster.Core;
using MRMatchBlaster.Data;

namespace MRMatchBlaster.Systems
{
    /// <summary>
    /// 碰撞处理器 - 处理几何体的碰撞检测和物理交互
    /// </summary>
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(Rigidbody))]
    public class HitHandler : MonoBehaviour
    {
        [Header("碰撞配置")]
        [SerializeField] private bool canBeHit = true;              // 是否可以被击中
        [SerializeField] private bool destroyOnHit = false;        // 击中时是否销毁
        [SerializeField] private float hitForceMultiplier = 1f;    // 击中力度倍数
        [SerializeField] private float minHitVelocity = 0.5f;      // 最小击中速度
        
        [Header("物理配置")]
        [SerializeField] private bool enablePhysicsResponse = true; // 启用物理响应
        [SerializeField] private float bounceForce = 5f;           // 弹跳力度
        [SerializeField] private float dampingFactor = 0.8f;       // 阻尼系数
        [SerializeField] private float stabilityThreshold = 0.1f;  // 稳定性阈值
        
        [Header("效果配置")]
        [SerializeField] private GameObject hitEffectPrefab;       // 击中特效预制件
        [SerializeField] private AudioClip hitSound;              // 击中音效
        [SerializeField] private float effectDuration = 1f;       // 特效持续时间
        [SerializeField] private bool showHitIndicator = true;     // 显示击中指示器
        
        [Header("匹配配置")]
        [SerializeField] private float matchCheckRadius = 1f;     // 匹配检测半径
        [SerializeField] private LayerMask matchLayerMask = -1;   // 匹配检测层级
        [SerializeField] private bool autoTriggerMatch = true;    // 自动触发匹配检测
        
        // 组件引用
        private Rigidbody rb;
        private Collider col;
        private ShapeComponent shapeComponent;
        private AudioSource audioSource;
        
        // 状态变量
        private bool isHit = false;
        private bool isStable = false;
        private float lastHitTime;
        private Vector3 lastVelocity;
        private int hitCount = 0;
        
        // 匹配相关
        private bool hasTriggeredMatch = false;
        private float lastMatchCheckTime;
        
        #region Unity生命周期
        
        private void Awake()
        {
            // 获取组件引用
            rb = GetComponent<Rigidbody>();
            col = GetComponent<Collider>();
            shapeComponent = GetComponent<ShapeComponent>();
            audioSource = GetComponent<AudioSource>();
            
            // 如果没有AudioSource，添加一个
            if (audioSource == null && hitSound != null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 1f; // 3D音效
            }
            
            // 设置碰撞器为触发器（用于检测碰撞）
            if (col != null)
            {
                col.isTrigger = false; // 保持物理碰撞
            }
        }
        
        private void Start()
        {
            // 初始化状态
            lastVelocity = rb.linearVelocity;
            
            // 如果没有ShapeComponent，尝试添加一个
            if (shapeComponent == null)
            {
                shapeComponent = gameObject.AddComponent<ShapeComponent>();
            }
        }
        
        private void FixedUpdate()
        {
            if (rb == null) return;
            
            // 更新稳定性状态
            UpdateStabilityState();
            
            // 检查是否需要触发匹配
            CheckForMatchTrigger();
            
            // 更新上一帧速度
            lastVelocity = rb.linearVelocity;
        }
        
        private void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
        }
        
        private void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
        }
        
        #endregion
        
        #region 碰撞处理
        
        /// <summary>
        /// 碰撞进入
        /// </summary>
        private void OnCollisionEnter(Collision collision)
        {
            if (!canBeHit) return;
            
            // 检查碰撞速度
            float impactVelocity = collision.relativeVelocity.magnitude;
            if (impactVelocity < minHitVelocity) return;
            
            // 处理不同类型的碰撞
            if (collision.gameObject.CompareTag("Projectile"))
            {
                HandleProjectileHit(collision);
            }
            else if (collision.gameObject.GetComponent<HitHandler>() != null)
            {
                HandleShapeCollision(collision);
            }
            else
            {
                HandleEnvironmentCollision(collision);
            }
        }
        
        /// <summary>
        /// 触发器进入
        /// </summary>
        private void OnTriggerEnter(Collider other)
        {
            if (!canBeHit) return;
            
            // 处理发射物触发
            if (other.CompareTag("Projectile"))
            {
                HandleProjectileTrigger(other);
            }
        }
        
        /// <summary>
        /// 处理发射物碰撞
        /// </summary>
        private void HandleProjectileHit(Collision collision)
        {
            Vector3 hitPoint = collision.contacts[0].point;
            Vector3 hitDirection = collision.relativeVelocity.normalized;
            float hitForce = collision.relativeVelocity.magnitude * hitForceMultiplier;
            
            // 应用击中效果
            ApplyHitEffect(hitPoint, hitDirection, hitForce);
            
            // 触发事件
            GameEvents.TriggerProjectileHit(gameObject);
            
            // 标记为被击中
            MarkAsHit();
            
            Debug.Log($"[HitHandler] 发射物击中: {gameObject.name}, 力度: {hitForce}");
        }
        
        /// <summary>
        /// 处理发射物触发
        /// </summary>
        private void HandleProjectileTrigger(Collider projectile)
        {
            Vector3 hitPoint = projectile.ClosestPoint(transform.position);
            Vector3 hitDirection = (transform.position - projectile.transform.position).normalized;
            
            // 应用击中效果
            ApplyHitEffect(hitPoint, hitDirection, bounceForce);
            
            // 触发事件
            GameEvents.TriggerProjectileHit(gameObject);
            
            // 标记为被击中
            MarkAsHit();
            
            Debug.Log($"[HitHandler] 发射物触发击中: {gameObject.name}");
        }
        
        /// <summary>
        /// 处理几何体碰撞
        /// </summary>
        private void HandleShapeCollision(Collision collision)
        {
            if (!enablePhysicsResponse) return;
            
            Vector3 hitPoint = collision.contacts[0].point;
            Vector3 hitDirection = collision.contacts[0].normal;
            float impactForce = collision.relativeVelocity.magnitude;
            
            // 应用物理响应
            ApplyPhysicsResponse(hitDirection, impactForce);
            
            Debug.Log($"[HitHandler] 几何体碰撞: {gameObject.name} 与 {collision.gameObject.name}");
        }
        
        /// <summary>
        /// 处理环境碰撞
        /// </summary>
        private void HandleEnvironmentCollision(Collision collision)
        {
            if (!enablePhysicsResponse) return;
            
            Vector3 hitDirection = collision.contacts[0].normal;
            float impactForce = collision.relativeVelocity.magnitude;
            
            // 应用阻尼
            rb.linearVelocity *= dampingFactor;
            
            Debug.Log($"[HitHandler] 环境碰撞: {gameObject.name} 与 {collision.gameObject.name}");
        }
        
        #endregion
        
        #region 击中效果
        
        /// <summary>
        /// 应用击中效果
        /// </summary>
        private void ApplyHitEffect(Vector3 hitPoint, Vector3 hitDirection, float force)
        {
            // 应用物理力
            if (enablePhysicsResponse && rb != null)
            {
                rb.AddForceAtPosition(hitDirection * force, hitPoint, ForceMode.Impulse);
            }
            
            // 播放音效
            PlayHitSound();
            
            // 显示特效
            ShowHitEffect(hitPoint, hitDirection);
            
            // 显示击中指示器
            if (showHitIndicator)
            {
                ShowHitIndicator(hitPoint);
            }
        }
        
        /// <summary>
        /// 应用物理响应
        /// </summary>
        private void ApplyPhysicsResponse(Vector3 direction, float force)
        {
            if (rb != null)
            {
                rb.AddForce(direction * force * bounceForce, ForceMode.Impulse);
            }
        }
        
        /// <summary>
        /// 播放击中音效
        /// </summary>
        private void PlayHitSound()
        {
            if (audioSource != null && hitSound != null)
            {
                audioSource.PlayOneShot(hitSound);
            }
        }
        
        /// <summary>
        /// 显示击中特效
        /// </summary>
        private void ShowHitEffect(Vector3 position, Vector3 direction)
        {
            if (hitEffectPrefab != null)
            {
                GameObject effect = Instantiate(hitEffectPrefab, position, Quaternion.LookRotation(direction));
                Destroy(effect, effectDuration);
            }
        }
        
        /// <summary>
        /// 显示击中指示器
        /// </summary>
        private void ShowHitIndicator(Vector3 position)
        {
            // 简单的颜色闪烁效果
            StartCoroutine(FlashColor());
        }
        
        /// <summary>
        /// 颜色闪烁协程
        /// </summary>
        private System.Collections.IEnumerator FlashColor()
        {
            Renderer renderer = GetComponent<Renderer>();
            if (renderer == null) yield break;
            
            Color originalColor = renderer.material.color;
            Color flashColor = Color.white;
            
            // 闪烁效果
            for (int i = 0; i < 3; i++)
            {
                renderer.material.color = flashColor;
                yield return new WaitForSeconds(0.1f);
                renderer.material.color = originalColor;
                yield return new WaitForSeconds(0.1f);
            }
        }
        
        #endregion
        
        #region 稳定性检测
        
        /// <summary>
        /// 更新稳定性状态
        /// </summary>
        private void UpdateStabilityState()
        {
            if (rb == null) return;
            
            bool wasStable = isStable;
            isStable = rb.linearVelocity.magnitude < stabilityThreshold && rb.angularVelocity.magnitude < stabilityThreshold;
            
            // 如果从不稳定变为稳定
            if (!wasStable && isStable)
            {
                OnBecomeStable();
            }
        }
        
        /// <summary>
        /// 当变为稳定状态时调用
        /// </summary>
        private void OnBecomeStable()
        {
            Debug.Log($"[HitHandler] {gameObject.name} 变为稳定状态");
            
            // 如果被击中过且现在稳定，触发匹配检测
            if (isHit && autoTriggerMatch)
            {
                TriggerMatchCheck();
            }
        }
        
        #endregion
        
        #region 匹配检测
        
        /// <summary>
        /// 检查是否需要触发匹配
        /// </summary>
        private void CheckForMatchTrigger()
        {
            if (!autoTriggerMatch || hasTriggeredMatch) return;
            if (!isHit || !isStable) return;
            if (Time.time - lastMatchCheckTime < 0.5f) return; // 防止频繁检测
            
            TriggerMatchCheck();
        }
        
        /// <summary>
        /// 触发匹配检测
        /// </summary>
        public void TriggerMatchCheck()
        {
            if (shapeComponent == null || shapeComponent.shapeData == null) return;
            
            lastMatchCheckTime = Time.time;
            hasTriggeredMatch = true;
            
            // 触发匹配检测事件
            GameEvents.TriggerShapeMatched(gameObject, transform.position);
            
            Debug.Log($"[HitHandler] 触发匹配检测: {gameObject.name}, 位置: {transform.position}");
        }
        
        /// <summary>
        /// 重置匹配状态
        /// </summary>
        public void ResetMatchState()
        {
            hasTriggeredMatch = false;
            isHit = false;
            hitCount = 0;
        }
        
        #endregion
        
        #region 状态管理
        
        /// <summary>
        /// 标记为被击中
        /// </summary>
        private void MarkAsHit()
        {
            isHit = true;
            lastHitTime = Time.time;
            hitCount++;
            
            // 如果设置为击中时销毁
            if (destroyOnHit)
            {
                DestroyShape();
            }
        }
        
        /// <summary>
        /// 销毁几何体
        /// </summary>
        public void DestroyShape()
        {
            // 触发销毁事件
            GameEvents.TriggerShapeDestroyed(gameObject);
            
            // 播放销毁特效
            if (hitEffectPrefab != null)
            {
                ShowHitEffect(transform.position, Vector3.up);
            }
            
            Debug.Log($"[HitHandler] 销毁几何体: {gameObject.name}");
            
            // 销毁游戏对象
            Destroy(gameObject);
        }
        
        /// <summary>
        /// 处理游戏状态改变
        /// </summary>
        private void HandleGameStateChanged(GameState newState)
        {
            switch (newState)
            {
                case GameState.Playing:
                    canBeHit = true;
                    break;
                case GameState.GameOver:
                    canBeHit = false;
                    break;
                case GameState.Ready:
                    ResetMatchState();
                    break;
            }
        }
        
        #endregion
        
        #region 公共方法
        
        /// <summary>
        /// 设置是否可以被击中
        /// </summary>
        public void SetCanBeHit(bool canHit)
        {
            canBeHit = canHit;
        }
        
        /// <summary>
        /// 获取是否被击中过
        /// </summary>
        public bool IsHit()
        {
            return isHit;
        }
        
        /// <summary>
        /// 获取是否稳定
        /// </summary>
        public bool IsStable()
        {
            return isStable;
        }
        
        /// <summary>
        /// 获取击中次数
        /// </summary>
        public int GetHitCount()
        {
            return hitCount;
        }
        
        /// <summary>
        /// 获取几何体数据
        /// </summary>
        public ShapeData GetShapeData()
        {
            return shapeComponent?.shapeData;
        }
        
        /// <summary>
        /// 设置几何体数据
        /// </summary>
        public void SetShapeData(ShapeData data)
        {
            if (shapeComponent != null)
                shapeComponent.shapeData = data;
        }
        
        /// <summary>
        /// 强制触发匹配检测
        /// </summary>
        public void ForceMatchCheck()
        {
            hasTriggeredMatch = false;
            TriggerMatchCheck();
        }
        
        #endregion
        
        #region 调试
        
        private void OnDrawGizmosSelected()
        {
            // 绘制匹配检测范围
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, matchCheckRadius);
            
            // 绘制速度向量
            if (rb != null)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawRay(transform.position, rb.linearVelocity);
            }
        }
        
        #endregion
    }
}