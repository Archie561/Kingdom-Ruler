namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>One moment to celebrate, already localized.</summary>
    public readonly struct AnnouncementViewData
    {
        public readonly AnnouncementKind Kind;
        public readonly string           Text;

        public AnnouncementViewData(AnnouncementKind kind, string text)
        {
            Kind = kind;
            Text = text;
        }
    }
}
