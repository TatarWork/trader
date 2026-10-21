using Microsoft.Extensions.Options;
using TraderBot.Application.Risk.Interfaces;
using TraderBot.Domain.Configuration;
using TraderBot.Domain.Enums;

namespace TraderBot.Application.Risk.Implemetations
{
    /// <summary>
    /// Хранит состояние торгового дня и блокирует сделки по трём правилам:
    /// 1. N стопов подряд (по умолчанию 2)
    /// 2. Дневной убыток ≥ DailyLossLimit×депозит (по умолчанию 2%)
    /// 3. N сделок за день (по умолчанию 3)
    /// Правила проверяются после каждой сделки; флаг CanTrade + BlockReason объясняют статус.
    /// </summary>
    public sealed class RiskGuard : IRiskGuard
    {
        private readonly RiskOptions _riskConfig;
        private decimal _startOfDayDeposit;
        private int _consecutiveStops;
        private int _tradesToday;
        private decimal _dailyPnl;
        private bool _initialized;

        public RiskGuard(IOptions<RiskOptions> options)
        {
            _riskConfig = options.Value;
            UpdateCanTrade(); // изначально CanTrade=false, пока не вызван ResetForNewDay
        }

        public bool CanTrade { get; private set; }
        public string? BlockReason { get; private set; }
        public int TradesToday => _tradesToday;
        public int ConsecutiveStops => _consecutiveStops;
        public decimal DailyPnl => _dailyPnl;

        public void ResetForNewDay(decimal startOfDayDeposit)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(startOfDayDeposit, nameof(startOfDayDeposit));
            _startOfDayDeposit = startOfDayDeposit;
            _consecutiveStops = 0;
            _tradesToday = 0;
            _dailyPnl = 0;
            _initialized = true;
            UpdateCanTrade();
        }

        public bool RegisterTrade(TradeOutcome outcome, decimal pnl)
        {
            if (!_initialized)
                throw new InvalidOperationException("RiskGuard not initialized. Call ResetForNewDay() first.");

            _tradesToday++;
            _dailyPnl += pnl;

            if (outcome == TradeOutcome.Stop) _consecutiveStops++;
            else if (outcome == TradeOutcome.Take) _consecutiveStops = 0;

            UpdateCanTrade();
            return CanTrade;
        }

        private void UpdateCanTrade()
        {
            CanTrade = true;
            BlockReason = null;

            if (!_initialized)
            {
                CanTrade = false;
                BlockReason = "Not initialized (call ResetForNewDay)";
                return;
            }

            if (_consecutiveStops >= _riskConfig.MaxConsecutiveStops)
            {
                CanTrade = false;
                BlockReason = $"{_consecutiveStops} consecutive stops (limit {_riskConfig.MaxConsecutiveStops})";
                return;
            }

            var lossLimitRub = _startOfDayDeposit * _riskConfig.DailyLossLimit;
            if (-_dailyPnl >= lossLimitRub)
            {
                CanTrade = false;
                BlockReason = $"Daily loss {-_dailyPnl:F2} ₽ >= limit {lossLimitRub:F2} ₽";
                return;
            }

            if (_tradesToday >= _riskConfig.MaxTradesPerDay)
            {
                CanTrade = false;
                BlockReason = $"{_tradesToday} trades reached (limit {_riskConfig.MaxTradesPerDay})";
            }
        }
    }
}
