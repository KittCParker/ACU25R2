namespace PX.Objects.IN.RelatedItems
{
    public interface ISubstitutableDocument
    {
        int? CustomerID { get; set; }

        string CuryID { get; set; }

        bool? SuggestRelatedItems { get; set; }
    }
}
