using System;
using KingdomRuler.Shared.Accrual;
using KingdomRuler.Systems.Ledger;

namespace KingdomRuler.Modules.Economy
{
    /// <summary>
    /// What the player holds of one business type: the units owned and the type's one storage
    /// (GDD §8). Pure — handed the time, never reading a clock — and owned by <see cref="EconomyManager"/>.
    /// </summary>
    /// <remarks>
    /// <para><b>The storage fills like a warehouse.</b> It holds <c>StorageHours</c> of production and
    /// fills by <see cref="WholeUnitAccrual"/>, one whole coin at a time, so an empty storage is full
    /// after exactly <c>StorageHours</c> at any number of units. <see cref="StartedUtc"/> is when the
    /// coin now accruing started: the partial coin lives there, not in a fraction.</para>
    ///
    /// <para><b>Every mutation settles first</b> (<c>ARCHITECTURE.md</c> §4.5), so time already elapsed
    /// is credited at the rate it was earned at, and a coin in progress carries over.</para>
    ///
    /// <para><b>A storage may hold more than its capacity.</b> When the income bonus falls, the capacity falls with it and
    /// the gold stays: nothing more is produced until the player collects.</para>
    /// </remarks>
    public sealed class BusinessHolding
    {
        private readonly EconomyConfig _config;

        public BusinessDefinition Business { get; }

        public int  UnitsOwned { get; private set; }
        public long Stored     { get; private set; }

        /// <summary>The income bonus this type is producing with, in hundredths of a percent.</summary>
        public int IncomeBonus { get; private set; }

        /// <summary>When the coin now accruing started. Equals the last settle whenever no partial coin is pending.</summary>
        public DateTime StartedUtc { get; private set; }

        public BusinessHolding(BusinessDefinition business, EconomyConfig config, int incomeBonus, DateTime now)
        {
            Business    = business ?? throw new ArgumentNullException(nameof(business));
            _config     = config   ?? throw new ArgumentNullException(nameof(config));
            IncomeBonus = incomeBonus;
            StartedUtc  = now;
        }

        public long GoldPerHour     => BusinessProduction.GoldPerHour(Business, UnitsOwned, IncomeBonus);
        public long StorageCapacity => BusinessProduction.StorageCapacity(Business, UnitsOwned, IncomeBonus, _config);

        /// <summary>The storage holds all it can. A type with no units has no storage, so it is never full.</summary>
        public bool IsFull => UnitsOwned > 0 && Stored >= StorageCapacity;

        /// <summary>Credit every whole coin produced by <paramref name="now"/>.</summary>
        public void Settle(DateTime now)
        {
            Stored = WholeUnitAccrual.Settle(Stored, StorageCapacity, StartedUtc, BusinessProduction.StoragePeriod(_config),
                                             now, out var startedUtc);
            StartedUtc = startedUtc;
        }

        /// <summary>Settle at the old rate, then add a unit: the rate and the capacity rise together.</summary>
        public void AddUnit(DateTime now)
        {
            Settle(now);
            UnitsOwned++;
        }

        /// <summary>Settle with the old bonus, then produce with the new one: the rate and the capacity move together.</summary>
        public void SetIncomeBonus(int incomeBonus, DateTime now)
        {
            Settle(now);
            IncomeBonus = incomeBonus;
        }

        /// <summary>Settle, then take up to <paramref name="limit"/> from the storage. Returns what was taken; the rest stays.</summary>
        public long TakeStored(DateTime now, long limit)
        {
            Settle(now);
            long taken = Math.Min(Stored, Math.Max(0L, limit));
            Stored -= taken;
            return taken;
        }

        /// <summary>
        /// Replace the state with a saved one, clamped to what the current content allows. Settles
        /// nothing: the caller settles once every holding is restored.
        /// </summary>
        /// <remarks>
        /// Units are clamped to <c>0..MaxUnitsPerType</c>. The stored gold is clamped only to what a player can hold
        /// at all, not to the capacity: a storage over its capacity is a normal state after the bonus fell, and that
        /// gold is the player's.
        /// </remarks>
        public void Restore(int unitsOwned, long stored, DateTime startedUtc)
        {
            UnitsOwned = Math.Clamp(unitsOwned, 0, EconomyConfig.MaxUnitsPerType);
            Stored     = Math.Clamp(stored, 0L, KingdomLedger.MaxGold);
            StartedUtc = startedUtc;
        }
    }
}
