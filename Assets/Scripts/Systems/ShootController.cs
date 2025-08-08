using System.Collections;
using UnityEngine;
using MRMatchBlaster.Core;
using MRMatchBlaster.Data;

namespace MRMatchBlaster.Systems
{
    /// <summary>
    /// 发射控制器 - 处理发射逻辑和输入
    /// </summary>
    public class ShootController : MonoBehaviour
    {
        [Header("发射配置")]
        [SerializeField] private GameObject projectilePrefab;       // 发射物预制件
        [SerializeField] private Transform firePoint;              // 发射点
        [SerializeField] private float projectileSpeed = 10f;      // 发射物速度
        [SerializeField] private float fireRate = 0.5f;            // 发射间隔
        [SerializeField] private int maxProjectiles = 5;           // 最大发射物数量
        
        [Header("瞄准配置")]
        [SerializeField] private LayerMask aimLayerMask = -1;      // 瞄准层级
        [SerializeField] private float maxAimDistance = 100f;      // 最大瞄准距离
        [SerializeField] private bool showAimLine = true;          // 显示瞄准线
        [SerializeField] private LineRenderer aimLineRenderer;     // 瞄准线渲染器
        
        [Header("输入配置")]
        [SerializeField] private KeyCode fireKey = KeyCode.Space;  // 发射按键
        [SerializeField] private bool useMouseAiming = true;       // 使用鼠标瞄准
        [SerializeField] private float mouseSensitivity = 2f;      // 鼠标灵敏度
        
        [Header("相机配置")]
        [SerializeField] private Camera playerCamera;              // 玩家相机
        [SerializeField] private bool enableCameraMovement = true; // 启用相机移动
        [SerializeField] private float cameraSpeed = 5f;           // 相机移动速度
        
        // 私有变量
        private float lastFireTime;
        private Vector3 aimDirection;
        private Vector3 aimTarget;
        private bool canFire = false;
        private int currentProjectileCount = 0;
        
        // 输入状态
        private bool isAiming = false;
        private Vector2 mouseInput;
        private Vector3 movementInput;
        
        #region Unity生命周期
        
        private void Awake()
        {
            // 获取相机引用
            if (playerCamera == null)
            {
                playerCamera = Camera.main;
                if (playerCamera == null)
                    playerCamera = FindObjectOfType<Camera>();
            }
            
            // 设置发射点
            if (firePoint == null)
            {
                GameObject firePointObj = new GameObject("FirePoint");
                firePoint = firePointObj.transform;
                firePoint.SetParent(playerCamera.transform);
                firePoint.localPosition = Vector3.forward;
            }
            
            // 设置瞄准线
            SetupAimLine();
        }
        
        private void Start()
        {
            aimDirection = playerCamera.transform.forward;
        }
        
        private void Update()
        {
            if (!canFire) return;
            
            HandleInput();
            UpdateAiming();
            UpdateAimLine();
        }
        
        private void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
            GameEvents.OnProjectileHit += HandleProjectileHit;
        }
        
        private void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            GameEvents.OnProjectileHit -= HandleProjectileHit;
        }
        
        #endregion
        
        #region 输入处理
        
        /// <summary>
        /// 处理输入
        /// </summary>
        private void HandleInput()
        {
            // 鼠标输入
            if (useMouseAiming)
            {
                mouseInput.x = Input.GetAxis("Mouse X") * mouseSensitivity;
                mouseInput.y = Input.GetAxis("Mouse Y") * mouseSensitivity;
            }
            
            // 移动输入
            if (enableCameraMovement)
            {
                movementInput.x = Input.GetAxis("Horizontal");
                movementInput.z = Input.GetAxis("Vertical");
            }
            
            // 发射输入
            if (Input.GetKeyDown(fireKey) || Input.GetMouseButtonDown(0))
            {
                TryFire();
            }
            
            // 瞄准输入
            isAiming = Input.GetMouseButton(1); // 右键瞄准
        }
        
        /// <summary>
        /// 更新瞄准
        /// </summary>
        private void UpdateAiming()
        {
            if (useMouseAiming)
            {
                // 鼠标瞄准
                UpdateMouseAiming();
            }
            else
            {
                // 键盘瞄准（可扩展）
                aimDirection = playerCamera.transform.forward;
            }
            
            // 更新相机移动
            if (enableCameraMovement)
            {
                UpdateCameraMovement();
            }
            
            // 计算瞄准目标
            CalculateAimTarget();
        }
        
        /// <summary>
        /// 更新鼠标瞄准
        /// </summary>
        private void UpdateMouseAiming()
        {
            // 射线检测
            Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            
            if (Physics.Raycast(ray, out hit, maxAimDistance, aimLayerMask))
            {
                aimTarget = hit.point;
                aimDirection = (aimTarget - firePoint.position).normalized;
            }
            else
            {
                aimTarget = ray.origin + ray.direction * maxAimDistance;
                aimDirection = ray.direction;
            }
        }
        
        /// <summary>
        /// 更新相机移动
        /// </summary>
        private void UpdateCameraMovement()
        {
            if (movementInput.magnitude > 0.1f)
            {
                Vector3 movement = playerCamera.transform.TransformDirection(movementInput) * cameraSpeed * Time.deltaTime;
                movement.y = 0; // 限制Y轴移动
                playerCamera.transform.position += movement;
            }
        }
        
        /// <summary>
        /// 计算瞄准目标
        /// </summary>
        private void CalculateAimTarget()
        {
            // 从发射点向瞄准方向发射射线
            Ray aimRay = new Ray(firePoint.position, aimDirection);
            RaycastHit hit;
            
            if (Physics.Raycast(aimRay, out hit, maxAimDistance, aimLayerMask))
            {
                aimTarget = hit.point;
            }
            else
            {
                aimTarget = firePoint.position + aimDirection * maxAimDistance;
            }
        }
        
        #endregion
        
        #region 发射系统
        
        /// <summary>
        /// 尝试发射
        /// </summary>
        public void TryFire()
        {
            if (!CanFire()) return;
            
            Fire();
        }
        
        /// <summary>
        /// 检查是否可以发射
        /// </summary>
        private bool CanFire()
        {
            if (!canFire) return false;
            if (Time.time - lastFireTime < fireRate) return false;
            if (currentProjectileCount >= maxProjectiles) return false;
            if (projectilePrefab == null) return false;
            
            return true;
        }
        
        /// <summary>
        /// 发射
        /// </summary>
        private void Fire()
        {
            // 创建发射物
            GameObject projectile = Instantiate(projectilePrefab, firePoint.position, Quaternion.LookRotation(aimDirection));
            
            // 设置发射物属性
            SetupProjectile(projectile);
            
            // 更新状态
            lastFireTime = Time.time;
            currentProjectileCount++;
            
            // 触发事件
            GameEvents.TriggerProjectileFired(firePoint.position, aimDirection);
            
            Debug.Log($"[ShootController] 发射! 方向: {aimDirection}, 当前发射物数量: {currentProjectileCount}");
        }
        
        /// <summary>
        /// 设置发射物属性
        /// </summary>
        private void SetupProjectile(GameObject projectile)
        {
            // 添加刚体和速度
            Rigidbody rb = projectile.GetComponent<Rigidbody>();
            if (rb == null)
                rb = projectile.AddComponent<Rigidbody>();
            
            rb.linearVelocity = aimDirection * projectileSpeed;
            rb.useGravity = false; // 发射物不受重力影响
            
            // 添加碰撞检测
            if (projectile.GetComponent<Collider>() == null)
                projectile.AddComponent<SphereCollider>();
            
            // 添加发射物脚本
            Projectile projectileScript = projectile.GetComponent<Projectile>();
            if (projectileScript == null)
                projectileScript = projectile.AddComponent<Projectile>();
            
            projectileScript.Initialize(this);
            
            // 设置生命周期
            StartCoroutine(DestroyProjectileAfterTime(projectile, 10f));
        }
        
        /// <summary>
        /// 在指定时间后销毁发射物
        /// </summary>
        private IEnumerator DestroyProjectileAfterTime(GameObject projectile, float time)
        {
            yield return new WaitForSeconds(time);
            if (projectile != null)
            {
                OnProjectileDestroyed();
                Destroy(projectile);
            }
        }
        
        /// <summary>
        /// 发射物被销毁时调用
        /// </summary>
        public void OnProjectileDestroyed()
        {
            currentProjectileCount = Mathf.Max(0, currentProjectileCount - 1);
        }
        
        #endregion
        
        #region 瞄准线
        
        /// <summary>
        /// 设置瞄准线
        /// </summary>
        private void SetupAimLine()
        {
            if (aimLineRenderer == null && showAimLine)
            {
                GameObject aimLineObj = new GameObject("AimLine");
                aimLineObj.transform.SetParent(transform);
                aimLineRenderer = aimLineObj.AddComponent<LineRenderer>();
                
                // 配置LineRenderer
                aimLineRenderer.material = new Material(Shader.Find("Sprites/Default"));
                aimLineRenderer.startColor = Color.red;
                aimLineRenderer.endColor = Color.red;
                aimLineRenderer.startWidth = 0.02f;
                aimLineRenderer.endWidth = 0.02f;
                aimLineRenderer.positionCount = 2;
                aimLineRenderer.useWorldSpace = true;
            }
        }
        
        /// <summary>
        /// 更新瞄准线
        /// </summary>
        private void UpdateAimLine()
        {
            if (aimLineRenderer == null || !showAimLine) return;
            
            aimLineRenderer.enabled = canFire && isAiming;
            
            if (aimLineRenderer.enabled)
            {
                aimLineRenderer.SetPosition(0, firePoint.position);
                aimLineRenderer.SetPosition(1, aimTarget);
            }
        }
        
        /// <summary>
        /// 设置瞄准线可见性
        /// </summary>
        public void SetAimLineVisible(bool visible)
        {
            showAimLine = visible;
            if (aimLineRenderer != null)
                aimLineRenderer.enabled = visible && canFire && isAiming;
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
                    canFire = true;
                    break;
                case GameState.Ready:
                case GameState.GameOver:
                case GameState.Initializing:
                    canFire = false;
                    break;
            }
            
            Debug.Log($"[ShootController] 游戏状态改变: {newState}, 可发射: {canFire}");
        }
        
        /// <summary>
        /// 处理发射物命中
        /// </summary>
        private void HandleProjectileHit(GameObject hitObject)
        {
            OnProjectileDestroyed();
        }
        
        #endregion
        
        #region 公共方法
        
        /// <summary>
        /// 设置发射速度
        /// </summary>
        public void SetProjectileSpeed(float speed)
        {
            projectileSpeed = Mathf.Max(1f, speed);
        }
        
        /// <summary>
        /// 设置发射间隔
        /// </summary>
        public void SetFireRate(float rate)
        {
            fireRate = Mathf.Max(0.1f, rate);
        }
        
        /// <summary>
        /// 设置最大发射物数量
        /// </summary>
        public void SetMaxProjectiles(int count)
        {
            maxProjectiles = Mathf.Max(1, count);
        }
        
        /// <summary>
        /// 获取当前瞄准方向
        /// </summary>
        public Vector3 GetAimDirection()
        {
            return aimDirection;
        }
        
        /// <summary>
        /// 获取当前瞄准目标
        /// </summary>
        public Vector3 GetAimTarget()
        {
            return aimTarget;
        }
        
        /// <summary>
        /// 获取当前发射物数量
        /// </summary>
        public int GetCurrentProjectileCount()
        {
            return currentProjectileCount;
        }
        
        #endregion
    }
    
    /// <summary>
    /// 发射物脚本
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        private ShootController shootController;
        
        public void Initialize(ShootController controller)
        {
            shootController = controller;
        }
        
        private void OnTriggerEnter(Collider other)
        {
            // 检查是否命中目标
            if (other.CompareTag("Shape") || other.GetComponent<HitHandler>() != null)
            {
                GameEvents.TriggerProjectileHit(other.gameObject);
                
                if (shootController != null)
                    shootController.OnProjectileDestroyed();
                
                Destroy(gameObject);
            }
        }
        
        private void OnDestroy()
        {
            if (shootController != null)
                shootController.OnProjectileDestroyed();
        }
    }
}