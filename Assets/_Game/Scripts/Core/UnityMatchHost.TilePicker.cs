using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BtlGame.AI;
using BtlGame.Characters;
using BtlGame.Properties;
using BTLGame.Board;
using BTLGame.Cards;
using BTLGame.UI;
using UnityEngine;
using UnityEngine.SceneManagement;


namespace BtlGame.Core
{
    /// <summary>Chọn ô ngay trên bàn cờ: dịch chuyển, thẻ phá hoại, mục tiêu kỹ năng.</summary>
    public sealed partial class UnityMatchHost : MonoBehaviour
    {
        private ITilePickerUi _tilePicker;

        private LegalAction[] _picking;   // lựa chọn đang chờ khi chọn ô trên bàn

        private static ITilePickerUi FindTilePicker()
        {
            foreach (MonoBehaviour behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (behaviour is ITilePickerUi ui) return ui;
            return null;
        }

        private void ShowTeleportPicker(IReadOnlyList<LegalAction> actions)
        {
            _popupId = ++_nextPopupId;   // đang chờ quyết định: chặn mở popup khác và thao tác HUD
            _picking = actions.ToArray();
            LegalAction[] jumps = _picking.Where(a => a.Kind == GameActionKind.Teleport).ToArray();
            _tilePicker.ShowTilePicker("Chọn nơi bạn muốn bay đến — phí " + Money(jumps[0].Cost) +
                "\nBay tiến, qua ô Xuất phát được nhận 200.000đ.",
                jumps.Select(a => a.TargetTileId.Value).ToArray(),
                _picking.Any(a => a.Kind == GameActionKind.SkipLanding),
                _picking.Any(a => a.Kind != GameActionKind.Teleport && a.Kind != GameActionKind.SkipLanding));
        }

        // Thẻ phá hoại (2 Động đất, 9 Phá tài sản, 13 Cúp điện) có mục tiêu là thành phố: chọn ngay trên bàn, không popup che bàn.
        // Danh sách ô lấy đúng từ lựa chọn hợp lệ của Core nên không đổi luật (không Khách sạn/biển; Động đất không Cọc).
        private bool IsHarmfulCardTargeting(IReadOnlyList<LegalAction> actions)
        {
            int? card = Match.QuerySnapshot().PendingCardId;
            return (card == 2 || card == 9 || card == 13) &&
                actions.Any(a => a.Kind == GameActionKind.CardChoice && a.TargetTileId.HasValue);
        }

        private void ShowHarmfulCardPicker(IReadOnlyList<LegalAction> actions)
        {
            _popupId = ++_nextPopupId;
            _picking = actions.ToArray();
            LegalAction[] targets = _picking.Where(a => a.Kind == GameActionKind.CardChoice && a.TargetTileId.HasValue).ToArray();
            _tilePicker.ShowCardPicker((EventCardId)Match.QuerySnapshot().PendingCardId.Value,
                targets.Select(a => a.TargetTileId.Value).ToArray(), targets.Select(a => a.Label).ToArray(),
                _picking.Any(a => a.Kind != GameActionKind.CardChoice));
        }

        // Tổ chức lễ hội (ô 16 hoặc thẻ 12): bấm thẳng vào thành phố của mình đang nhấp nhô trên bàn.
        private bool IsFestivalTargeting(IReadOnlyList<LegalAction> actions)
            => actions.Any(a => a.Kind == GameActionKind.OrganizeFestival) ||
               (Match.QuerySnapshot().PendingCardId == 12 && actions.Any(a => a.Kind == GameActionKind.CardChoice && a.TargetTileId.HasValue));

        private void ShowFestivalPicker(IReadOnlyList<LegalAction> actions)
        {
            _popupId = ++_nextPopupId;
            _picking = actions.ToArray();
            int[] cities = _picking.Where(a => a.TargetTileId.HasValue).Select(a => a.TargetTileId.Value).ToArray();
            _tilePicker.ShowTilePicker("Tổ chức lễ hội: bấm vào thành phố của bạn — phí 200.000đ\n(hoặc Bỏ qua).",
                cities, _picking.Any(IsPickSkipAction), false);
        }

        /// <summary>Lựa chọn "không chọn ô nào": bỏ qua ô, hoặc bỏ qua thẻ.</summary>
        private static bool IsPickSkipAction(LegalAction a)
            => a.Kind == GameActionKind.SkipLanding || (a.Kind == GameActionKind.CardChoice && !a.TargetTileId.HasValue);

        private void ClosePicker()
        {
            _tilePicker.HideTilePicker();
            _picking = null;
            _popupId = 0;
            _localChoicePaused = false;
        }

        private void SubmitPick(LegalAction action)
        {
            if (action == null) return;
            ClosePicker();
            Submit(action);
        }

        private void OnTileChosen(int tileId)
            => SubmitPick(_picking?.FirstOrDefault(a =>
                (a.Kind == GameActionKind.Teleport || a.Kind == GameActionKind.CardChoice || a.Kind == GameActionKind.OrganizeFestival || IsSkill(a)) &&
                a.TargetTileId == tileId));

        private void OnPickSkip()
        {
            if (_picking != null && _picking.All(IsSkill))
            {
                ClosePicker();               // bỏ chọn mục tiêu kỹ năng: không tốn kỹ năng
                _localChoicePaused = false;
                Refresh();
                return;
            }

            SubmitPick(_picking?.FirstOrDefault(IsPickSkipAction));
        }

        private void OnPickOtherActions()
        {
            if (_picking == null) return;
            LegalAction[] others = _picking.Where(a => a.Kind != GameActionKind.Teleport && a.Kind != GameActionKind.SkipLanding &&
                a.Kind != GameActionKind.CardChoice).ToArray();
            ClosePicker();
            ShowOptions(others, true);   // có "Quay lại": đóng thì chế độ chọn ô hiện lại
        }
    }
}
