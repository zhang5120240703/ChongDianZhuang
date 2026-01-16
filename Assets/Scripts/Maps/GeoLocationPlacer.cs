using UnityEngine;
using System.Collections.Generic;

public class GeoLocationPlacer : MonoBehaviour
{
    [System.Serializable]
    public class GeoReferencePoint
    {
        public Vector2 geographicCoord; // 经纬度 (x: 经度, y: 纬度)
        public Vector3 worldCoord;      // Unity世界坐标
    }

    [Header("地形设置")]
    public Terrain targetTerrain;

    [Header("地理参考点")]
    public GeoReferencePoint bottomLeftRef;  // 左下角参考点 1
    public GeoReferencePoint topRightRef;    // 右上角参考点

    [Header("预制体设置")]
    public GameObject prefabToSpawn;

    [Header("调试设置")]
    public bool showDebugGizmos = true;
    public float gizmoSphereSize = 10f;

    private float longitudeRange;  // 经度范围
    private float latitudeRange;   // 纬度范围
    private Vector3 terrainSize;   // 地形尺寸

    void Start()
    {
        InitializeGeoReference();
    }

    /// <summary>
    /// 初始化地理参考系统
    /// </summary>
    void InitializeGeoReference()
    {
        if (targetTerrain == null)
            targetTerrain = GetComponent<Terrain>();

        if (targetTerrain == null)
        {
            Debug.LogError("未找到地形组件！");
            return;
        }

        terrainSize = targetTerrain.terrainData.size;

        // 计算经纬度范围
        longitudeRange = topRightRef.geographicCoord.x - bottomLeftRef.geographicCoord.x;
        latitudeRange = topRightRef.geographicCoord.y - bottomLeftRef.geographicCoord.y;

        Debug.Log($"地理参考系统初始化完成 - 经度范围: {longitudeRange}, 纬度范围: {latitudeRange}");
    }

    /// <summary>
    /// 在指定经纬度位置生成预制体
    /// </summary>
    /// <param name="longitude">经度</param>
    /// <param name="latitude">纬度</param>
    /// <param name="heightOffset">高度偏移</param>
    /// <returns>生成的物体</returns>
    public GameObject SpawnPrefabAtGeoLocation(double longitude, double latitude, float heightOffset = 0f)
    {
        if (prefabToSpawn == null)
        {
            Debug.LogError("预制体未设置！");
            return null;
        }

        Vector3 worldPosition = GeoToWorldPosition(longitude, latitude, heightOffset);
        GameObject spawnedObject = Instantiate(prefabToSpawn, worldPosition, Quaternion.identity);

        Debug.Log($"在经纬度({longitude}, {latitude})生成物体，世界位置: {worldPosition}");
        return spawnedObject;
    }

    /// <summary>
    /// 将经纬度转换为Unity世界坐标[2,6](@ref)
    /// </summary>
    public Vector3 GeoToWorldPosition(double longitude, double latitude, float heightOffset = 0f)
    {
        // 计算相对于左下角的经纬度偏移比例
        double lonOffset = longitude - bottomLeftRef.geographicCoord.x;
        double latOffset = latitude - bottomLeftRef.geographicCoord.y;

        double xRatio = lonOffset / longitudeRange;  // 经度方向比例 (0-1)
        double zRatio = latOffset / latitudeRange;  // 纬度方向比例 (0-1)

        // 计算世界坐标
        float worldX = (float)(xRatio * terrainSize.x);
        float worldZ = (float)(zRatio * terrainSize.z);

        // 获取地形高度（考虑地形起伏）[8](@ref)
        float terrainHeight = targetTerrain.SampleHeight(new Vector3(worldX, 0, worldZ));
        float worldY = terrainHeight + heightOffset;

        return new Vector3(worldX, worldY, worldZ);
    }

    /// <summary>
    /// 批量生成多个点位[1](@ref)
    /// </summary>
    public void SpawnMultiplePrefabs(List<Vector2> geoLocations, float heightOffset = 0f)
    {
        foreach (Vector2 geoLoc in geoLocations)
        {
            SpawnPrefabAtGeoLocation(geoLoc.x, geoLoc.y, heightOffset);
        }
    }

    /// <summary>
    /// 设置地理参考点（用于校准）
    /// </summary>
    public void SetGeoReferencePoints(Vector2 bottomLeftGeo, Vector3 bottomLeftWorld,
                                     Vector2 topRightGeo, Vector3 topRightWorld)
    {
        bottomLeftRef = new GeoReferencePoint
        {
            geographicCoord = bottomLeftGeo,
            worldCoord = bottomLeftWorld
        };

        topRightRef = new GeoReferencePoint
        {
            geographicCoord = topRightGeo,
            worldCoord = topRightWorld
        };

        InitializeGeoReference();
    }

    /// <summary>
    /// 在编辑器模式下绘制调试图形
    /// </summary>
    void OnDrawGizmos()
    {
        if (!showDebugGizmos) return;

        if (targetTerrain != null)
        {
            // 绘制地形边界
            Gizmos.color = Color.green;
            Vector3 terrainPos = targetTerrain.transform.position;
            Gizmos.DrawWireCube(terrainPos + terrainSize * 0.5f, terrainSize);

            // 绘制参考点
            if (bottomLeftRef.worldCoord != Vector3.zero)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawSphere(bottomLeftRef.worldCoord, gizmoSphereSize);
            }

            if (topRightRef.worldCoord != Vector3.zero)
            {
                Gizmos.color = Color.blue;
                Gizmos.DrawSphere(topRightRef.worldCoord, gizmoSphereSize);
            }
        }
    }
}