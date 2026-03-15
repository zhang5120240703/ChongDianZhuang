using System;
using System.Collections.Generic;
using Newtonsoft.Json;

// ==========================================
// 契约层：与云端 FastAPI 绝对同构的 C# 数据类
// ==========================================

[Serializable]
public class SparePart
{
    [JsonProperty("part_number")] public string PartNumber;
    [JsonProperty("quantity")] public int Quantity;
}

[Serializable]
public class RootCause
{
    [JsonProperty("component")] public string Component;
    [JsonProperty("description")] public string Description;
}

[Serializable]
public class Consequence
{
    [JsonProperty("timeline")] public string Timeline;
    [JsonProperty("impact")] public string Impact;
}

[Serializable]
public class DispatchPlan
{
    [JsonProperty("action_required")] public string ActionRequired;
    [JsonProperty("required_tools")] public List<string> RequiredTools;
    [JsonProperty("spare_parts_list")] public List<SparePart> SparePartsList;
    [JsonProperty("technician_qualification")] public string TechnicianQualification;
}

[Serializable]
public class AgentDiagnosis
{
    [JsonProperty("root_cause")] public RootCause RootCause;
    [JsonProperty("consequence")] public Consequence Consequence;
    [JsonProperty("precision_dispatch_plan")] public DispatchPlan PrecisionDispatchPlan;
}

// 这就是你的 HolographicController 正在拼命寻找的核心数据结构！
[Serializable]
public class TwinSystemPayload
{
    [JsonProperty("event_id")] public string EventId;
    [JsonProperty("device_id")] public string DeviceId;
    [JsonProperty("timestamp")] public string Timestamp;
    [JsonProperty("severity_level")] public string SeverityLevel;
    [JsonProperty("twin_visual_target")] public string TwinVisualTarget;
    [JsonProperty("agent_diagnosis_result")] public AgentDiagnosis AgentDiagnosisResult;
}