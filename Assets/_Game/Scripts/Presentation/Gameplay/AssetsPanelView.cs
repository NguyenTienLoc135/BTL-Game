using System;
using System.Collections.Generic;
using System.Linq;
using BTLGame.UI;
using UnityEngine;
using UnityEngine.UI;

namespace BTLGame.Presentation
{
    /// <summary>
    /// Màn "Tài sản": cột trái là tiền của mọi người (bấm để xem tài sản người đó), cột phải liệt kê ĐỦ những gì đang sở hữu
    /// (thành phố kể cả Cọc, bãi biển), dưới là tổng quan và nút bán. Chỉ hiển thị snapshot; bán do host/Core xử lý.
    /// </summary>
    public sealed class AssetsPanelView : MonoBehaviour
    {
        [SerializeField] private UiPopup _popup;

        // Cột trái: tối đa 4 người
        [SerializeField] private Button[] _playerRows = new Button[4];
        [SerializeField] private Image[] _playerFrames = new Image[4];
        [SerializeField] private Image[] _playerIcons = new Image[4];
        [SerializeField] private Text[] _playerNames = new Text[4];
        [SerializeField] private Text[] _playerCash = new Text[4];
        [SerializeField] private Sprite _humanIcon;
        [SerializeField] private Sprite _botIcon;

        // Cột phải
        [SerializeField] private Text _ownerTitle;
        [SerializeField] private Text _cityHeader;
        [SerializeField] private Text _cityBreakdown;
        [SerializeField] private Text _beachHeader;
        [SerializeField] private Text _emptyText;
        [SerializeField] private GameObject[] _cityRows = new GameObject[20];
        [SerializeField] private GameObject[] _beachRows = new GameObject[4];
        [SerializeField] private Sprite[] _flags = new Sprite[8];   // theo thứ tự CountryId
        [SerializeField] private ScrollRect _scroll;

        // Tổng quan + bán
        [SerializeField] private Text _cityCount;
        [SerializeField] private Text _beachCount;
        [SerializeField] private Text _propertyValue;
        [SerializeField] private Text _netWorth;
        [SerializeField] private Button _sellButton;

        /// <summary>Phát khi bấm "Bán tài sản" (chỉ bật cho người đang được quyết định).</summary>
        public event Action SellClicked;

        private static readonly Color Selected = new Color(1f, 0.87f, 0.45f);
        private static readonly Color Normal = new Color(0.84f, 0.9f, 1f);
        private static readonly string[] LevelNames = { "—", "Cọc", "Nhà 1", "Nhà 2", "Nhà 3", "Khách sạn" };

        private GameHUDSnapshot _snapshot;
        private bool _bound;

        public int ViewedPlayerId { get; private set; } = -1;

        private void Bind()
        {
            if (_bound) return;
            _bound = true;
            for (int i = 0; i < _playerRows.Length; i++)
            {
                int index = i;
                if (_playerRows[i] != null) _playerRows[i].onClick.AddListener(() => ViewRow(index));
            }

            if (_sellButton != null) _sellButton.onClick.AddListener(Sell);
        }

        public void Show(GameHUDSnapshot snapshot)
        {
            _snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
            Bind();

            // Chơi với bot: mặc định xem của "Bạn" kể cả khi đang là lượt bot.
            HudPlayerInfo[] you = snapshot.Players.Where(p => p.Name == "Bạn").ToArray();
            ViewedPlayerId = you.Length == 1 ? you[0].Id : snapshot.ActorId;
            Refresh();
            if (_popup != null) _popup.Open();
        }

        public void ViewRow(int index)
        {
            if (_snapshot == null || index < 0 || index >= _snapshot.Players.Count) return;
            ViewedPlayerId = _snapshot.Players[index].Id;
            Refresh();
        }

        public void Sell()
        {
            if (_sellButton == null || !_sellButton.interactable) return;
            if (_popup != null) _popup.Close();
            SellClicked?.Invoke();
        }

        private void Refresh()
        {
            HudPlayerInfo owner = default;
            for (int i = 0; i < _playerRows.Length; i++)
            {
                bool used = i < _snapshot.Players.Count;
                _playerRows[i].gameObject.SetActive(used);
                if (!used) continue;

                HudPlayerInfo player = _snapshot.Players[i];
                if (player.Id == ViewedPlayerId) owner = player;
                _playerFrames[i].color = player.Id == ViewedPlayerId ? Selected : Normal;
                _playerIcons[i].sprite = player.Name.StartsWith("Máy") ? _botIcon : _humanIcon;
                _playerNames[i].text = player.Name + " – " + player.RoleName;
                _playerCash[i].text = player.Bankrupt ? "Phá sản" : GameplayHudView.FormatMoney(player.Cash);
            }

            HudAsset[] owned = _snapshot.Assets.Where(a => a.OwnerId == ViewedPlayerId).OrderBy(a => a.TileId).ToArray();
            HudAsset[] cities = owned.Where(a => !a.IsBeach).ToArray();
            HudAsset[] beaches = owned.Where(a => a.IsBeach).ToArray();

            _ownerTitle.text = "Tài sản của " + (owner.Name == "Bạn" ? "bạn" : owner.Name);
            _cityHeader.text = "Thành phố (" + cities.Length + ")";
            _cityBreakdown.text = string.Join("  ·  ", Enumerable.Range(1, 5)
                .Select(level => new { level, count = cities.Count(c => c.Level == level) })
                .Where(x => x.count > 0).Select(x => LevelNames[x.level] + ": " + x.count));
            _beachHeader.text = "Bãi biển (" + beaches.Length + ")";
            _emptyText.gameObject.SetActive(owned.Length == 0);
            _cityHeader.transform.parent.gameObject.SetActive(cities.Length > 0);
            _beachHeader.transform.parent.gameObject.SetActive(beaches.Length > 0);

            Fill(_cityRows, cities);
            Fill(_beachRows, beaches);

            long value = owned.Sum(a => a.Price);
            _cityCount.text = cities.Length.ToString();
            _beachCount.text = beaches.Length.ToString();
            _propertyValue.text = GameplayHudView.FormatMoney(value);
            _netWorth.text = GameplayHudView.FormatMoney(owner.Cash + value);
            _sellButton.interactable = _snapshot.CanSell && ViewedPlayerId == _snapshot.ActorId && owned.Length > 0;

            if (_scroll != null) _scroll.verticalNormalizedPosition = 1f;
        }

        private void Fill(GameObject[] rows, IReadOnlyList<HudAsset> assets)
        {
            for (int i = 0; i < rows.Length; i++)
            {
                bool used = i < assets.Count;
                rows[i].SetActive(used);
                if (!used) continue;

                HudAsset asset = assets[i];
                Transform row = rows[i].transform;
                row.Find("Name").GetComponent<Text>().text = asset.IsBeach ? "Bãi biển (ô " + asset.TileId + ")" : asset.Name;
                row.Find("Level/Text").GetComponent<Text>().text = asset.IsBeach ? "Bãi biển" : LevelNames[Mathf.Clamp(asset.Level, 0, 5)];
                row.Find("Price").GetComponent<Text>().text = GameplayHudView.FormatMoney(asset.Price);
                if (!asset.IsBeach && asset.Country >= 0 && asset.Country < _flags.Length)
                    row.Find("Icon").GetComponent<Image>().sprite = _flags[asset.Country];
            }
        }
    }
}
