using System;
using System.Collections.Generic;

namespace BtlGame.Core
{
    /// <summary>Loại ô trên bàn.</summary>
    public enum TileKind { Start, City, Beach, Jail, EventCard, Festival, Teleport, Tax }

    /// <summary>8 quốc gia.</summary>
    public enum CountryId { Vietnam, Japan, Korea, France, Italy, Usa, UnitedKingdom, Australia }

    /// <summary>Cấp công trình: Cọc, Nhà 1-3, Khách sạn.</summary>
    public enum PropertyLevel { Stake = 1, House1, House2, House3, Hotel }

    /// <summary>Còn chơi hay đã phá sản.</summary>
    public enum PlayerStatus { Active, Bankrupt }

    /// <summary>Người hay máy điều khiển.</summary>
    public enum ControllerKind { Human, AI }

    /// <summary>Trận đang chạy hay đã xong.</summary>
    public enum MatchStatus { Running, Finished }

    /// <summary>Giai đoạn của lượt: máy trạng thái chính của trận.</summary>
    public enum TurnPhase { AwaitingRoll, ResolvingLanding, EndTurn, AwaitingJailChoice, AwaitingObligation, AwaitingRuleDecision, Finished, AwaitingRollConfirmation, Moving }

    /// <summary>Thời gian trận.</summary>
    public enum MatchDuration { Minutes30, Minutes45, Minutes60, Unlimited }

    /// <summary>Loại khoản bắt buộc phải trả.</summary>
    public enum ObligationKind { Rent, TaxTile, TaxCard, Gift, BankerDebt, ForcedJailReleaseFee, OtherMandatory }

    /// <summary>Tình trạng khoản phải trả.</summary>
    public enum ObligationStatus { AwaitingPayment, Settled, Defaulted, Cancelled }

    /// <summary>Hiệu ứng đang tác dụng.</summary>
    public enum EffectKind { RentDouble, RentBonus, TemporaryFestival, PowerOutage, PurchaseDiscount, PaymentImmunity, CancelRent }

    /// <summary>Lý do thắng.</summary>
    public enum WinReason { ThreeCountries, FourBeaches, LastSolventPlayer, TimeCash, TimePropertyValue, TimeShared }
}
