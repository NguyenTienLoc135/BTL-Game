using System;
using System.Collections.Generic;
using BTLGame.Board;
using BTLGame.Cards;
using BTLGame.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BTLGame.Presentation
{
    /// <summary>
    /// Chế độ chọn ô ngay trên bàn cờ (dịch chuyển, thẻ gây hại): các ô được phép chọn bấp bênh nhẹ, ô dưới chuột nhô cao hơn,
    /// bấm vào ô thì phát TileChosen. Không popup che bàn: dịch chuyển chỉ có dải nhắc nhỏ; thẻ gây hại có một "lá thẻ" gọn giữa bàn
    /// cho biết vừa rút thẻ gì, tác dụng, và mục tiêu đang trỏ vào. Chỉ là presentation.
    /// </summary>
    public sealed class TeleportPicker : MonoBehaviour, ITilePickerUi
    {
        [SerializeField] private GameObject _banner;
        [SerializeField] private Text _message;
        [SerializeField] private Button _skipButton;
        [SerializeField] private Button _otherButton;
        [SerializeField] private GameObject _cardPanel;
        [SerializeField] private Text _cardTitle;
        [SerializeField] private Text _cardText;
        [SerializeField] private Text _cardHint;
        [SerializeField] private Button _cardOtherButton;
        [SerializeField] private EventCardCatalog _cardCatalog;
        [SerializeField] private float _bobHeight = 0.22f;
        [SerializeField] private float _hoverHeight = 0.5f;

        public event Action<int> TileChosen;
        public event Action SkipRequested;
        public event Action OtherActionsRequested;

        /// <summary>Phát khi một lá thẻ gây hại vừa hiện (cho âm thanh rút thẻ).</summary>
        public event Action CardShown;

        private sealed class Bobbing
        {
            public int TileId;
            public Bounds Area;
            public readonly List<Transform> Parts = new List<Transform>();
            public readonly List<Vector3> Home = new List<Vector3>();
        }

        private readonly List<Bobbing> _tiles = new List<Bobbing>();
        private readonly Dictionary<int, string> _targetLabels = new Dictionary<int, string>();
        private float _startedAt;
        private string _hintDefault = string.Empty;

        public bool IsPicking => _tiles.Count > 0;

        private void Awake()
        {
            if (_skipButton != null) _skipButton.onClick.AddListener(() => SkipRequested?.Invoke());
            if (_otherButton != null) _otherButton.onClick.AddListener(() => OtherActionsRequested?.Invoke());
            if (_cardOtherButton != null) _cardOtherButton.onClick.AddListener(() => OtherActionsRequested?.Invoke());
            if (_banner != null) _banner.SetActive(false);
            if (_cardPanel != null) _cardPanel.SetActive(false);
        }

        public void ShowTilePicker(string message, IReadOnlyList<int> tileIds, bool canSkip, bool hasOtherActions)
        {
            HideTilePicker();
            BeginBobbing(tileIds);
            if (_message != null) _message.text = message;
            if (_skipButton != null) _skipButton.gameObject.SetActive(canSkip);
            if (_otherButton != null) _otherButton.gameObject.SetActive(hasOtherActions);
            // Chỉ có một nút thì đặt giữa dải; hai nút thì chia hai bên.
            PlaceButton(_skipButton, canSkip && hasOtherActions ? -170f : 0f);
            PlaceButton(_otherButton, canSkip && hasOtherActions ? 170f : 0f);
            if (_banner != null) _banner.SetActive(true);
        }

        private static void PlaceButton(Button button, float x)
        {
            if (button == null) return;
            var rect = (RectTransform)button.transform;
            rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
        }

        public void ShowCardPicker(EventCardId card, IReadOnlyList<int> tileIds, IReadOnlyList<string> targetLabels, bool hasOtherActions)
        {
            HideTilePicker();
            BeginBobbing(tileIds);
            for (int i = 0; i < tileIds.Count && i < targetLabels.Count; i++) _targetLabels[tileIds[i]] = targetLabels[i];

            string title = card.ToString();
            string description = string.Empty;
            if (_cardCatalog != null && _cardCatalog.TryGet(card, out EventCardData data))
            {
                title = data.Title;
                description = data.Description;
            }

            _hintDefault = (int)card == 2 ? "Chọn thành phố của đối thủ để hạ 1 cấp." : (int)card == 9 ? "Chọn thành phố của đối thủ để phá." : "Chọn thành phố của đối thủ để cúp điện.";
            if (_cardTitle != null) _cardTitle.text = "BẠN RÚT ĐƯỢC THẺ: " + title.ToUpperInvariant();
            if (_cardText != null) _cardText.text = description;
            if (_cardHint != null) _cardHint.text = _hintDefault;
            if (_cardOtherButton != null) _cardOtherButton.gameObject.SetActive(hasOtherActions);
            if (_cardPanel != null) _cardPanel.SetActive(true);
            CardShown?.Invoke();
        }

        public void HideTilePicker()
        {
            foreach (var item in _tiles)
                for (int i = 0; i < item.Parts.Count; i++)
                    if (item.Parts[i] != null) item.Parts[i].position = item.Home[i];
            _tiles.Clear();
            _targetLabels.Clear();
            if (_banner != null) _banner.SetActive(false);
            if (_cardPanel != null) _cardPanel.SetActive(false);
        }

        private void BeginBobbing(IReadOnlyList<int> tileIds)
        {
            var wanted = new HashSet<int>(tileIds);
            var labels = GameObject.Find("Labels");
            foreach (var view in FindObjectsByType<BoardTileView>(FindObjectsInactive.Exclude))
            {
                if (!wanted.Contains(view.TileId)) continue;
                var body = view.transform.Find("Body");
                var renderer = body != null ? body.GetComponent<Renderer>() : null;
                if (renderer == null) continue;

                var item = new Bobbing { TileId = view.TileId, Area = renderer.bounds };
                item.Parts.Add(view.transform);
                // Chữ/hình in nằm trên một canvas chung: nhấc theo những thứ nằm trong phạm vi ô.
                if (labels != null)
                {
                    foreach (Transform label in labels.transform)
                        if (Inside(item.Area, label.position)) item.Parts.Add(label);
                }

                foreach (var part in item.Parts) item.Home.Add(part.position);
                _tiles.Add(item);
            }

            _startedAt = Time.unscaledTime;
        }

        /// <summary>Ô đang cho chọn chứa điểm (x, z) trên mặt bàn; null nếu bấm ra ngoài.</summary>
        public int? TileAt(Vector3 boardPoint)
        {
            foreach (var item in _tiles)
                if (Inside(item.Area, boardPoint)) return item.TileId;
            return null;
        }

        private static bool Inside(Bounds area, Vector3 point)
            => point.x >= area.min.x && point.x <= area.max.x && point.z >= area.min.z && point.z <= area.max.z;

        private void Update()
        {
            if (_tiles.Count == 0) return;
            int? hovered = null;
            var mouse = Mouse.current;
            var camera = Camera.main;
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (mouse != null && camera != null && !overUi)
            {
                var surface = new Plane(Vector3.up, new Vector3(0f, _tiles[0].Area.max.y, 0f));
                var ray = camera.ScreenPointToRay(mouse.position.ReadValue());
                if (surface.Raycast(ray, out float distance)) hovered = TileAt(ray.GetPoint(distance));
            }

            float t = Time.unscaledTime - _startedAt;
            foreach (var item in _tiles)
            {
                float lift = item.TileId == hovered
                    ? _hoverHeight
                    : _bobHeight * (0.5f + 0.5f * Mathf.Sin(t * 4f - item.TileId * 0.55f));   // sóng nhẹ chạy quanh bàn
                for (int i = 0; i < item.Parts.Count; i++)
                    if (item.Parts[i] != null) item.Parts[i].position = item.Home[i] + Vector3.up * lift;
            }

            // Lá thẻ bật lên khi vừa rút; dòng gợi ý đổi theo mục tiêu đang trỏ.
            if (_cardPanel != null && _cardPanel.activeSelf)
            {
                float u = Mathf.Clamp01(t / 0.35f) - 1f;
                float pop = 1f + 2.70158f * u * u * u + 1.70158f * u * u;   // easeOutBack
                _cardPanel.transform.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, pop);
                if (_cardHint != null)
                    _cardHint.text = hovered.HasValue && _targetLabels.TryGetValue(hovered.Value, out string label) ? label : _hintDefault;
            }

            if (hovered.HasValue && mouse.leftButton.wasPressedThisFrame)
            {
                TileChosen?.Invoke(hovered.Value);
            }
        }

        private void OnDisable() => HideTilePicker();
    }
}
