using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class WarehouseUI : UIBase
    {
        private static readonly Color ShelfColor = new(0.94f, 0.94f, 0.94f, 1f);
        private static readonly Color SelectionColor = new(0.75f, 0.75f, 0.75f, 1f);
        private TMP_FontAsset _font;
        private Column[] _columns;
        private Button _storeMaterials;
        private Player.PlayerItem _items;
        private int _activeColumn;

        private sealed class Column
        {
            public ScrollRect Scroll;
            public TextMeshProUGUI Empty;
            public readonly List<(Button button, Action transfer)> Rows = new();
            public int SelectedIndex;
        }

        public static WarehouseUI Create(Transform parent, TMP_FontAsset font)
        {
            RectTransform container = AddRect(parent, "Warehouse UI", Vector2.zero, Vector2.one);
            container.gameObject.SetActive(false);
            Canvas canvas = container.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            container.gameObject.AddComponent<GraphicRaycaster>();
            WarehouseUI warehouse = container.gameObject.AddComponent<WarehouseUI>();
            warehouse.topLayer = 12;
            warehouse._font = font;
            warehouse.Build(container);
            return warehouse;
        }

        public void Open()
        {
            var player = Player.Player.Instance;
            _items = player.playerItem;
            _activeColumn = 0;
            foreach (Column column in _columns)
            {
                column.SelectedIndex = 0;
            }

            gameObject.SetActive(true);
            Refresh();
            foreach (Column column in _columns)
            {
                column.Scroll.verticalNormalizedPosition = 1f;
            }

            GameManager.UIManager.RegisterUI(this);
            player.playerMovement.canMove = false;
            player.playerMovement.StopPlayer();
        }

        private void Update()
        {
            if (!top)
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.T) && _storeMaterials.interactable)
            {
                StoreMaterials();
                return;
            }

            Column column = _columns[_activeColumn];
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow))
            {
                _activeColumn = Input.GetKeyDown(KeyCode.LeftArrow) ? 0 : 1;
                column = _columns[_activeColumn];
            }
            else if (Input.GetKeyDown(KeyCode.UpArrow) && column.SelectedIndex > 0)
            {
                column.SelectedIndex--;
            }
            else if (Input.GetKeyDown(KeyCode.DownArrow) && column.SelectedIndex < column.Rows.Count - 1)
            {
                column.SelectedIndex++;
            }
            else if (Input.GetKeyDown(KeyCode.Space) && column.Rows.Count > 0)
            {
                Transfer(column.Rows[column.SelectedIndex].transfer);
                return;
            }
            else
            {
                return;
            }

            HighlightSelection();
            RevealSelection(column);
        }

        private void Build(RectTransform root)
        {
            AddBackground(root, new Color(0f, 0f, 0f, 0.62f));
            RectTransform panel = AddRect(root, "Warehouse panel", new Vector2(0.14f, 0.12f), new Vector2(0.86f, 0.88f));
            AddBackground(panel, Color.white);
            TextMeshProUGUI title = AddText(panel, "창고", new Vector2(0.05f, 0.85f), new Vector2(0.95f, 0.98f), 54f);
            title.fontStyle = FontStyles.Bold;
            _columns = new[]
            {
                BuildColumn(panel, "배낭", "배낭이 비어 있습니다.", 0.05f, 0.48f),
                BuildColumn(panel, "창고", "창고가 비어 있습니다.", 0.52f, 0.95f)
            };

            _storeMaterials = AddButton(panel, "전체 저장(T)", new Vector2(0.05f, 0.03f), new Vector2(0.46f, 0.13f), 32f);
            _storeMaterials.onClick.AddListener(StoreMaterials);
        }

        private Column BuildColumn(RectTransform panel, string heading, string emptyText, float left, float right)
        {
            RectTransform shelf = AddRect(panel, heading, new Vector2(left, 0.16f), new Vector2(right, 0.84f));
            AddBackground(shelf, ShelfColor);
            AddText(shelf, heading, new Vector2(0.05f, 0.84f), new Vector2(0.95f, 0.98f), 40f);
            Vector2 listMin = new(0.05f, 0.04f);
            Vector2 listMax = new(0.95f, 0.82f);
            RectTransform list = AddRect(shelf, "Items", listMin, listMax);
            AddBackground(list, Color.clear);
            ScrollRect scroll = list.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 45f;
            RectTransform viewport = AddRect(list, "Viewport", Vector2.zero, Vector2.one);
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = AddRect(viewport, "Content", new Vector2(0f, 1f), Vector2.one);
            content.pivot = new Vector2(0.5f, 1f);
            VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 6f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;

            TextMeshProUGUI empty = AddText(shelf, emptyText, listMin, listMax, 34f);
            return new Column { Scroll = scroll, Empty = empty };
        }

        private void Refresh()
        {
            PopulateColumn(_columns[0], _items.OwnedMushes, _items.OwnedItems, _items.goldFragments, true);
            PopulateColumn(_columns[1], _items.StoredMushes, _items.StoredItems, _items.StoredGoldFragments, false);
            _storeMaterials.interactable = _items.goldFragments > 0 || _items.OwnedMushes.Count > 0;
            HighlightSelection();
        }

        private void PopulateColumn(Column column, Dictionary<Database.MushId, int> mushrooms,
            Dictionary<Database.ItemId, int> items, int gold, bool toStorage)
        {
            foreach (var row in column.Rows)
            {
                row.button.gameObject.SetActive(false);
                Destroy(row.button.gameObject);
            }

            column.Rows.Clear();
            if (gold > 0)
            {
                AddRow(column, "금빛 조각", gold, toStorage, () => _items.TransferGold(toStorage));
            }

            foreach (var entry in mushrooms)
            {
                if (entry.Value > 0)
                {
                    AddRow(column, _items.GetMushName(entry.Key), entry.Value, toStorage,
                        () => _items.TransferMush(entry.Key, toStorage));
                }
            }

            foreach (var entry in items)
            {
                if (entry.Value > 0)
                {
                    AddRow(column, _items.GetItemName(entry.Key), entry.Value, toStorage,
                        () => _items.TransferItem(entry.Key, toStorage));
                }
            }

            bool isEmpty = column.Rows.Count == 0;
            column.SelectedIndex = Mathf.Clamp(column.SelectedIndex, 0, Mathf.Max(0, column.Rows.Count - 1));
            column.Scroll.gameObject.SetActive(!isEmpty);
            column.Empty.gameObject.SetActive(isEmpty);
            LayoutRebuilder.ForceRebuildLayoutImmediate(column.Scroll.content);
        }

        private void AddRow(Column column, string name, int count, bool toStorage, Action transfer)
        {
            int index = column.Rows.Count;
            string direction = toStorage ? "보관" : "꺼내기";
            Button button = AddButton(column.Scroll.content, $"{name} x{count}   {direction}", Vector2.zero, Vector2.one, 32f);
            button.gameObject.AddComponent<LayoutElement>().preferredHeight = 58f;
            button.onClick.AddListener(() =>
            {
                _activeColumn = toStorage ? 0 : 1;
                column.SelectedIndex = index;
                Transfer(transfer);
            });
            column.Rows.Add((button, transfer));
        }

        private void StoreMaterials()
        {
            _items.StoreMaterials();
            Refresh();
            RevealSelection(_columns[_activeColumn]);
        }

        private void Transfer(Action transfer)
        {
            transfer();
            Refresh();
            RevealSelection(_columns[_activeColumn]);
        }

        private void HighlightSelection()
        {
            for (int side = 0; side < _columns.Length; side++)
            {
                Column column = _columns[side];
                for (int index = 0; index < column.Rows.Count; index++)
                {
                    column.Rows[index].button.image.color = side == _activeColumn && index == column.SelectedIndex
                        ? SelectionColor
                        : Color.white;
                }
            }
        }

        private static void RevealSelection(Column column)
        {
            if (column.Rows.Count == 0)
            {
                return;
            }

            ScrollRect scroll = column.Scroll;
            float overflow = scroll.content.rect.height - scroll.viewport.rect.height;
            if (overflow <= 0f)
            {
                return;
            }

            var row = (RectTransform)column.Rows[column.SelectedIndex].button.transform;
            float top = -row.anchoredPosition.y - row.rect.height * row.pivot.y;
            float bottom = top + row.rect.height;
            float offset = (1f - scroll.verticalNormalizedPosition) * overflow;
            float target = Mathf.Clamp(offset, bottom - scroll.viewport.rect.height, top);
            scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(target / overflow);
        }

        private Button AddButton(RectTransform parent, string label, Vector2 min, Vector2 max, float size)
        {
            RectTransform rect = AddRect(parent, label, min, max);
            Image background = AddBackground(rect, Color.white);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            AddText(rect, label, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f), size);
            return button;
        }

        private TextMeshProUGUI AddText(RectTransform parent, string value, Vector2 min, Vector2 max, float size)
        {
            RectTransform rect = AddRect(parent, value, min, max);
            TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = _font;
            label.text = value;
            label.color = Color.black;
            label.fontSize = size;
            label.fontSizeMin = 15f;
            label.fontSizeMax = size;
            label.enableAutoSizing = true;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            return label;
        }

        private static Image AddBackground(RectTransform rect, Color color)
        {
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private static RectTransform AddRect(Transform parent, string name, Vector2 min, Vector2 max)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }
    }
}
