using BurgerSim.Core.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BurgerSim.Game.UI.Xml
{
    public sealed class KitchenDragItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private RectTransform _rectTransform;
        private Canvas _canvas;
        private CanvasGroup _canvasGroup;
        private Vector2 _startPosition;

        public string BunType { get; private set; } = "Normál zsömle";

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            _canvas = GetComponentInParent<Canvas>();
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null)
                _canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        public void SetBunType(string bunType)
        {
            if (string.IsNullOrWhiteSpace(bunType))
                return;

            BunType = bunType;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_rectTransform == null)
                return;

            _startPosition = _rectTransform.anchoredPosition;
            _canvasGroup.blocksRaycasts = false;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_rectTransform == null)
                return;

            var scaleFactor = _canvas != null ? _canvas.scaleFactor : 1f;
            _rectTransform.anchoredPosition += eventData.delta / scaleFactor;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_rectTransform == null)
                return;

            _rectTransform.anchoredPosition = _startPosition;
            _canvasGroup.blocksRaycasts = true;
        }
    }
}
