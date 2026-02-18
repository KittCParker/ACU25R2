using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.SM;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.GL;

namespace PX.Objects.AP.InvoiceRecognition.DAC
{
    [PXInternalUseOnly]
    public sealed class EMailAccountExt : PXCacheExtension<EMailAccount>
    {
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.apDocumentRecognition>();

		[PXDBBool]
        [PXUIField(DisplayName = "Submit Incoming Documents")]
        public bool? SubmitToIncomingAPDocuments { get; set; }
        public abstract class submitToIncomingAPDocuments : BqlBool.Field<submitToIncomingAPDocuments> { }
		public abstract class defaultBranchID : PX.Data.BQL.BqlInt.Field<defaultBranchID> { }

		[Branch(addDefaultAttribute: false, useDefaulting: false, Required = false)]
		[PXUIField(DisplayName = "Default Branch")]
		public int? DefaultBranchID { get; set; }
	}
}
