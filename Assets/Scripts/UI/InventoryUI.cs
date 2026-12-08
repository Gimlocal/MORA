using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public abstract class InventoryUI : UIBase
    {
        protected List<GameObject> ItemButtons = new();
        protected int SelectedIndex = 0;
        [SerializeField] private ScrollRect scrollRect;
        private TextMeshProUGUI _emptyLabel;

        protected void ShowEmptyList(bool isEmpty, string message, TMP_FontAsset font)
        {
            if (_emptyLabel == null && isEmpty)
            {
                var label = new GameObject("Empty list", typeof(RectTransform), typeof(TextMeshProUGUI));
                label.transform.SetParent(scrollRect.transform, false);
                _emptyLabel = label.GetComponent<TextMeshProUGUI>();
                RectTransform rect = _emptyLabel.rectTransform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = new Vector2(12f, 0f);
                rect.offsetMax = new Vector2(-12f, 0f);
                _emptyLabel.font = font;
                _emptyLabel.fontSize = 24f;
                _emptyLabel.color = Color.black;
                _emptyLabel.alignment = TextAlignmentOptions.Center;
                _emptyLabel.raycastTarget = false;
                _emptyLabel.text = message;
            }

            if (_emptyLabel != null)
            {
                _emptyLabel.gameObject.SetActive(isEmpty);
            }

            scrollRect.enabled = !isEmpty;
            scrollRect.viewport.gameObject.SetActive(!isEmpty);
            if (scrollRect.verticalScrollbar != null)
            {
                scrollRect.verticalScrollbar.gameObject.SetActive(!isEmpty);
            }
        }
        
        private void Update()
        {
            if (top)
            {
                ManageMoveSelection();
                Act();
            }
        }

        protected abstract void Act();
        
        protected virtual void ManageMoveSelection()
        {
            if (Input.GetKeyDown(KeyCode.DownArrow))
            {
                MoveSelection(1);
            }
            else if (Input.GetKeyDown(KeyCode.UpArrow))
            {
                MoveSelection(-1);
            }
        }
        
        protected abstract void MoveSelection(int direction);
        
        protected void HighlightSelectedItem()
        {
            for (int i = 0; i < ItemButtons.Count; i++)
            {
                var image = ItemButtons[i].GetComponent<Image>();
                image.color = (i == SelectedIndex) ? Color.gray : Color.white;
            }
            ScrollToSelected();
        }
        
        private void ScrollToSelected()
        {
            if (SelectedIndex < 0 || SelectedIndex >= ItemButtons.Count || scrollRect.verticalScrollbar == null)
            {
                return;
            }

            var selected = ItemButtons[SelectedIndex].GetComponent<RectTransform>();
            var viewport = scrollRect.viewport;
            var content = scrollRect.content;
            
            float itemHeight = selected.rect.height;
            float contentHeight = content.rect.height;
            float viewportHeight = viewport.rect.height;
            
            if (contentHeight <= viewportHeight)
            {
                return;
            }

            float step = itemHeight / (contentHeight - viewportHeight);
            
            Vector3 itemWorldPos = selected.position;
            Vector3 itemLocalPos = viewport.InverseTransformPoint(itemWorldPos);
            
            if (itemLocalPos.y >= viewport.rect.height * 0.5f)
            {
                scrollRect.verticalScrollbar.value = Mathf.Clamp01(scrollRect.verticalScrollbar.value + step);
            }
            else if (itemLocalPos.y <= -viewport.rect.height * 0.5f)
            {
                scrollRect.verticalScrollbar.value = Mathf.Clamp01(scrollRect.verticalScrollbar.value - step);
            }

        }
    }
}
