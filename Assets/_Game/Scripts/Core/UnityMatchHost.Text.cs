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
    /// <summary>Định dạng chữ hiển thị (tiền, cấp công trình).</summary>
    public sealed partial class UnityMatchHost : MonoBehaviour
    {
        private static string Money(long amount) => amount.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + "đ";

        private static string LevelName(PropertyLevel level) => level == PropertyLevel.Stake ? "Cọc" : level == PropertyLevel.House1 ? "Nhà 1" :
            level == PropertyLevel.House2 ? "Nhà 2" : level == PropertyLevel.House3 ? "Nhà 3" : "Khách sạn";
    }
}
