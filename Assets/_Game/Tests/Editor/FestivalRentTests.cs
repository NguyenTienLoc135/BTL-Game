using System.Collections.Generic;
using System.Linq;
using BtlGame.Core;
using BtlGame.Properties;
using BTLGame.Cards;
using NUnit.Framework;

namespace BtlGame.Tests
{
    /// <summary>Tổ chức lễ hội: mỗi lần trả 200.000 cho cùng thành phố cộng thêm 50% tiền thuê gốc; đổi thành phố thì bắt đầu lại.</summary>
    public sealed class FestivalRentTests
    {
        private static void LandOnFestival(MatchCoordinator core, int actor)
        {
            core.State.Phase = TurnPhase.ResolvingLanding;
            core.State.LandingResolutionStarted = true;
            core.State.CurrentLandingDecisionUsed = false;
            core.State.CurrentLandingId++;
            core.State.GetPlayer(actor).Position = 16;
        }

        private static void Organize(MatchCoordinator core, int actor, int tile)
        {
            LandOnFestival(core, actor);
            LegalAction action = core.QueryLegalActions(actor).Single(a => a.Kind == GameActionKind.OrganizeFestival && a.TargetTileId == tile);
            Assert.AreNotEqual(ActionStatus.Rejected, core.SubmitAction(action.ToCommand()).Status);
        }

        [Test]
        public void EachFestivalOnTheSameCity_RaisesRentAgain_AndMovingItResets()
        {
            var roster = new List<PlayerSetup>
            {
                new PlayerSetup(0, "A", RoleId.Banker, ControllerKind.Human), new PlayerSetup(1, "B", RoleId.Lawyer, ControllerKind.Human)
            };
            MatchCoordinator core = MatchFactory.Create(roster, MatchDuration.Unlimited, random: new System.Random(1),
                dice: new BtlGame.Board.RandomDiceSource(new System.Random(2)), cards: new RandomEventCardProvider(3));
            int actor = core.State.CurrentPlayerId;
            core.State.GetPlayer(actor).Cash = 2_000_000;
            int[] cities = Enumerable.Range(0, 32).Where(i => BoardCatalog.Get(i).Kind == TileKind.City &&
                !core.State.FixedFestivalCityIds.Contains(i)).Where(i => i == 5 || i == 9 || i == 13 || i == 17 || i == 21).Take(2).ToArray();
            foreach (int city in cities)
            {
                core.State.GetProperty(city).OwnerId = actor;
                core.State.GetProperty(city).Level = PropertyLevel.House2;
            }

            long normal = core.QuoteCityRent(cities[0]).FinalRent;
            long baseRent = core.QuoteCityRent(cities[0]).BaseRent;
            long cash = core.State.GetPlayer(actor).Cash;

            Organize(core, actor, cities[0]);
            Assert.AreEqual(cash - 200_000, core.State.GetPlayer(actor).Cash);
            Assert.AreEqual(normal + baseRent / 2, core.QuoteCityRent(cities[0]).FinalRent, "Lần 1: +50% thuê gốc.");

            Organize(core, actor, cities[0]);
            Assert.AreEqual(normal + baseRent, core.QuoteCityRent(cities[0]).FinalRent, "Lần 2: +100%.");

            Organize(core, actor, cities[0]);
            Assert.AreEqual(normal + baseRent * 3 / 2, core.QuoteCityRent(cities[0]).FinalRent, "Lần 3: +150%.");
            TestContext.WriteLine("thuê: " + normal + " -> " + core.QuoteCityRent(cities[0]).FinalRent + " (gốc " + baseRent + ")");

            long other = core.QuoteCityRent(cities[1]).FinalRent;
            Organize(core, actor, cities[1]);
            Assert.AreEqual(normal, core.QuoteCityRent(cities[0]).FinalRent, "Chuyển lễ hội thì thành phố cũ về giá thường.");
            Assert.AreEqual(other + core.QuoteCityRent(cities[1]).BaseRent / 2, core.QuoteCityRent(cities[1]).FinalRent, "Thành phố mới bắt đầu +50%.");
        }
    }
}
