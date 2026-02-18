using PX.Data;
using PX.Objects.AR;

namespace PX.Objects.Portals.SP.DAC
{
	/// <summary>
	/// ARPayment entity for the portal Generic Inquiry
	/// </summary>
	// Acuminator disable once PX1033 MissingPrimaryKeyDeclaration [Justification]
	// Acuminator disable once PX1034 MissingForeignKeyDeclaration [Justification]
	[PXPrimaryGraph(typeof(SPPaymentDetailsMaint))]
	[PXCacheName(SPMessages.ARPayment)]
	public class SPARPayment : ARPayment
	{
		public new abstract class docType : PX.Data.BQL.BqlString.Field<docType> { }
		public new abstract class refNbr : PX.Data.BQL.BqlString.Field<refNbr> { }
		public new abstract class extRefNbr : PX.Data.BQL.BqlString.Field<extRefNbr> { }
		public new abstract class curyOrigDocAmt : PX.Data.BQL.BqlDecimal.Field<curyOrigDocAmt> { }
		public new abstract class curyDocBal : PX.Data.BQL.BqlDecimal.Field<curyDocBal> { }
		public new abstract class curyUnappliedBal : PX.Data.BQL.BqlDecimal.Field<curyUnappliedBal> { }
		public new abstract class curyDiscTaken : PX.Data.BQL.BqlDecimal.Field<curyDiscTaken> { }
		public new abstract class curyID : PX.Data.BQL.BqlString.Field<curyID> { }
	}
}
