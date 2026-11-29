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
    /// <summary>
    /// Cầu nối giữa Unity và luật chơi (MatchCoordinator). File này: khởi động trận, vòng lặp Update và nhận kết quả.
    /// Không tự sửa tiền/đất; mọi thay đổi đều gửi lệnh cho Core. Lớp được chia thành các file UnityMatchHost.*.cs theo chức năng.
    /// </summary>
    public sealed partial class UnityMatchHost : MonoBehaviour
    {
        // Đủ thời gian để bấm Kỹ năng / Tài sản trước khi lượt tự kết thúc; còn kỹ năng dùng được thì chờ lâu hơn.
        private const float AutomaticEndTurnDelaySeconds = 5f;
        private const float AutomaticEndTurnWithSkillSeconds = 10f;
        private IMatchResultUi _resultUi;
        private IGameplayUi _ui;
        private BoardView _board;
        private readonly Dictionary<int, AiController> _ais = new Dictionary<int, AiController>();
        private long _popupId;
        private long _nextPopupId;
        private bool _resultShown;
        private float _nextAiAt;
        private float _endTurnAt;
        private bool _localChoicePaused;

        public MatchCoordinator Match { get; private set; }

        private void Start()
        {
            _board = FindAnyObjectByType<BoardView>();
            _ui = FindGameplayUi();
            if (_board == null || _ui == null) throw new InvalidOperationException("Gameplay thiếu BoardView hoặc IGameplayUi (PresentationGameplayUi).");
            if (_nextSetup == null)
            {
                // Play trực tiếp Gameplay vẫn đi qua màn hình cấu hình, không ngầm tạo một roster khác.
                SceneManager.LoadScene("MainMenu");
                return;
            }
            MatchSetupRequest setup = _nextSetup;
            _lastSetup = setup;
            _nextSetup = null;
            Match = CreateMatch(setup);
            foreach (PlayerSnapshot player in Match.QuerySnapshot().Players)
                if (player.Controller == ControllerKind.AI) _ais.Add(player.Id, new AiController(Match, player.Id));
            _ui.ActionRequested += OnHudAction;
            _ui.DecisionRequested += OnDecision;
            _skillUi = FindSkillPicker();
            if (_skillUi != null)
            {
                _skillUi.SkillConfirmed += OnSkillConfirmed;
                _skillUi.SkillCancelled += OnSkillCancelled;
            }
            _liquidationUi = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include).OfType<ILiquidationUi>().FirstOrDefault();
            if (_liquidationUi != null)
            {
                _liquidationUi.LiquidationConfirmed += OnLiquidationConfirmed;
                _liquidationUi.LiquidationMinimized += OnLiquidationMinimized;
            }
            _tilePicker = FindTilePicker();
            if (_tilePicker != null)
            {
                _tilePicker.TileChosen += OnTileChosen;
                _tilePicker.SkipRequested += OnPickSkip;
                _tilePicker.OtherActionsRequested += OnPickOtherActions;
            }
            _resultUi = FindResultUi();
            if (_resultUi != null)
            {
                _resultUi.RestartRequested += OnRestartRequested;
                _resultUi.MenuRequested += OnMenuRequested;
            }
            _board.PresentationCompleted += OnPresentationCompleted;
            _board.ShowFestivalTiles(Match.QuerySnapshot().FixedFestivalCityIds);
            Refresh();
        }

        private static IMatchResultUi FindResultUi()
        {
            foreach (MonoBehaviour behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
                if (behaviour is IMatchResultUi ui) return ui;
            return null;
        }

        private static IGameplayUi FindGameplayUi()
        {
            // Tìm theo interface IGameplayUi, không phụ thuộc lớp giao diện cụ thể.
            foreach (MonoBehaviour behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
                if (behaviour is IGameplayUi ui) return ui;
            return null;
        }

        private void Update()
        {
            if (Match == null) return;
            GameSnapshot snapshot = Match.QuerySnapshot();
            if (snapshot.Status == MatchStatus.Finished) return;
            // Popup chọn skill/bán là presentation tạm; Core tiếp tục giữ quyền kiểm tra cửa sổ kỹ năng.
            if (!_localChoicePaused) Match.AdvanceClock(TimeSpan.FromSeconds(Time.unscaledDeltaTime));
            snapshot = Match.QuerySnapshot();
            if (snapshot.Status == MatchStatus.Finished) { Refresh(); return; }
            // Đang chọn hoặc đang xem màn khác thì dừng đếm; đóng lại sẽ đếm lại từ đầu.
            if (_popupId != 0 || (_ui is IPanelViewingState viewer && viewer.IsViewingPanel)) _endTurnAt = 0f;
            if (_botPopupUntil > 0f && Time.unscaledTime >= _botPopupUntil) { CloseBotPopup(); return; }
            if (snapshot.Phase == TurnPhase.Moving || _popupId != 0) { RenderHud(snapshot); return; }
            if (TryAnnounceInstantCard(snapshot)) { RenderHud(snapshot); return; }
            if (snapshot.Phase != TurnPhase.AwaitingJailChoice) _jailMinimized = false;
            if (snapshot.PendingObligations.Count == 0) _saleMinimized = false;
            if (snapshot.Phase != TurnPhase.EndTurn) _endTurnAt = 0f;
            else if (!(_ui is IPanelViewingState open && open.IsViewingPanel) && TryAutoCompleteHumanTurn(snapshot)) return;
            int actor = DecisionActor(snapshot);
            if (_ais.TryGetValue(actor, out AiController ai))
            {
                if (Time.unscaledTime < _nextAiAt) { RenderHud(snapshot); return; }
                _nextAiAt = Time.unscaledTime + 0.55f;
                if (TryShowBotPopup(actor, ai)) { RenderHud(Match.QuerySnapshot()); return; }
                ActionResult result = ai.Step();
                if (result != null) HandleResult(result);
            }
            // Sau khi tung: chỉ chiếu hoạt ảnh xúc xắc rồi tự đi tiếp; menu "Chọn hành động" chỉ hiện khi quân đã tới ô.
            // Chỉ còn một lựa chọn duy nhất (xác nhận gieo) thì không hỏi; Strategist có quyền gieo lại vẫn thấy lựa chọn.
            else if (snapshot.Phase == TurnPhase.AwaitingRollConfirmation)
            {
                if (!AutoConfirmRoll(actor)) ShowOptions(Match.QueryLegalActions(actor));
            }
            else if (!(_saleMinimized && snapshot.PendingObligations.Count > 0) &&
                (snapshot.Phase == TurnPhase.ResolvingLanding || snapshot.Phase == TurnPhase.AwaitingObligation ||
                (snapshot.Phase == TurnPhase.AwaitingJailChoice && !_jailMinimized)))
                ShowOptions(Match.QueryLegalActions(actor));
            RenderHud(Match.QuerySnapshot());
        }

        private bool TryAutoCompleteHumanTurn(GameSnapshot snapshot)
        {
            PlayerSnapshot player = snapshot.Players.First(p => p.Id == snapshot.CurrentPlayerId);
            if (player.Controller != ControllerKind.Human) return false;
            if (_endTurnAt <= 0f)
                _endTurnAt = Time.unscaledTime + (Match.QueryLegalActions(player.Id).Any(IsSkill)
                    ? AutomaticEndTurnWithSkillSeconds : AutomaticEndTurnDelaySeconds);
            if (Time.unscaledTime < _endTurnAt) return false;

            LegalAction endTurn = Match.QueryLegalActions(player.Id)
                .FirstOrDefault(action => action.Kind == GameActionKind.EndTurn);
            if (endTurn == null) return false;
            _endTurnAt = 0f;
            HandleResult(Match.SubmitAction(endTurn.ToCommand()));
            return true;
        }

        private const float RollRevealSeconds = 1.8f;
        private float _confirmRollAt;

        /// <summary>true nếu đang tự xử lý bước xác nhận gieo (chờ hoạt ảnh xúc xắc rồi di chuyển); false nếu có lựa chọn thật cần hiển thị.</summary>
        private bool AutoConfirmRoll(int actor)
        {
            IReadOnlyList<LegalAction> legal = Match.QueryLegalActions(actor);
            if (legal.Count != 1 || legal[0].Kind != GameActionKind.ConfirmRoll)
            {
                _confirmRollAt = 0f;
                return false;
            }

            if (_confirmRollAt <= 0f) { _confirmRollAt = Time.unscaledTime + RollRevealSeconds; return true; }
            if (Time.unscaledTime < _confirmRollAt) return true;
            _confirmRollAt = 0f;
            HandleResult(Match.SubmitAction(legal[0].ToCommand()));
            return true;
        }

        private static int DecisionActor(GameSnapshot snapshot)
            => snapshot.PendingObligations.Count > 0 ? snapshot.PendingObligations[0].PayerId : snapshot.CurrentPlayerId;

        private void HandleResult(ActionResult result, bool fly = false)
        {
            _endTurnAt = 0f;
            if (result.Status == ActionStatus.Rejected) Debug.LogWarning(result.Message, this);
            if (result.Movement != null)
            {
                GameSnapshot snapshot = Match.QuerySnapshot();
                _board.PlayMovement(new MovementPresentation(snapshot.CurrentPlayerId, snapshot.CurrentActionId,
                    snapshot.CurrentLandingId, result.Movement.Path, fly));
                RenderHud(snapshot);
            }
            else Refresh();
        }

        private void OnPresentationCompleted(long actionId, long landingId)
        {
            if (landingId != Match.QuerySnapshot().CurrentLandingId) return;
            HandleResult(Match.CompletePresentation(actionId));
        }

        private void OnDestroy()
        {
            if (_ui != null)
            {
                _ui.ActionRequested -= OnHudAction;
                _ui.DecisionRequested -= OnDecision;
            }
            if (_board != null) _board.PresentationCompleted -= OnPresentationCompleted;
            if (_liquidationUi != null)
            {
                _liquidationUi.LiquidationConfirmed -= OnLiquidationConfirmed;
                _liquidationUi.LiquidationMinimized -= OnLiquidationMinimized;
            }
            if (_skillUi != null)
            {
                _skillUi.SkillConfirmed -= OnSkillConfirmed;
                _skillUi.SkillCancelled -= OnSkillCancelled;
            }
            if (_tilePicker != null)
            {
                _tilePicker.TileChosen -= OnTileChosen;
                _tilePicker.SkipRequested -= OnPickSkip;
                _tilePicker.OtherActionsRequested -= OnPickOtherActions;
            }
            if (_resultUi != null)
            {
                _resultUi.RestartRequested -= OnRestartRequested;
                _resultUi.MenuRequested -= OnMenuRequested;
            }
        }
    }
}
