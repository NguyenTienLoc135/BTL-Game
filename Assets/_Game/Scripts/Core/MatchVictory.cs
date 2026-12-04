using System;
using BtlGame.Board;
using BtlGame.Properties;
using BtlGame.Skills;


namespace BtlGame.Core
{
    /// <summary>Đồng hồ và kết thúc trận: thắng ngay, phá sản, hết giờ.</summary>
    public sealed partial class MatchCoordinator
    {
        public void AdvanceClock(TimeSpan elapsed)
        {
            EnsureRunning();
            if (elapsed < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(elapsed));
            if (!State.ClockPaused && State.Duration != MatchDuration.Unlimited && !State.TimeExpired)
            {
                State.ClockRemainingTicks = Math.Max(0, State.ClockRemainingTicks - elapsed.Ticks);
                if (State.ClockRemainingTicks == 0)
                {
                    State.TimeExpired = true;
                    if (State.Phase == TurnPhase.AwaitingRoll || State.Phase == TurnPhase.AwaitingJailChoice ||
                        State.Phase == TurnPhase.EndTurn)
                    {
                        State.Phase = TurnPhase.EndTurn;
                        CompletePersonalTurn();
                        return;
                    }
                }
                State.Revision++;
            }
        }

        public void SetDecisionPending(bool pending)
        {
            EnsureRunning();
            State.ClockPaused = pending || State.PendingObligation != null;
            State.Revision++;
        }

        private void CheckImmediateWin(int playerId)
        {
            int beaches = 0;
            var countries = new System.Collections.Generic.HashSet<CountryId>();
            foreach (PropertyState property in State.Properties)
            {
                if (property.OwnerId != playerId) continue;
                TileDefinition tile = BoardCatalog.Get(property.TileId);
                if (tile.Kind == TileKind.Beach) beaches++;
            }
            if (beaches == 4) { Finish(WinReason.FourBeaches, new[] { playerId }); return; }
            foreach (CountryId country in Enum.GetValues(typeof(CountryId)))
            {
                bool hasCities = false;
                bool ownsAll = true;
                foreach (TileDefinition tile in BoardCatalog.Tiles)
                {
                    if (tile.Kind != TileKind.City || tile.Country != country) continue;
                    hasCities = true;
                    if (State.GetProperty(tile.Id).OwnerId != playerId) ownsAll = false;
                }
                if (hasCities && ownsAll) countries.Add(country);
            }
            if (countries.Count >= 3) Finish(WinReason.ThreeCountries, new[] { playerId });
        }

        private bool OwnsAllCitiesOfCountry(int playerId, CountryId country)
        {
            bool found = false;
            foreach (TileDefinition tile in BoardCatalog.Tiles)
            {
                if (tile.Kind != TileKind.City || tile.Country != country) continue;
                found = true;
                if (State.GetProperty(tile.Id).OwnerId != playerId) return false;
            }
            return found;
        }

        private void Finish(WinReason reason, System.Collections.Generic.IReadOnlyList<int> winnerIds)
        {
            State.SetWinners(winnerIds);
            State.Status = MatchStatus.Finished;
            State.Phase = TurnPhase.Finished;
            State.Result = reason;
            State.Revision++;
        }

        private void CheckLastSolventPlayer()
        {
            if (State.InitialPlayerCount < 2) return;
            PlayerState survivor = null;
            foreach (PlayerState player in State.Players)
            {
                if (player.Status != PlayerStatus.Active) continue;
                if (survivor != null) return;
                survivor = player;
            }
            if (survivor != null) Finish(WinReason.LastSolventPlayer, new[] { survivor.Id });
        }

        private void FinishByTime()
        {
            long bestCash = long.MinValue;
            long bestPropertyValue = long.MinValue;
            int cashLeaders = 0;
            var winners = new System.Collections.Generic.List<int>();
            foreach (PlayerState player in State.Players)
            {
                if (player.Status != PlayerStatus.Active) continue;
                long value = GetListedPropertyValue(player.Id);
                if (player.Cash > bestCash)
                {
                    bestCash = player.Cash;
                    bestPropertyValue = value;
                    cashLeaders = 1;
                    winners.Clear();
                    winners.Add(player.Id);
                }
                else if (player.Cash == bestCash)
                {
                    cashLeaders++;
                    if (value > bestPropertyValue) { bestPropertyValue = value; winners.Clear(); winners.Add(player.Id); }
                    else if (value == bestPropertyValue) winners.Add(player.Id);
                }
            }
            if (winners.Count == 0) return;
            Finish(winners.Count > 1 ? WinReason.TimeShared : cashLeaders > 1 ? WinReason.TimePropertyValue : WinReason.TimeCash, winners);
        }
    }
}
