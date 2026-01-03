using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Collections.Generic;
using System;

public class DataManager : MonoBehaviour
{
    public static DataManager Instance { get; private set; }

    // 统一管理选中站点ID
    public string SelectedStationID { get; set; }
    public ChargingStationData SelectedStationData { get; private set; }

    [Header("API配置")]
    public string apiBaseURL = "https://your-charging-platform.com/api";//后续需要改为传感器的api
    public string apiKey = "your-api-key";
    public float dataRefreshInterval = 10f;

    [Header("缓存设置")]
    public bool enableCaching = true;
    public float cacheExpiryTime = 30f;

    private Dictionary<string, ChargingStationData> stationCache = new Dictionary<string, ChargingStationData>();
    private Dictionary<string, DateTime> cacheTimestamps = new Dictionary<string, DateTime>();
    private Dictionary<string, bool> pendingRequests = new Dictionary<string, bool>();

    public event Action<string, ChargingStationData> OnStationDataUpdated;
    public event Action<string, string> OnDataRequestFailed;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            StartCoroutine(AutoRefreshData());
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void GetStationDataByID(string stationID, Action<ChargingStationData> callback, bool forceRefresh = false)
    {
        if (!forceRefresh && enableCaching && IsCacheValid(stationID))
        {
            callback?.Invoke(stationCache[stationID]);
            return;
        }

        if (pendingRequests.ContainsKey(stationID) && pendingRequests[stationID])
        {
            StartCoroutine(WaitAndRetry(stationID, callback, forceRefresh));
            return;
        }

        pendingRequests[stationID] = true;
        StartCoroutine(FetchStationDataFromAPI(stationID, callback));
    }

    private IEnumerator FetchStationDataFromAPI(string stationID, Action<ChargingStationData> callback)
    {
        string url = $"{apiBaseURL}/stations/{stationID}?apikey={apiKey}";

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = 10;
            yield return request.SendWebRequest();

            pendingRequests[stationID] = false;

            if (request.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    string jsonData = request.downloadHandler.text;
                    ChargingStationData stationData = JsonUtility.FromJson<ChargingStationData>(jsonData);

                    UpdateCache(stationID, stationData);
                    OnStationDataUpdated?.Invoke(stationID, stationData);
                    callback?.Invoke(stationData);
                }
                catch (Exception e)
                {
                    Debug.LogError($"数据解析失败: {e.Message}");
                    OnDataRequestFailed?.Invoke(stationID, "数据解析错误");
                    callback?.Invoke(null);
                }
            }
            else
            {
                Debug.LogError($"API请求失败: {request.error}");
                OnDataRequestFailed?.Invoke(stationID, $"网络错误: {request.error}");

                if (stationCache.ContainsKey(stationID))
                {
                    callback?.Invoke(stationCache[stationID]);
                }
                else
                {
                    callback?.Invoke(null);
                }
            }
        }
    }

    private bool IsCacheValid(string stationID)
    {
        return stationCache.ContainsKey(stationID) &&
               cacheTimestamps.ContainsKey(stationID) &&
               (DateTime.Now - cacheTimestamps[stationID]).TotalSeconds < cacheExpiryTime;
    }

    private void UpdateCache(string stationID, ChargingStationData data)
    {
        stationCache[stationID] = data;
        cacheTimestamps[stationID] = DateTime.Now;
    }

    private IEnumerator AutoRefreshData()
    {
        while (true)
        {
            yield return new WaitForSeconds(dataRefreshInterval);

            foreach (string stationID in new List<string>(stationCache.Keys))
            {
                if (!IsCacheValid(stationID))
                {
                    GetStationDataByID(stationID, null, false);
                }
            }
        }
    }

    private IEnumerator WaitAndRetry(string stationID, Action<ChargingStationData> callback, bool forceRefresh)
    {
        yield return new WaitForSeconds(1f);
        GetStationDataByID(stationID, callback, forceRefresh);
    }

    public void ClearCache(string stationID = null)
    {
        if (stationID == null)
        {
            stationCache.Clear();
            cacheTimestamps.Clear();
        }
        else
        {
            stationCache.Remove(stationID);
            cacheTimestamps.Remove(stationID);
        }
    }
}