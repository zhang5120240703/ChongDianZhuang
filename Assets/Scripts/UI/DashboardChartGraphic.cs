using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
internal sealed class DashboardChartGraphic : MonoBehaviour
{
    private static readonly Color Grid = new Color32(62, 86, 99, 144);
    private static readonly Color Baseline = new Color32(110, 138, 150, 175);
    private readonly List<Image> marks = new List<Image>();
    private int visible;
    private Vector2 plotSize;

    public void SetBars(IReadOnlyList<Vector4> values, float maximum, Color[] colors)
    {
        Begin();
        if (values.Count > 0)
        {
            float slot = plotSize.x / values.Count;
            float width = Mathf.Min(23f, slot * .63f);
            for (int index = 0; index < values.Count; index++)
            {
                float x = slot * (index + .5f);
                float bottom = 0f;
                for (int series = 0; series < 4; series++)
                {
                    float height = values[index][series] * plotSize.y / maximum;
                    if (height <= 0f) continue;
                    Mark(new Vector2(x, bottom + height * .5f), new Vector2(width, height), 0f, colors[series]);
                    bottom += height;
                }
            }
        }
        HideUnused();
    }

    public void SetTrend(IReadOnlyList<Vector2> points, Color trace, float threshold, Color warning)
    {
        Begin();
        if (threshold >= 0f && threshold <= 1f)
        {
            float y = plotSize.y * threshold;
            for (float x = 0f; x < plotSize.x; x += 11f)
                Segment(new Vector2(x, y), new Vector2(Mathf.Min(plotSize.x, x + 6f), y), 1f, warning);
        }

        if (points.Count > 0)
        {
            var previous = Vector2.Scale(points[0], plotSize);
            for (int index = 1; index < points.Count; index++)
            {
                var point = Vector2.Scale(points[index], plotSize);
                Segment(previous, point, 2.4f, trace);
                previous = point;
            }
            Mark(previous, new Vector2(5f, 5f), 45f, trace);
        }
        HideUnused();
    }

    private void Begin()
    {
        plotSize = ((RectTransform)transform).rect.size;
        visible = 0;
        for (int index = 0; index < 3; index++)
            Mark(new Vector2(plotSize.x * .5f, plotSize.y * index / 2f), new Vector2(plotSize.x, 1f),
                0f, index == 0 ? Baseline : Grid);
    }

    private void Segment(Vector2 a, Vector2 b, float thickness, Color tint)
    {
        var delta = b - a;
        if (delta.sqrMagnitude < .0001f) return;
        Mark((a + b) * .5f, new Vector2(delta.magnitude + .5f, thickness),
            Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, tint);
    }

    private void Mark(Vector2 center, Vector2 size, float degrees, Color tint)
    {
        if (visible == marks.Count)
        {
            var child = new GameObject("图形", typeof(RectTransform), typeof(Image));
            child.layer = gameObject.layer;
            child.transform.SetParent(transform, false);
            var graphic = child.GetComponent<Image>();
            graphic.raycastTarget = false;
            graphic.rectTransform.anchorMin = graphic.rectTransform.anchorMax = Vector2.zero;
            marks.Add(graphic);
        }

        var mark = marks[visible++];
        mark.color = tint;
        var rect = mark.rectTransform;
        rect.anchoredPosition = center;
        rect.sizeDelta = size;
        rect.localRotation = Quaternion.Euler(0, 0, degrees);
        if (!mark.gameObject.activeSelf) mark.gameObject.SetActive(true);
    }

    private void HideUnused()
    {
        for (int index = visible; index < marks.Count; index++)
            if (marks[index].gameObject.activeSelf) marks[index].gameObject.SetActive(false);
    }
}
