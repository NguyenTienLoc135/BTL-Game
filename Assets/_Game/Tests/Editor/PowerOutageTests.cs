using System.Collections.Generic;
using System.Linq;
using BtlGame.Core;
using BTLGame.Cards;
using NUnit.Framework;

namespace BtlGame.Tests
{
    /// <summary>Thẻ 13 Cúp điện: nhắm được thành phố đối thủ từ Cọc trở lên, sau đó người dẫm vào không phải trả thuê.</summary>
    public sealed class PowerOutageTests
    {
        private sealed class FixedCard : ICardActionProvider
        {
            private readonly RandomEventCardProvider _inner = new RandomEventCardProvider(1);
            public int Card;
            public int? PeekNextCard(GameSnapshot snapshot) => Card;
            public IReadOnlyList<CardActionOption> QueryOptions(GameSnapshot snapshot, int actorId) => _inner.QueryOptions(snapshot, actorId);
            public CardEffectPlan Plan(GameSnapshot snapshot, int actorId, int choiceId) => _inner.Plan(snapshot, actorId, choiceId);
        }

        private static (MatchCoordinator core, int actor, int other) Landed(int card)
        {
            var roster = new List<PlayerSetup>
            {
                new PlayerSetup(0, "A", RoleId.Banker, ControllerKind.Human), new PlayerSetup(1, "B", RoleId.Lawyer, ControllerKind.Human)
            };
            MatchCoordinator core = MatchFactory.Create(roster, MatchDuration.Unlimited, random: new System.Random(1),
                dice: new BtlGame.Board.RandomDiceSource(new System.Random(2)), cards: new FixedCard { Card = card });
            int actor = core.State.CurrentPlayerId;
            core.State.Phase = TurnPhase.ResolvingLanding;
            core.State.LandingResolutionStarted = true;
            core.State.GetPlayer(actor).Position = 12;
            core.State.PendingCardId = card;
            return (core, actor, 1 - actor);
        }

        private static void GiveStake(MatchCoordinator core, int tile, int owner)
        {
            PropertyState property = core.State.GetProperty(tile);
            property.OwnerId = owner;
            property.Level = PropertyLevel.Stake;
            property.MutableInvestedByLevel[0] = 64000;
        }

        [TestCase(13, true)]   // Cúp điện: Cọc là mục tiêu hợp lệ
        [TestCase(9, true)]    // Phá tài sản: Cọc cũng hợp lệ
        [TestCase(2, false)]   // Động đất: chỉ Nhà 1-3
        public void StakeOfOpponent_IsTargetable_AccordingToTheCard(int card, bool targetable)
        {
            var (core, actor, other) = Landed(card);
            GiveStake(core, 5, other);
            var targets = core.QueryLegalActions(actor).Where(a => a.Kind == GameActionKind.CardChoice && a.TargetTileId == 5).ToArray();
            Assert.AreEqual(targetable ? 1 : 0, targets.Length);
        }

        [TestCase(2)]
        [TestCase(9)]
        [TestCase(13)]
        [TestCase(12)]
        public void CardWithNothingToPick_OffersOnlyContinue(int card)
        {
            var (core, actor, _) = Landed(card);
            LegalAction only = core.QueryLegalActions(actor).Single(a => a.Kind == GameActionKind.CardChoice);
            Assert.AreEqual("Tiếp tục", only.Label);
        }

        [Test]
        public void OwnStake_IsNeverATarget()
        {
            var (core, actor, _) = Landed(13);
            GiveStake(core, 5, actor);
            Assert.IsFalse(core.QueryLegalActions(actor).Any(a => a.TargetTileId == 5 && a.Kind == GameActionKind.CardChoice));
        }

        [Test]
        public void PowerOutageOnStake_StopsRent()
        {
            var (core, actor, other) = Landed(13);
            GiveStake(core, 5, other);
            Assert.Greater(core.QuoteCityRent(5).FinalRent, 0);
            LegalAction choose = core.QueryLegalActions(actor).Single(a => a.Kind == GameActionKind.CardChoice && a.TargetTileId == 5);
            Assert.AreNotEqual(ActionStatus.Rejected, core.SubmitAction(choose.ToCommand()).Status);
            Assert.AreEqual(0, core.QuoteCityRent(5).FinalRent);
        }
    }
}
