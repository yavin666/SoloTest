using UnityEngine;
using MRMatchBlaster.Data;
using MRMatchBlaster.Systems;

namespace MRMatchBlaster.Prefabs
{
    /// <summary>
    /// 几何体预制件配置 - 用于管理不同类型几何体的预制件和材质
    /// </summary>
    [CreateAssetMenu(fileName = "ShapePrefabs", menuName = "MR MatchBlaster/Shape Prefabs Config")]
    public class ShapePrefabsConfig : ScriptableObject
    {
        [System.Serializable]
        public class ShapePrefabData
        {
            [Header("基本信息")]
            public ShapeType shapeType;
            public ColorID colorID;
            public GameObject prefab;
            public Material material;
            
            [Header("物理属性")]
            public float mass = 1f;
            public float scale = 1f;
            public PhysicsMaterial physicMaterial;
            
            [Header("视觉效果")]
            public Color color = Color.white;
            public bool hasGlow = false;
            public float glowIntensity = 1f;
            
            [Header("音效")]
            public AudioClip spawnSound;
            public AudioClip hitSound;
            public AudioClip destroySound;
        }
        
        [Header("几何体预制件配置")]
        [SerializeField] private ShapePrefabData[] shapePrefabs;
        
        [Header("默认设置")]
        [SerializeField] private GameObject defaultShapePrefab;
        [SerializeField] private Material defaultMaterial;
        [SerializeField] private PhysicsMaterial defaultPhysicMaterial;
        
        [Header("生成设置")]
        [SerializeField] private bool randomizeScale = true;
        [SerializeField] private Vector2 scaleRange = new Vector2(0.8f, 1.2f);
        [SerializeField] private bool randomizeRotation = true;
        
        /// <summary>
        /// 获取指定类型和颜色的预制件数据
        /// </summary>
        public ShapePrefabData GetPrefabData(ShapeType shapeType, ColorID colorID)
        {
            foreach (var data in shapePrefabs)
            {
                if (data.shapeType == shapeType && data.colorID == colorID)
                {
                    return data;
                }
            }
            
            // 如果没找到，返回默认配置
            return CreateDefaultPrefabData(shapeType, colorID);
        }
        
        /// <summary>
        /// 创建默认预制件数据
        /// </summary>
        private ShapePrefabData CreateDefaultPrefabData(ShapeType shapeType, ColorID colorID)
        {
            var defaultData = new ShapePrefabData
            {
                shapeType = shapeType,
                colorID = colorID,
                prefab = defaultShapePrefab,
                material = defaultMaterial,
                mass = 1f,
                scale = 1f,
                physicMaterial = defaultPhysicMaterial,
                color = GetColorFromID(colorID)
            };
            
            return defaultData;
        }
        
        /// <summary>
        /// 根据颜色ID获取颜色
        /// </summary>
        private Color GetColorFromID(ColorID colorID)
        {
            switch (colorID)
            {
                case ColorID.Red: return Color.red;
                case ColorID.Blue: return Color.blue;
                case ColorID.Yellow: return Color.yellow;
                default: return Color.white;
            }
        }
        
        /// <summary>
        /// 获取所有预制件数据
        /// </summary>
        public ShapePrefabData[] GetAllPrefabData()
        {
            return shapePrefabs;
        }
        
        /// <summary>
        /// 获取随机缩放值
        /// </summary>
        public float GetRandomScale()
        {
            if (randomizeScale)
                return Random.Range(scaleRange.x, scaleRange.y);
            return 1f;
        }
        
        /// <summary>
        /// 获取随机旋转
        /// </summary>
        public Quaternion GetRandomRotation()
        {
            if (randomizeRotation)
                return Random.rotation;
            return Quaternion.identity;
        }
    }
    
    /// <summary>
    /// 几何体预制件生成器 - 用于运行时生成几何体
    /// </summary>
    public static class ShapePrefabGenerator
    {
        /// <summary>
        /// 创建基础几何体预制件
        /// </summary>
        public static GameObject CreateBasicShapePrefab(ShapeType shapeType, string name = null)
        {
            GameObject shapePrefab = new GameObject(name ?? $"Shape_{shapeType}");
            
            // 添加基础组件
            MeshRenderer renderer = shapePrefab.AddComponent<MeshRenderer>();
            MeshFilter meshFilter = shapePrefab.AddComponent<MeshFilter>();
            Rigidbody rigidbody = shapePrefab.AddComponent<Rigidbody>();
            Collider collider;
            
            // 根据形状类型设置网格和碰撞器
            switch (shapeType)
            {
                case ShapeType.Cube:
                    meshFilter.mesh = CreateCubeMesh();
                    collider = shapePrefab.AddComponent<BoxCollider>();
                    break;
                    
                case ShapeType.Sphere:
                    meshFilter.mesh = CreateSphereMesh();
                    collider = shapePrefab.AddComponent<SphereCollider>();
                    break;
                    
                case ShapeType.Triangle:
                    meshFilter.mesh = CreateTriangleMesh();
                    collider = shapePrefab.AddComponent<MeshCollider>();
                    ((MeshCollider)collider).convex = true;
                    break;
                    
                default:
                    meshFilter.mesh = CreateCubeMesh();
                    collider = shapePrefab.AddComponent<BoxCollider>();
                    break;
            }
            
            // 设置物理属性
            rigidbody.mass = 1f;
            rigidbody.linearDamping = 0.1f;
            rigidbody.angularDamping = 0.1f;
            
            // 添加游戏组件
            shapePrefab.AddComponent<MRMatchBlaster.Data.ShapeComponent>();
            shapePrefab.AddComponent<MRMatchBlaster.Systems.HitHandler>();
            
            // 设置标签和层级
            shapePrefab.tag = "Shape";
            shapePrefab.layer = LayerMask.NameToLayer("Default");
            
            return shapePrefab;
        }
        
        /// <summary>
        /// 创建立方体网格
        /// </summary>
        private static Mesh CreateCubeMesh()
        {
            // 使用Unity内置的立方体网格
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh mesh = cube.GetComponent<MeshFilter>().mesh;
            Object.DestroyImmediate(cube);
            return mesh;
        }
        
        /// <summary>
        /// 创建球体网格
        /// </summary>
        private static Mesh CreateSphereMesh()
        {
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Mesh mesh = sphere.GetComponent<MeshFilter>().mesh;
            Object.DestroyImmediate(sphere);
            return mesh;
        }
        
        /// <summary>
        /// 创建圆柱体网格
        /// </summary>
        private static Mesh CreateCylinderMesh()
        {
            GameObject cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Mesh mesh = cylinder.GetComponent<MeshFilter>().mesh;
            Object.DestroyImmediate(cylinder);
            return mesh;
        }
        
        /// <summary>
        /// 创建金字塔网格
        /// </summary>
        private static Mesh CreatePyramidMesh()
        {
            Mesh mesh = new Mesh();
            
            // 金字塔顶点
            Vector3[] vertices = new Vector3[]
            {
                // 底面四个顶点
                new Vector3(-0.5f, 0, -0.5f),
                new Vector3(0.5f, 0, -0.5f),
                new Vector3(0.5f, 0, 0.5f),
                new Vector3(-0.5f, 0, 0.5f),
                // 顶点
                new Vector3(0, 1, 0)
            };
            
            // 三角形索引
            int[] triangles = new int[]
            {
                // 底面
                0, 2, 1,
                0, 3, 2,
                // 侧面
                0, 1, 4,
                1, 2, 4,
                2, 3, 4,
                3, 0, 4
            };
            
            // UV坐标
            Vector2[] uv = new Vector2[]
            {
                new Vector2(0, 0),
                new Vector2(1, 0),
                new Vector2(1, 1),
                new Vector2(0, 1),
                new Vector2(0.5f, 0.5f)
            };
            
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.uv = uv;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            
            return mesh;
        }
        
        /// <summary>
        /// 创建发射物预制件
        /// </summary>
        public static GameObject CreateProjectilePrefab()
        {
            GameObject projectile = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            projectile.name = "Projectile";
            
            // 设置缩放
            projectile.transform.localScale = Vector3.one * 0.2f;
            
            // 设置材质
            Renderer renderer = projectile.GetComponent<Renderer>();
            Material material = new Material(Shader.Find("Standard"));
            material.color = Color.cyan;
            material.SetFloat("_Metallic", 0.5f);
            material.SetFloat("_Smoothness", 0.8f);
            renderer.material = material;
            
            // 设置物理属性
            Rigidbody rb = projectile.GetComponent<Rigidbody>();
            rb.mass = 0.1f;
            rb.useGravity = false;
            
            // 设置碰撞器为触发器
            SphereCollider collider = projectile.GetComponent<SphereCollider>();
            collider.isTrigger = true;
            
            // 添加发射物脚本
            projectile.AddComponent<MRMatchBlaster.Systems.Projectile>();
            
            // 设置标签
            projectile.tag = "Projectile";
            
            return projectile;
        }
        
        /// <summary>
        /// 创建基础材质
        /// </summary>
        public static Material CreateBasicMaterial(Color color, string name = "BasicMaterial")
        {
            Material material = new Material(Shader.Find("Standard"));
            material.name = name;
            material.color = color;
            material.SetFloat("_Metallic", 0.2f);
            material.SetFloat("_Smoothness", 0.6f);
            return material;
        }
        
        /// <summary>
        /// 创建三角形网格
        /// </summary>
        private static Mesh CreateTriangleMesh()
        {
            Mesh mesh = new Mesh();
            mesh.name = "Triangle";
            
            // 三角形顶点
            Vector3[] vertices = new Vector3[]
            {
                new Vector3(0, 0.5f, 0),    // 顶点
                new Vector3(-0.5f, -0.5f, 0), // 左下
                new Vector3(0.5f, -0.5f, 0)   // 右下
            };
            
            // 三角形面
            int[] triangles = new int[] { 0, 1, 2 };
            
            // UV坐标
            Vector2[] uv = new Vector2[]
            {
                new Vector2(0.5f, 1),
                new Vector2(0, 0),
                new Vector2(1, 0)
            };
            
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.uv = uv;
            mesh.RecalculateNormals();
            
            return mesh;
        }
        
        /// <summary>
        /// 创建发光材质
        /// </summary>
        public static Material CreateGlowMaterial(Color color, float intensity = 1f, string name = "GlowMaterial")
        {
            Material material = new Material(Shader.Find("Standard"));
            material.name = name;
            material.color = color;
            material.SetColor("_EmissionColor", color * intensity);
            material.EnableKeyword("_EMISSION");
            material.SetFloat("_Metallic", 0.1f);
            material.SetFloat("_Smoothness", 0.8f);
            return material;
        }
    }
}