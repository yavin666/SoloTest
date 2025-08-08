using UnityEngine;
using MRMatchBlaster.Data;

namespace MRMatchBlaster.Data
{
    /// <summary>
    /// 几何体组件 - 持有ShapeData的MonoBehaviour组件
    /// </summary>
    public class ShapeComponent : MonoBehaviour
    {
        [Header("形状数据")]
        public ShapeData shapeData;
        
        [Header("组件引用")]
        public Renderer shapeRenderer;
        public Collider shapeCollider;
        public Rigidbody shapeRigidbody;
        
        private void Awake()
        {
            // 自动获取组件引用
            if (shapeRenderer == null)
                shapeRenderer = GetComponent<Renderer>();
            if (shapeCollider == null)
                shapeCollider = GetComponent<Collider>();
            if (shapeRigidbody == null)
                shapeRigidbody = GetComponent<Rigidbody>();
        }
        
        private void Start()
        {
            // 初始化形状数据
            if (shapeData == null)
            {
                shapeData = ShapeData.CreateRandom();
            }
            
            // 应用形状数据
            ApplyShapeData();
        }
        
        /// <summary>
        /// 应用形状数据到GameObject
        /// </summary>
        public void ApplyShapeData()
        {
            if (shapeData == null) return;
            
            // 设置标签
            gameObject.tag = shapeData.matchTag;
            
            // 设置材质和颜色
            if (shapeRenderer != null)
            {
                if (shapeData.material != null)
                {
                    shapeRenderer.material = shapeData.material;
                }
                else
                {
                    // 如果没有指定材质，创建一个新材质并设置颜色
                    Material newMaterial = new Material(Shader.Find("Standard"));
                    newMaterial.color = shapeData.color;
                    shapeRenderer.material = newMaterial;
                }
            }
            
            // 设置物理属性
            if (shapeRigidbody != null)
            {
                shapeRigidbody.mass = shapeData.mass;
            }
            
            // 设置缩放
            transform.localScale = Vector3.one * shapeData.scale;
        }
        
        /// <summary>
        /// 设置新的形状数据
        /// </summary>
        public void SetShapeData(ShapeData newShapeData)
        {
            shapeData = newShapeData;
            ApplyShapeData();
        }
        
        /// <summary>
        /// 获取匹配标签
        /// </summary>
        public string GetMatchTag()
        {
            return shapeData?.matchTag ?? "";
        }
        
        /// <summary>
        /// 检查是否与其他形状匹配
        /// </summary>
        public bool MatchesWith(ShapeComponent other)
        {
            if (other == null || other.shapeData == null || this.shapeData == null)
                return false;
                
            return this.shapeData.MatchesWith(other.shapeData);
        }
        
        /// <summary>
        /// 检查是否与标签匹配
        /// </summary>
        public bool MatchesTag(string tag)
        {
            return shapeData?.MatchesTag(tag) ?? false;
        }
    }
}