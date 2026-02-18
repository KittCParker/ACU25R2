using System;
using PX.Data;
using PX.Objects.SO;
using PX.Data.EP;
using PX.Objects.CM;
using PX.Objects.AR;

namespace PX.Objects.Portals.SP.DAC
{
	[PXHidden]
	public class SPPayment : PXBqlTable, IBqlTable
	{
		public new abstract class curyOrigDocAmt : Data.BQL.BqlDecimal.Field<curyOrigDocAmt> { }
		[PXCurrency(typeof(SPPayment.adjgCuryInfoID), typeof(SPPayment.origDocAmt))]
		[PXUIField(DisplayName = "Payment Amount", Visibility = PXUIVisibility.SelectorVisible)]
		[CuryText(typeof(SOOrder.curyID))]
		public decimal? CuryOrigDocAmt { get; set; }

		public abstract class adjgCuryInfoID : PX.Data.BQL.BqlLong.Field<adjgCuryInfoID> { }
		public long? AdjgCuryInfoID { get; set; }

		public abstract class origDocAmt : PX.Data.BQL.BqlDecimal.Field<origDocAmt> { }

		public decimal? OrigDocAmt { get; set; }

		public string AdjgRefNbr { get; set; }

		public string AdjgDocType { get; set; }

		[PXDate()]
		[PXUIField(DisplayName = "Payment Date", Visibility = PXUIVisibility.SelectorVisible, Enabled = false)]
		public DateTime? DocDate { get; set; }

		[PXUIField(DisplayName = "Status", Visibility = PXUIVisibility.SelectorVisible, Enabled = false)]
		public string Status { get; set; }

		public bool? Released { get; set; }

		public bool? Voided { get; set; }

		[PXDefault("", PersistingCheck = PXPersistingCheck.NullOrBlank)]
		[PXUIField(DisplayName = "Card/Account Nbr.", Enabled = false, Visibility = PXUIVisibility.SelectorVisible)]
		public string CustomerPaymentMethodDescr { get; set; }

		[PXDefault()]
		[PXUIField(DisplayName = "Reference Nbr.", Visibility = PXUIVisibility.SelectorVisible, TabOrder = 1)]
		[PXFieldDescription]
		[ARPaymentType.RefNbr(typeof(Search2<AR.Standalone.ARRegisterAlias.refNbr,
			InnerJoinSingleTable<ARPayment, On<ARPayment.docType, Equal<AR.Standalone.ARRegisterAlias.docType>,
				And<ARPayment.refNbr, Equal<AR.Standalone.ARRegisterAlias.refNbr>>>,
			InnerJoinSingleTable<Customer, On<AR.Standalone.ARRegisterAlias.customerID, Equal<Customer.bAccountID>>>>,
			Where<AR.Standalone.ARRegisterAlias.docType, Equal<Current<ARPayment.docType>>,
				And<Match<Customer, Current<AccessInfo.userName>>>>,
			OrderBy<Desc<AR.Standalone.ARRegisterAlias.refNbr>>>), Filterable = true, IsPrimaryViewCompatible = true)]
		public string RefNbr { get; set; }

		public int? RecordID { get; set; }
	}
}
