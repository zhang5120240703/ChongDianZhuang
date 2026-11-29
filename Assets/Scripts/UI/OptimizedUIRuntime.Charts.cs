using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public partial class OptimizedUIRuntime
{
    private const float TrendSeconds = 60f;
    private const float PlotLeft = 39f;
    private const float PlotTop = 46f;
    private const float PlotHeight = 79f;
    private const float ChartHeight = 154f;

    [SerializeField] private bool showCharts;

    private ChartCard stationBars, powerChart, temperatureChart;
    private Vector4[] stationCounts;
    private readonly Dictionary<UIClick, int> stationChartIndices = new Dictionary<UIClick, int>();
    private readonly Dictionary<string, RecentSamples> temperatures = new Dictionary<string, RecentSamples>();
    private readonly RecentSamples powerSamples = new RecentSamples();
    private readonly Color[] stackColors = { Mint, Blue, Rose, Muted };

    private sealed class ChartCard
    {
        public RectTransform Panel;
        public DashboardChartGraphic Graphic;
        public TMP_Text[] Ticks;
        public TMP_Text Empty, Earlier;
        public float PlotWidth;
        public readonly List<Vector2> Plot = new List<Vector2>(64);
    }

    private sealed class RecentSamples
    {
        public readonly List<Vector2> Values = new List<Vector2>(64);
        private DateTime lastTimestamp;

        public void Record(DateTime timestamp, float now, float value)
        {
            if (timestamp == default || timestamp == lastTimestamp || float.IsNaN(value) || float.IsInfinity(value))
                return;
            if (timestamp < lastTimestamp) Values.Clear();
            lastTimestamp = timestamp;
            while (Values.Count > 0 && (Values.Count >= 64 || now - Values[0].x > TrendSeconds))
                Values.RemoveAt(0);
            Values.Add(new Vector2(now, value));
        }
    }

    private ChartCard BuildChart(RectTransform above, string title, string unit, bool trend)
    {
        float width = above.sizeDelta.x;
        var panel = SurfaceRect(title, above, Line);
        Place(panel, Vector2.zero, TopLeft, new Vector2(0, -14), new Vector2(width, ChartHeight));
        Stretch(SurfaceRect("图表底色", panel, Surface, false), Vector2.one, -Vector2.one);

        Label(panel, title, 17, Ink, 17, 9, width - 142, 27, true);
        Label(panel, unit, 13, Muted, width - 130, 9, 112, 27, false, TextAlignmentOptions.MidlineRight);
        var plot = Empty("绘图区", panel);
        float plotWidth = width - PlotLeft - 20;
        At(plot, PlotLeft, PlotTop, plotWidth, PlotHeight);
        var graphic = plot.gameObject.AddComponent<DashboardChartGraphic>();

        var chart = new ChartCard
        {
            Panel = panel,
            Graphic = graphic,
            PlotWidth = plotWidth,
            Ticks = new TMP_Text[3],
            Empty = Label(panel, "等待数据", 15, Muted, PlotLeft, PlotTop, plotWidth, PlotHeight,
                false, TextAlignmentOptions.Center)
        };
        for (int index = 0; index < chart.Ticks.Length; index++)
            chart.Ticks[index] = Label(panel, "—", 12, Muted, 4, PlotTop + index * PlotHeight / 2f - 9f,
                30, 18, false, TextAlignmentOptions.MidlineRight);

        if (trend)
        {
            chart.Earlier = Label(panel, "60 秒前", 12, Muted, PlotLeft, 130, 100, 18);
            Label(panel, "现在", 12, Muted, width - 90, 130, 70, 18, false, TextAlignmentOptions.MidlineRight);
        }
        return chart;
    }

    private void IndexChartStations()
    {
        if (stationBars == null) return;
        var markers = new HashSet<UIClick>();
        foreach (var location in mapModels.Values)
            if (location.Marker != null) markers.Add(location.Marker);
        var ordered = new List<UIClick>(markers);
        ordered.Sort((a, b) => StationOrder(a).CompareTo(StationOrder(b)));
        stationCounts = new Vector4[ordered.Count];
        if (ordered.Count == 0) return;

        float slot = stationBars.PlotWidth / ordered.Count;
        int labelInterval = Mathf.Max(1, Mathf.CeilToInt(ordered.Count / 12f));
        for (int index = 0; index < ordered.Count; index++)
        {
            stationChartIndices[ordered[index]] = index;
            if (index % labelInterval != 0) continue;
            Label(stationBars.Panel, (index + 1).ToString(), 11, Muted, PlotLeft + (index + .5f) * slot - 11f,
                130, 22, 18, false, TextAlignmentOptions.Center);
        }
    }

    private static int StationOrder(UIClick marker) => marker.ChargerScene.transform.parent.GetSiblingIndex();

    private void RefreshStationBars()
    {
        if (stationCounts == null || stationCounts.Length == 0) return;
        Array.Clear(stationCounts, 0, stationCounts.Length);
        int mapped = 0;
        foreach (var item in equipment)
        {
            if (!mapModels.TryGetValue(item.gunData.gunID, out var location) || location.Marker == null ||
                !stationChartIndices.TryGetValue(location.Marker, out int index)) continue;
            var state = GetState(item);
            int series = state == EquipmentState.Charging ? 0 : state == EquipmentState.Idle ? 1 : (int)state;
            stationCounts[index][series]++;
            mapped++;
        }

        float maximum = 2f;
        foreach (var counts in stationCounts)
            maximum = Mathf.Max(maximum, counts.x + counts.y + counts.z + counts.w);
        maximum = Mathf.Ceil(maximum / 2f) * 2f;
        stationBars.Empty.gameObject.SetActive(mapped == 0);
        if (mapped > 0) SetTicks(stationBars, 0f, maximum);
        stationBars.Graphic.SetBars(stationCounts, maximum, stackColors);
    }

    private void RecordChartSamples(ChargingStationData data, float now)
    {
        if (data?.electricParams != null)
            powerSamples.Record(data.lastUpdateTime, now, data.electricParams.power);
        foreach (var item in equipment)
        {
            if (item.sensorData == null) continue;
            var id = item.gunData.gunID;
            if (!temperatures.TryGetValue(id, out var series))
            {
                series = new RecentSamples();
                temperatures.Add(id, series);
            }
            series.Record(item.sensorData.lastSensorUpdate, now, item.sensorData.temperature);
        }
    }

    private static void RefreshTrend(ChartCard chart, RecentSamples history, float now, float minimumSpan, Color trace,
        float? warning = null)
    {
        var values = history?.Values;
        int first = 0, count = values?.Count ?? 0;
        while (first < count && now - values[first].x > TrendSeconds) first++;
        chart.Plot.Clear();
        chart.Empty.gameObject.SetActive(first == count);
        if (first == count)
        {
            foreach (var tick in chart.Ticks) tick.text = "—";
            chart.Earlier.text = "60 秒前";
            chart.Graphic.SetTrend(chart.Plot, trace, -1f, Amber);
            return;
        }

        float low = values[first].y, high = low;
        for (int index = first + 1; index < count; index++)
        {
            low = Mathf.Min(low, values[index].y);
            high = Mathf.Max(high, values[index].y);
        }
        float step = Mathf.Max(high - low, minimumSpan) / 2f;
        float digit = Mathf.Pow(10f, Mathf.Floor(Mathf.Log10(step)));
        step = Mathf.Ceil(step / digit) * digit;
        float bottom = Mathf.Floor((low - step * .15f) / step) * step;
        float top = Mathf.Max(bottom + 2f * step, Mathf.Ceil((high + step * .15f) / step) * step);
        SetTicks(chart, bottom, top);

        float seconds = Mathf.Clamp(Mathf.Ceil(now - values[first].x), 10f, TrendSeconds);
        chart.Earlier.text = $"{seconds:0} 秒前";
        for (int index = first; index < count; index++)
        {
            var point = values[index];
            chart.Plot.Add(new Vector2(1f - (now - point.x) / seconds, (point.y - bottom) / (top - bottom)));
        }
        if (warning.HasValue && values[count - 1].y >= warning.Value) trace = Amber;
        float threshold = warning.HasValue ? (warning.Value - bottom) / (top - bottom) : -1f;
        chart.Graphic.SetTrend(chart.Plot, trace, threshold, Amber);
    }

    private static void SetTicks(ChartCard chart, float bottom, float top)
    {
        for (int index = 0; index < chart.Ticks.Length; index++)
            chart.Ticks[index].text = Mathf.Lerp(top, bottom, index / 2f).ToString("0.#");
    }
}
