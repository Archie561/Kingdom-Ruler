namespace KingdomRuler.Modules.RandomOccurrences.UI
{
    /// <summary>
    /// Text of the letter's window built in code with no data asset behind it. Public so <c>OccurrencesContentTests</c> checks
    /// the String Table through these same constants. The stories are content, in <see cref="OccurrenceDefinition.StringTable"/>.
    /// </summary>
    public static class OccurrencesUIText
    {
        public const string StringTable = "OccurrencesUITable";

        /// <summary>{0} = the character who writes.</summary>
        public const string Sender = "ui.letter.sender";

        /// <summary>One thing an option costs. {0} = units, {1} = the trade resource. Gold is only a number beside its icon.</summary>
        public const string CostUnits = "ui.option.cost_units";

        /// <summary>{0} = gold.</summary>
        public const string GoldGained = "ui.change.gold_gained";

        /// <summary>{0} = gold.</summary>
        public const string GoldLost = "ui.change.gold_lost";

        /// <summary>{0} = units or points, {1} = the trade resource or the characteristic.</summary>
        public const string Gained = "ui.change.gained";

        /// <summary>As <see cref="Gained"/>.</summary>
        public const string Lost = "ui.change.lost";

        /// <summary>{0} = units, {1} = the trade resource whose warehouse was full.</summary>
        public const string Forfeited = "ui.change.forfeited";

        /// <summary>An incident that would have taken something from a player who has none of it.</summary>
        public const string NothingToLose = "ui.change.nothing_to_lose";

        /// <summary>Every key above, for <c>OccurrencesContentTests</c>. A new code-resolved key goes here too.</summary>
        public static readonly string[] AllKeys = { Sender, CostUnits, GoldGained, GoldLost, Gained, Lost, Forfeited, NothingToLose };
    }
}
