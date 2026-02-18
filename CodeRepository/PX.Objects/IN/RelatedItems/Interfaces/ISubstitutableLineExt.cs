namespace PX.Objects.IN.RelatedItems
{
    public interface ISubstitutableLineExt
    {
        bool? SuggestRelatedItems { get; set; }

        string RelatedItems { get; set; }

        int? RelatedItemsRelation { get; set; }

        int? RelatedItemsRequired { get; set; }

        int? HistoryLineID { get; set; }
    }
}
