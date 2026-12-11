using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static ValeriusUI.NativeUI;

namespace ValeriusUI
{
    public static partial class UI
    {
        public sealed class Table<TKey>
        {
            private const float RowHeight = 33f, RowPitch = 35f, BodyX = 4f;
            private readonly Transform _root, _content;
            private readonly ScrollView _scroll;
            private readonly float _width, _minimumHeight;
            private readonly List<Action> _headers = new List<Action>();
            private readonly Dictionary<TKey, TableRow> _rows = new Dictionary<TKey, TableRow>();
            private readonly Column[] _columns;

            public sealed class Column
            {
                public readonly Rect Bounds;
                public readonly int FontSize;
                public readonly TextAnchor Alignment;
                public readonly bool Fit, Icon;
                public Column(Rect bounds, int fontSize = 16, TextAnchor alignment = TextAnchor.MiddleLeft,
                    bool fit = false, bool icon = false)
                { Bounds = bounds; FontSize = fontSize; Alignment = alignment; Fit = fit; Icon = icon; }
            }

            private sealed class TableRow
            {
                public Transform Root;
                public Text Rank;
                public Cell[] Cells;
            }

            private sealed class Cell
            {
                public Text Label;
                public Image Icon;
                public string Value, Prefab;
            }
            private readonly List<Image> _verticalLines = new List<Image>(), _horizontalLines = new List<Image>();
            private readonly Text _empty;
            public Transform Root => _root;

            public Table(Transform parent, Rect rect, IEnumerable<float> boundaries,
                Column[] columns, Func<Transform, Rect, float, Transform> createScroll, string emptyMessage)
            {
                _columns = columns;
                _root = CreatePanel(parent, rect, false).transform;
                _width = rect.width - 17f;
                _minimumHeight = rect.height - 47f;
                CreateImage(_root, NativeGridLine, new Rect(3, 39, _width - 6, 1));
                _content = createScroll(_root, new Rect(BodyX, 41, rect.width - 8, _minimumHeight), _minimumHeight);
                _scroll = _content.parent.GetComponent<ScrollView>();
                foreach (float x in boundaries)
                {
                    CreateImage(_root, NativeGridLine, new Rect(x, 4, 1, 37));
                    _verticalLines.Add(CreateImage(_content, NativeGridLine, new Rect(x - BodyX, 0, 1, _minimumHeight)));
                }
                _empty = CreateText(_content, emptyMessage, new Rect(4, 4, _width - 12, RowHeight),
                    16, null, NativeSecondaryText, TextAnchor.MiddleCenter);
            }

            public void AddHeader(Rect bounds, string label, Action sort, Func<bool> selected,
                Func<bool> ascending, bool enabled)
            {
                Header header = CreateHeader(_root, sort, label, bounds, enabled);
                _headers.Add(() => header.Set(selected(), ascending()));
            }

            private Rect RowBounds(int index) => new Rect(1, 2 + index * RowPitch, _width - 4, RowHeight);

            private TableRow AddRow()
            {
                Transform row = CreatePanel(_content, RowBounds(_rows.Count), false).transform;
                CreateImage(row, NativeWithAlpha(NativeRowColor, .26f), new Rect(0, 0, _width - 4, RowHeight));
                return new TableRow
                {
                    Root = row,
                    Rank = CreateText(row, "", new Rect(7, 0, 51, RowHeight), 16, null, Color.white, TextAnchor.MiddleCenter),
                    Cells = _columns.Select(column => new Cell()).ToArray()
                };
            }

            public void SetRows<T>(IReadOnlyList<T> entries, Func<T, TKey> key, Func<T, int, string> value,
                Func<T, int, string> icon = null)
            {
                ReconcileRows(_rows, entries, key, (entry, index) => AddRow(), (row, entry, index) =>
                {
                    for (int i = 0; i < _columns.Length; i++)
                        SetCell(row, i, value(entry, i) ?? "", icon?.Invoke(entry, i));
                }, row => row.Root.gameObject);
            }

            private void SetCell(TableRow row, int index, string value, string prefab)
            {
                Column column = _columns[index];
                Cell cell = row.Cells[index];
                Rect rect = column.Bounds;
                if (column.Icon && cell.Prefab != prefab)
                {
                    if (cell.Icon != null)
                        RemoveRow(cell.Icon.gameObject);
                    cell.Icon = CreateItemIcon(row.Root, prefab, new Rect(rect.x, 6, 21, 21));
                    cell.Prefab = prefab;
                }
                if (cell.Icon != null)
                { rect.x += 25f; rect.width -= 25f; }
                if (column.Fit && cell.Label != null && cell.Value != value)
                {
                    // FitText installs a tooltip on the label; replace just that label, not the row.
                    RemoveRow(cell.Label.gameObject);
                    cell.Label = null;
                }
                if (cell.Label == null)
                {
                    cell.Label = CreateText(row.Root, value, rect, column.FontSize, null, Color.white, column.Alignment);
                    if (column.Fit)
                        FitText(cell.Label, _root, rect.width);
                }
                else if (!column.Fit && cell.Value != value)
                    cell.Label.text = value;
                SetRect(cell.Label.gameObject, rect);
                cell.Value = value;
            }

            public void SetOrder(IReadOnlyList<TKey> entries, Func<int, int, string> rank)
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    TableRow row = _rows[entries[i]];
                    SetRect(row.Root.gameObject, RowBounds(i));
                    string caption = rank(i, entries.Count);
                    if (row.Rank.text != caption)
                        row.Rank.text = caption;
                }
                foreach (Action update in _headers)
                    update();
                UpdateExtent(entries.Count);
            }

            private void UpdateExtent(int count)
            {
                float height = Mathf.Max(_minimumHeight, count * RowPitch + 4f);
                _scroll.SetContentHeight(height);
                _empty.gameObject.SetActive(count == 0);
                foreach (Image line in _verticalLines)
                {
                    Vector2 size = line.rectTransform.sizeDelta;
                    if (size.y != height)
                        line.rectTransform.sizeDelta = new Vector2(size.x, height);
                }
                int index = 0;
                for (float y = RowPitch + 1f; y < height; y += RowPitch, index++)
                {
                    if (index == _horizontalLines.Count)
                    {
                        Image line = CreateImage(_content, NativeGridLine, new Rect(0, y, _width - 7f, 1));
                        line.transform.SetSiblingIndex(_verticalLines.Count + index);
                        _horizontalLines.Add(line);
                    }
                    _horizontalLines[index].gameObject.SetActive(true);
                }
                for (; index < _horizontalLines.Count; index++)
                    _horizontalLines[index].gameObject.SetActive(false);
            }
        }
    }
}
