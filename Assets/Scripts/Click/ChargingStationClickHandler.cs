using UnityEngine;
using UnityEngine.SceneManagement;

public class ChargingStationClickHandler : MonoBehaviour
{
    [Header("站点ID")]
    public string StationID;

    [Header("鼠标效果")]
    public Material normalMaterial;
    public Material highlightMaterial;

    private Renderer stationRenderer;

    void Start()
    {
        stationRenderer = GetComponent<Renderer>();
        if (stationRenderer != null && normalMaterial != null)
        {
            stationRenderer.material = normalMaterial;
        }
    }

    void OnMouseEnter()
    {
        if (highlightMaterial != null && stationRenderer != null)
        {
            stationRenderer.material = highlightMaterial;
        }
    }

    void OnMouseExit()
    {
        if (normalMaterial != null && stationRenderer != null)
        {
            stationRenderer.material = normalMaterial;
        }
    }

    void OnMouseDown()
    {
        HandleClick();
    }

    public void HandleClick()
    {
        if (string.IsNullOrEmpty(StationID))
        {
            Debug.LogError("充电站未设置StationID");
            return;
        }

        // 统一使用DataManager管理选中状态
        DataManager.Instance.SelectedStationID = StationID;
        // 跳转到监控场景
        SceneManager.LoadScene("MonitoringScene");
    }
}