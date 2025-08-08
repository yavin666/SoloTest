using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MRMatchBlaster.Core;
using System.Collections;

namespace MRMatchBlaster.UI
{
    /// <summary>
    /// UI管理器 - 处理所有UI界面的显示和交互
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Header("UI面板引用")]
        [SerializeField] private GameObject startPanel;         // 开始面板
        [SerializeField] private GameObject playingPanel;      // 游戏中面板
        [SerializeField] private GameObject gameOverPanel;     // 游戏结束面板
        [SerializeField] private GameObject pausePanel;        // 暂停面板
        [SerializeField] private GameObject settingsPanel;     // 设置面板
        
        [Header("游戏中UI元素")]
        [SerializeField] private TextMeshProUGUI scoreText;    // 分数文本
        [SerializeField] private TextMeshProUGUI timeText;     // 时间文本
        [SerializeField] private TextMeshProUGUI comboText;    // 连击文本
        [SerializeField] private Slider healthBar;             // 生命值条
        [SerializeField] private TextMeshProUGUI projectileCountText; // 发射物数量文本
        
        [Header("开始面板UI元素")]
        [SerializeField] private Button startButton;           // 开始按钮
        [SerializeField] private Button settingsButton;        // 设置按钮
        [SerializeField] private Button quitButton;            // 退出按钮
        [SerializeField] private TextMeshProUGUI titleText;    // 标题文本
        
        [Header("游戏结束面板UI元素")]
        [SerializeField] private TextMeshProUGUI finalScoreText;   // 最终分数文本
        [SerializeField] private TextMeshProUGUI highScoreText;    // 最高分数文本
        [SerializeField] private Button restartButton;             // 重新开始按钮
        [SerializeField] private Button mainMenuButton;            // 主菜单按钮
        [SerializeField] private TextMeshProUGUI gameOverReasonText; // 游戏结束原因文本
        
        [Header("暂停面板UI元素")]
        [SerializeField] private Button resumeButton;          // 继续按钮
        [SerializeField] private Button pauseMenuButton;       // 暂停菜单按钮
        [SerializeField] private Button pauseQuitButton;       // 暂停退出按钮
        
        [Header("设置面板UI元素")]
        [SerializeField] private Slider volumeSlider;          // 音量滑块
        [SerializeField] private Toggle fullscreenToggle;      // 全屏切换
        [SerializeField] private Button closeSettingsButton;   // 关闭设置按钮
        [SerializeField] private Dropdown qualityDropdown;     // 画质下拉菜单
        
        [Header("动画配置")]
        [SerializeField] private float panelTransitionTime = 0.3f; // 面板切换时间
        [SerializeField] private AnimationCurve transitionCurve = AnimationCurve.EaseInOut(0, 0, 1, 1); // 切换曲线
        [SerializeField] private bool enableUIAnimations = true;   // 启用UI动画
        
        [Header("特效配置")]
        [SerializeField] private GameObject scorePopupPrefab;  // 分数弹出预制件
        [SerializeField] private Transform scorePopupParent;   // 分数弹出父对象
        [SerializeField] private Color comboColor = Color.yellow; // 连击颜色
        [SerializeField] private float comboDisplayTime = 2f;  // 连击显示时间
        
        // 私有变量
        private GameState currentUIState;
        private int currentScore = 0;
        private int highScore = 0;
        private float gameTime = 0f;
        private int comboCount = 0;
        private bool isPaused = false;
        
        // UI状态管理
        private GameObject currentActivePanel;
        private Coroutine comboDisplayCoroutine;
        
        #region Unity生命周期
        
        private void Awake()
        {
            // 初始化UI引用
            InitializeUIReferences();
            
            // 设置按钮事件
            SetupButtonEvents();
            
            // 加载设置
            LoadSettings();
        }
        
        private void Start()
        {
            // 显示开始面板
            ShowPanel(startPanel);
            
            // 初始化UI显示
            UpdateScoreDisplay(0);
            UpdateTimeDisplay(0f);
            UpdateComboDisplay(0);
        }
        
        private void Update()
        {
            // 更新游戏时间显示
            if (currentUIState == GameState.Playing)
            {
                gameTime += Time.deltaTime;
                UpdateTimeDisplay(gameTime);
            }
            
            // 处理暂停输入
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                HandlePauseInput();
            }
        }
        
        private void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
            GameEvents.OnScoreChanged += HandleScoreChanged;
            GameEvents.OnShapeMatched += HandleShapeMatched;
            GameEvents.OnProjectileFired += HandleProjectileFired;
        }
        
        private void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            GameEvents.OnScoreChanged -= HandleScoreChanged;
            GameEvents.OnShapeMatched -= HandleShapeMatched;
            GameEvents.OnProjectileFired -= HandleProjectileFired;
        }
        
        #endregion
        
        #region 初始化
        
        /// <summary>
        /// 初始化UI引用
        /// </summary>
        private void InitializeUIReferences()
        {
            // 如果UI元素为空，尝试自动查找
            if (scoreText == null)
                scoreText = GameObject.Find("ScoreText")?.GetComponent<TextMeshProUGUI>();
            
            if (timeText == null)
                timeText = GameObject.Find("TimeText")?.GetComponent<TextMeshProUGUI>();
            
            if (comboText == null)
                comboText = GameObject.Find("ComboText")?.GetComponent<TextMeshProUGUI>();
            
            // 设置分数弹出父对象
            if (scorePopupParent == null)
            {
                GameObject popupParentObj = GameObject.Find("ScorePopupParent");
                if (popupParentObj != null)
                    scorePopupParent = popupParentObj.transform;
                else
                    scorePopupParent = transform; // 使用当前对象作为父对象
            }
        }
        
        /// <summary>
        /// 设置按钮事件
        /// </summary>
        private void SetupButtonEvents()
        {
            // 开始面板按钮
            if (startButton != null)
                startButton.onClick.AddListener(OnStartButtonClicked);
            
            if (settingsButton != null)
                settingsButton.onClick.AddListener(OnSettingsButtonClicked);
            
            if (quitButton != null)
                quitButton.onClick.AddListener(OnQuitButtonClicked);
            
            // 游戏结束面板按钮
            if (restartButton != null)
                restartButton.onClick.AddListener(OnRestartButtonClicked);
            
            if (mainMenuButton != null)
                mainMenuButton.onClick.AddListener(OnMainMenuButtonClicked);
            
            // 暂停面板按钮
            if (resumeButton != null)
                resumeButton.onClick.AddListener(OnResumeButtonClicked);
            
            if (pauseMenuButton != null)
                pauseMenuButton.onClick.AddListener(OnPauseMenuButtonClicked);
            
            if (pauseQuitButton != null)
                pauseQuitButton.onClick.AddListener(OnQuitButtonClicked);
            
            // 设置面板按钮
            if (closeSettingsButton != null)
                closeSettingsButton.onClick.AddListener(OnCloseSettingsButtonClicked);
            
            // 设置面板控件
            if (volumeSlider != null)
                volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
            
            if (fullscreenToggle != null)
                fullscreenToggle.onValueChanged.AddListener(OnFullscreenToggled);
            
            if (qualityDropdown != null)
                qualityDropdown.onValueChanged.AddListener(OnQualityChanged);
        }
        
        /// <summary>
        /// 加载设置
        /// </summary>
        private void LoadSettings()
        {
            // 加载最高分
            highScore = PlayerPrefs.GetInt("HighScore", 0);
            
            // 加载音量设置
            float volume = PlayerPrefs.GetFloat("Volume", 1f);
            if (volumeSlider != null)
                volumeSlider.value = volume;
            AudioListener.volume = volume;
            
            // 加载全屏设置
            bool fullscreen = PlayerPrefs.GetInt("Fullscreen", 1) == 1;
            if (fullscreenToggle != null)
                fullscreenToggle.isOn = fullscreen;
            Screen.fullScreen = fullscreen;
            
            // 加载画质设置
            int quality = PlayerPrefs.GetInt("Quality", QualitySettings.GetQualityLevel());
            if (qualityDropdown != null)
                qualityDropdown.value = quality;
            QualitySettings.SetQualityLevel(quality);
        }
        
        #endregion
        
        #region 面板管理
        
        /// <summary>
        /// 显示指定面板
        /// </summary>
        private void ShowPanel(GameObject panel)
        {
            if (panel == null) return;
            
            // 隐藏当前活动面板
            if (currentActivePanel != null)
            {
                if (enableUIAnimations)
                    StartCoroutine(HidePanelAnimated(currentActivePanel));
                else
                    currentActivePanel.SetActive(false);
            }
            
            // 显示新面板
            currentActivePanel = panel;
            
            if (enableUIAnimations)
                StartCoroutine(ShowPanelAnimated(panel));
            else
                panel.SetActive(true);
        }
        
        /// <summary>
        /// 动画显示面板
        /// </summary>
        private IEnumerator ShowPanelAnimated(GameObject panel)
        {
            panel.SetActive(true);
            
            CanvasGroup canvasGroup = panel.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
                canvasGroup = panel.AddComponent<CanvasGroup>();
            
            float elapsed = 0f;
            canvasGroup.alpha = 0f;
            
            while (elapsed < panelTransitionTime)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / panelTransitionTime;
                canvasGroup.alpha = transitionCurve.Evaluate(t);
                yield return null;
            }
            
            canvasGroup.alpha = 1f;
        }
        
        /// <summary>
        /// 动画隐藏面板
        /// </summary>
        private IEnumerator HidePanelAnimated(GameObject panel)
        {
            CanvasGroup canvasGroup = panel.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                panel.SetActive(false);
                yield break;
            }
            
            float elapsed = 0f;
            canvasGroup.alpha = 1f;
            
            while (elapsed < panelTransitionTime)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / panelTransitionTime;
                canvasGroup.alpha = 1f - transitionCurve.Evaluate(t);
                yield return null;
            }
            
            canvasGroup.alpha = 0f;
            panel.SetActive(false);
        }
        
        #endregion
        
        #region 事件处理
        
        /// <summary>
        /// 处理游戏状态改变
        /// </summary>
        private void HandleGameStateChanged(GameState newState)
        {
            currentUIState = newState;
            
            switch (newState)
            {
                case GameState.Ready:
                    ShowPanel(startPanel);
                    gameTime = 0f;
                    break;
                    
                case GameState.Playing:
                    ShowPanel(playingPanel);
                    isPaused = false;
                    break;
                    
                case GameState.GameOver:
                    ShowGameOverPanel();
                    break;
                    
                case GameState.Initializing:
                    // 可以显示加载界面
                    break;
            }
            
            Debug.Log($"[UIManager] UI状态切换到: {newState}");
        }
        
        /// <summary>
        /// 处理分数改变
        /// </summary>
        private void HandleScoreChanged(int scoreChange)
        {
            currentScore += scoreChange;
            UpdateScoreDisplay(currentScore);
            
            // 显示分数弹出
            if (scoreChange > 0)
            {
                ShowScorePopup(scoreChange);
            }
            
            // 更新最高分
            if (currentScore > highScore)
            {
                highScore = currentScore;
                PlayerPrefs.SetInt("HighScore", highScore);
            }
        }
        
        /// <summary>
        /// 处理几何体匹配
        /// </summary>
        private void HandleShapeMatched(GameObject shape, Vector3 position)
        {
            // 增加连击计数
            comboCount++;
            UpdateComboDisplay(comboCount);
            
            // 重置连击显示协程
            if (comboDisplayCoroutine != null)
                StopCoroutine(comboDisplayCoroutine);
            
            comboDisplayCoroutine = StartCoroutine(HideComboAfterDelay());
        }
        
        /// <summary>
        /// 处理发射物发射
        /// </summary>
        private void HandleProjectileFired(Vector3 position, Vector3 direction)
        {
            // 重置连击计数
            comboCount = 0;
            UpdateComboDisplay(comboCount);
        }
        
        #endregion
        
        #region 按钮事件
        
        /// <summary>
        /// 开始按钮点击
        /// </summary>
        private void OnStartButtonClicked()
        {
            GameManager.Instance?.StartGame();
        }
        
        /// <summary>
        /// 设置按钮点击
        /// </summary>
        private void OnSettingsButtonClicked()
        {
            ShowPanel(settingsPanel);
        }
        
        /// <summary>
        /// 退出按钮点击
        /// </summary>
        private void OnQuitButtonClicked()
        {
            Application.Quit();
        }
        
        /// <summary>
        /// 重新开始按钮点击
        /// </summary>
        private void OnRestartButtonClicked()
        {
            currentScore = 0;
            comboCount = 0;
            gameTime = 0f;
            GameManager.Instance?.RestartGame();
        }
        
        /// <summary>
        /// 主菜单按钮点击
        /// </summary>
        private void OnMainMenuButtonClicked()
        {
            currentScore = 0;
            comboCount = 0;
            gameTime = 0f;
            GameManager.Instance?.EndGame();
        }
        
        /// <summary>
        /// 继续按钮点击
        /// </summary>
        private void OnResumeButtonClicked()
        {
            GameManager.Instance?.ResumeGame();
            ShowPanel(playingPanel);
            isPaused = false;
        }
        
        /// <summary>
        /// 暂停菜单按钮点击
        /// </summary>
        private void OnPauseMenuButtonClicked()
        {
            GameManager.Instance?.EndGame();
        }
        
        /// <summary>
        /// 关闭设置按钮点击
        /// </summary>
        private void OnCloseSettingsButtonClicked()
        {
            ShowPanel(startPanel);
        }
        
        /// <summary>
        /// 处理暂停输入
        /// </summary>
        private void HandlePauseInput()
        {
            if (currentUIState == GameState.Playing)
            {
                if (!isPaused)
                {
                    GameManager.Instance?.PauseGame();
                    ShowPanel(pausePanel);
                    isPaused = true;
                }
                else
                {
                    OnResumeButtonClicked();
                }
            }
        }
        
        #endregion
        
        #region 设置事件
        
        /// <summary>
        /// 音量改变
        /// </summary>
        private void OnVolumeChanged(float value)
        {
            AudioListener.volume = value;
            PlayerPrefs.SetFloat("Volume", value);
        }
        
        /// <summary>
        /// 全屏切换
        /// </summary>
        private void OnFullscreenToggled(bool isFullscreen)
        {
            Screen.fullScreen = isFullscreen;
            PlayerPrefs.SetInt("Fullscreen", isFullscreen ? 1 : 0);
        }
        
        /// <summary>
        /// 画质改变
        /// </summary>
        private void OnQualityChanged(int qualityIndex)
        {
            QualitySettings.SetQualityLevel(qualityIndex);
            PlayerPrefs.SetInt("Quality", qualityIndex);
        }
        
        #endregion
        
        #region UI更新
        
        /// <summary>
        /// 更新分数显示
        /// </summary>
        private void UpdateScoreDisplay(int score)
        {
            if (scoreText != null)
                scoreText.text = $"分数: {score:N0}";
        }
        
        /// <summary>
        /// 更新时间显示
        /// </summary>
        private void UpdateTimeDisplay(float time)
        {
            if (timeText != null)
            {
                int minutes = Mathf.FloorToInt(time / 60f);
                int seconds = Mathf.FloorToInt(time % 60f);
                timeText.text = $"时间: {minutes:00}:{seconds:00}";
            }
        }
        
        /// <summary>
        /// 更新连击显示
        /// </summary>
        private void UpdateComboDisplay(int combo)
        {
            if (comboText != null)
            {
                if (combo > 1)
                {
                    comboText.text = $"连击 x{combo}";
                    comboText.color = comboColor;
                    comboText.gameObject.SetActive(true);
                }
                else
                {
                    comboText.gameObject.SetActive(false);
                }
            }
        }
        
        /// <summary>
        /// 显示游戏结束面板
        /// </summary>
        private void ShowGameOverPanel()
        {
            if (finalScoreText != null)
                finalScoreText.text = $"最终分数: {currentScore:N0}";
            
            if (highScoreText != null)
                highScoreText.text = $"最高分数: {highScore:N0}";
            
            if (gameOverReasonText != null)
                gameOverReasonText.text = "游戏结束";
            
            ShowPanel(gameOverPanel);
        }
        
        /// <summary>
        /// 显示分数弹出
        /// </summary>
        private void ShowScorePopup(int score)
        {
            if (scorePopupPrefab == null || scorePopupParent == null) return;
            
            GameObject popup = Instantiate(scorePopupPrefab, scorePopupParent);
            TextMeshProUGUI popupText = popup.GetComponent<TextMeshProUGUI>();
            
            if (popupText != null)
            {
                popupText.text = $"+{score}";
            }
            
            // 简单的弹出动画
            StartCoroutine(AnimateScorePopup(popup));
        }
        
        /// <summary>
        /// 分数弹出动画
        /// </summary>
        private IEnumerator AnimateScorePopup(GameObject popup)
        {
            Vector3 startPos = popup.transform.localPosition;
            Vector3 endPos = startPos + Vector3.up * 100f;
            
            CanvasGroup canvasGroup = popup.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
                canvasGroup = popup.AddComponent<CanvasGroup>();
            
            float duration = 1f;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                popup.transform.localPosition = Vector3.Lerp(startPos, endPos, t);
                canvasGroup.alpha = 1f - t;
                
                yield return null;
            }
            
            Destroy(popup);
        }
        
        /// <summary>
        /// 延迟隐藏连击显示
        /// </summary>
        private IEnumerator HideComboAfterDelay()
        {
            yield return new WaitForSeconds(comboDisplayTime);
            
            if (comboText != null)
                comboText.gameObject.SetActive(false);
        }
        
        #endregion
        
        #region 公共方法
        
        /// <summary>
        /// 设置UI可见性
        /// </summary>
        public void SetUIVisible(bool visible)
        {
            gameObject.SetActive(visible);
        }
        
        /// <summary>
        /// 获取当前分数
        /// </summary>
        public int GetCurrentScore()
        {
            return currentScore;
        }
        
        /// <summary>
        /// 获取最高分
        /// </summary>
        public int GetHighScore()
        {
            return highScore;
        }
        
        /// <summary>
        /// 获取游戏时间
        /// </summary>
        public float GetGameTime()
        {
            return gameTime;
        }
        
        #endregion
    }
}