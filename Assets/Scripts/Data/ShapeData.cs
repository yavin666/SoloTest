using System;
using UnityEngine;

namespace MRMatchBlaster.Data
{
    /// <summary>
    /// 几何体类型枚举
    /// </summary>
    public enum ShapeType
    {
        Cube,
        Sphere,
        Triangle
    }
    
    /// <summary>
    /// 颜色ID枚举
    /// </summary>
    public enum ColorID
    {
        Red = 0,    // 红色
        Blue = 1,   // 蓝色
        Yellow = 2  // 黄色
    }
    
    /// <summary>
    /// 几何体数据模型
    /// </summary>
    [System.Serializable]
    public class ShapeData
    {
        [Header("形状属性")]
        public ShapeType shapeType;  // 几何体类型
        public ColorID colorID;      // 颜色ID
        public string matchTag;      // 用于匹配检测的标签
        
        [Header("视觉属性")]
        public Material material;    // 材质
        public Color color;          // 颜色值
        
        [Header("物理属性")]
        public float mass = 1f;      // 质量
        public float scale = 1f;     // 缩放
        
        /// <summary>
        /// 构造函数
        /// </summary>
        public ShapeData()
        {
            shapeType = ShapeType.Cube;
            colorID = ColorID.Red;
            matchTag = GenerateMatchTag();
            mass = 1f;
            scale = 1f;
        }
        
        /// <summary>
        /// 带参数的构造函数
        /// </summary>
        public ShapeData(ShapeType type, ColorID color)
        {
            shapeType = type;
            colorID = color;
            matchTag = GenerateMatchTag();
            mass = 1f;
            scale = 1f;
            this.color = GetColorValue(color);
        }
        
        /// <summary>
        /// 生成匹配标签
        /// </summary>
        public string GenerateMatchTag()
        {
            return $"{shapeType}_{colorID}";
        }
        
        /// <summary>
        /// 更新匹配标签
        /// </summary>
        public void UpdateMatchTag()
        {
            matchTag = GenerateMatchTag();
        }
        
        /// <summary>
        /// 根据ColorID获取颜色值
        /// </summary>
        public static Color GetColorValue(ColorID colorID)
        {
            switch (colorID)
            {
                case ColorID.Red:
                    return Color.red;
                case ColorID.Blue:
                    return Color.blue;
                case ColorID.Yellow:
                    return Color.yellow;
                default:
                    return Color.white;
            }
        }
        
        /// <summary>
        /// 获取随机形状类型
        /// </summary>
        public static ShapeType GetRandomShapeType()
        {
            Array values = Enum.GetValues(typeof(ShapeType));
            return (ShapeType)values.GetValue(UnityEngine.Random.Range(0, values.Length));
        }
        
        /// <summary>
        /// 获取随机颜色ID
        /// </summary>
        public static ColorID GetRandomColorID()
        {
            Array values = Enum.GetValues(typeof(ColorID));
            return (ColorID)values.GetValue(UnityEngine.Random.Range(0, values.Length));
        }
        
        /// <summary>
        /// 创建随机ShapeData
        /// </summary>
        public static ShapeData CreateRandom()
        {
            return new ShapeData(GetRandomShapeType(), GetRandomColorID());
        }
        
        /// <summary>
        /// 检查两个ShapeData是否匹配（相同形状或相同颜色）
        /// </summary>
        public bool MatchesWith(ShapeData other)
        {
            if (other == null) return false;
            return this.shapeType == other.shapeType || this.colorID == other.colorID;
        }
        
        /// <summary>
        /// 检查是否与标签匹配
        /// </summary>
        public bool MatchesTag(string tag)
        {
            return this.matchTag == tag;
        }
        
        /// <summary>
        /// 获取显示名称
        /// </summary>
        public string GetDisplayName()
        {
            return $"{colorID} {shapeType}";
        }
        
        /// <summary>
        /// 复制ShapeData
        /// </summary>
        public ShapeData Clone()
        {
            ShapeData clone = new ShapeData(this.shapeType, this.colorID)
            {
                material = this.material,
                mass = this.mass,
                scale = this.scale
            };
            return clone;
        }
        
        public override string ToString()
        {
            return $"ShapeData: {GetDisplayName()}, Tag: {matchTag}";
        }
    }
    
    /// <summary>
    /// 形状配置数据（用于Inspector配置）
    /// </summary>
    [System.Serializable]
    public class ShapeConfig
    {
        [Header("预制件配置")]
        public GameObject cubePrefab;
        public GameObject spherePrefab;
        public GameObject trianglePrefab;
        
        [Header("材质配置")]
        public Material redMaterial;
        public Material blueMaterial;
        public Material yellowMaterial;
        
        /// <summary>
        /// 根据形状类型获取预制件
        /// </summary>
        public GameObject GetPrefab(ShapeType shapeType)
        {
            switch (shapeType)
            {
                case ShapeType.Cube:
                    return cubePrefab;
                case ShapeType.Sphere:
                    return spherePrefab;
                case ShapeType.Triangle:
                    return trianglePrefab;
                default:
                    return cubePrefab;
            }
        }
        
        /// <summary>
        /// 根据颜色ID获取材质
        /// </summary>
        public Material GetMaterial(ColorID colorID)
        {
            switch (colorID)
            {
                case ColorID.Red:
                    return redMaterial;
                case ColorID.Blue:
                    return blueMaterial;
                case ColorID.Yellow:
                    return yellowMaterial;
                default:
                    return redMaterial;
            }
        }
    }
}