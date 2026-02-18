using System;
using PX.Data;
using PX.Objects.AP;
using PX.Objects.CN.Common.Extensions;
using PX.Objects.CN.Subcontracts.SC.DAC;

namespace PX.Objects.CN.Subcontracts.SC.Descriptor.Attributes
{
    public class SubcontractSearchableAttribute : PXSearchableAttribute
    {
        private const string TitlePrefix = "{0} - {2}";
        private const string FirstLineFormat = "{0}{1:d}{2}{3}{4}";
        private const string SecondLineFormat = "{0}";

        private static readonly Type[] FieldsForTheFirstLine =
        {
            typeof(Subcontract.orderType),
            typeof(Subcontract.orderDate),
            typeof(Subcontract.status),
            typeof(Subcontract.vendorRefNbr),
            typeof(Subcontract.expectedDate)
        };

        private static readonly Type[] Fields =
        {
            typeof(Subcontract.vendorRefNbr),
            typeof(Subcontract.orderDesc)
        };

        private static readonly Type[] TitleFields =
        {
            typeof(Subcontract.orderNbr),
            typeof(Subcontract.vendorID),
            typeof(Vendor.acctName)
        };

        public SubcontractSearchableAttribute()
            : base(PX.Objects.SM.SearchCategory.PO, TitlePrefix, TitleFields, Fields)
        {
            NumberFields = typeof(Subcontract.orderNbr).CreateArray();
            Line1Format = FirstLineFormat;
            Line1Fields = FieldsForTheFirstLine;
            Line2Format = SecondLineFormat;
            Line2Fields = typeof(Subcontract.orderDesc).CreateArray();
            MatchWithJoin = typeof(InnerJoin<Vendor, On<Vendor.bAccountID, Equal<Subcontract.vendorID>>>);
            SelectForFastIndexing =
                typeof(Select2<Subcontract, InnerJoin<Vendor, On<Subcontract.vendorID, Equal<Vendor.bAccountID>>>>);
        }

        public override SearchIndex BuildSearchIndex(PXCache cache, object commitment, PXResult result, string noteText)
        {
            var content = BuildContent(cache, commitment, result);
            return new SearchIndex
            {
                IndexID = Guid.NewGuid(),
                NoteID = (Guid?) cache.GetValue(commitment, typeof(Note.noteID).Name),
                Category = category,
                Content = $"{content} {noteText}",
                EntityType = typeof(Subcontract).FullName
			};
        }
    }
}
