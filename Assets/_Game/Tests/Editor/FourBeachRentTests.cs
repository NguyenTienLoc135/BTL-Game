using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BtlGame.Core;
using BTLGame.Cards;
using NUnit.Framework;
using UnityEngine;

namespace BtlGame.Tests
{
    /// <summary>Ghi tiền thuê lên ô không được làm hỏng trận khi một người đủ 4 bãi biển (lúc đó không còn tiền thuê).</summary>
    public sealed class FourBeachRentTests
    {
        [Test]
        public void RentLabel_DoesNotThrow_WhenOnePlayerOwnsAllFourBeaches()
        {
            var roster = new List<PlayerSetup>
            {
                new PlayerSetup(0, "A", RoleId.Banker, ControllerKind.Human), new PlayerSetup(1, "B", RoleId.Lawyer, ControllerKind.Human)
            };
            MatchCoordinator match = MatchFactory.Create(roster, MatchDuration.Unlimited, random: new System.Random(1),
                dice: new BtlGame.Board.RandomDiceSource(new System.Random(2)), cards: new RandomEventCardProvider(3));
            foreach (int beach in new[] { 4, 14, 18, 25 }) match.State.GetProperty(beach).OwnerId = 0;

            var go = new GameObject("host");
            var host = go.AddComponent<UnityMatchHost>();
            try
            {
                typeof(UnityMatchHost).GetProperty("Match").GetSetMethod(true).Invoke(host, new object[] { match });
                MethodInfo rent = typeof(UnityMatchHost).GetMethod("CurrentRent", BindingFlags.NonPublic | BindingFlags.Instance);
                foreach (PropertySnapshot property in match.QuerySnapshot().Properties.Where(p => p.OwnerId == 0))
                    Assert.AreEqual(-1L, rent.Invoke(host, new object[] { property }));
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
