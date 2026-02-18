using System;

using PX.Data;
using PX.Objects.AR;
using PX.Objects.CA;
using PX.Objects.CM;
using PX.Objects.Common.Attributes;
using PX.Objects.CS;

namespace PX.Objects.Portals.SP.DAC
{
	[PXHidden]
	[PXVirtual]
	public class SPQuickPayment : PXBqlTable, IBqlTable
	{
		#region PaymentMethodID
		public abstract class paymentMethodID : PX.Data.BQL.BqlString.Field<paymentMethodID> { }

		[PXDBString(10, IsUnicode = true)]
		[PXSelector(typeof(Search<PaymentMethod.paymentMethodID,
								Where<PaymentMethod.isActive, Equal<boolTrue>>>), DescriptionField = typeof(PaymentMethod.descr))]
		[PXUIFieldAttribute(DisplayName = "Payment Method", Required = true)]
		public virtual String? PaymentMethodID
		{
			get;
			set;
		}
		#endregion

		#region PMInstanceID
		public abstract class pMInstanceID : PX.Data.BQL.BqlInt.Field<pMInstanceID> { }

		[PXInt()]
		[PXUIField(DisplayName = "Payment Method")]
		[PXDefault(typeof(Search<CustomerPaymentMethod.pMInstanceID, Where<CustomerPaymentMethod.isActive, Equal<True>,
			And<CustomerPaymentMethod.availableOnPortals, Equal<True>,
				And<CustomerPaymentMethod.isPortalDefault, Equal<True>,
				And<CustomerPaymentMethod.bAccountID, Equal<Current<AccessInfo.bAccountID>>>>>>>),
			PersistingCheck = PXPersistingCheck.Nothing)]
		[PXSelector(typeof(Search<CustomerPaymentMethod.pMInstanceID, Where<CustomerPaymentMethod.isActive, Equal<True>,
			And<CustomerPaymentMethod.availableOnPortals, Equal<True>,
				And<CustomerPaymentMethod.bAccountID, Equal<Current<AccessInfo.bAccountID>>>>>>), DescriptionField = typeof(CustomerPaymentMethod.descr))]
		[DeprecatedProcessing]
		[DisabledProcCenter]
		public virtual Int32? PMInstanceID
		{
			get;
			set;
		}
		#endregion

		#region DocDesc
		public abstract class docDesc : PX.Data.BQL.BqlString.Field<docDesc> { }

		[PXString(Common.Constants.TranDescLength, IsUnicode = true)]
		[PXUIField(DisplayName = "Description", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual String? DocDesc
		{
			get;
			set;
		}
		#endregion

		#region CuryID
		public abstract class curyID : PX.Data.BQL.BqlString.Field<curyID> { }

		[PXString(5, IsUnicode = true, InputMask = ">LLLLL")]
		[PXUIField(DisplayName = "Currency", Enabled = false)]
		[PXDefault(typeof(Current<AccessInfo.baseCuryID>), PersistingCheck = PXPersistingCheck.Nothing)]
		[PXSelector(typeof(CM.Currency.curyID))]
		
		public virtual String? CuryID
		{
			get;
			set;
		}
		#endregion

		#region OrigDocAmt
		public abstract class origDocAmt : PX.Data.BQL.BqlDecimal.Field<origDocAmt> { }

		[PXBaseCury()]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Payment total", Enabled = false)]
		public virtual Decimal? OrigDocAmt
		{
			get;
			set;
		}
		#endregion

		#region NewCard
		public abstract class newCard : PX.Data.BQL.BqlBool.Field<newCard> { }
		[PXBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Add new card")]
		public virtual bool? NewCard
		{
			get;
			set;
		}

		#endregion
		#region NewEFT
		public abstract class newEFT : PX.Data.BQL.BqlBool.Field<newEFT> { }
		[PXBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Add new EFT")]
		public virtual bool? NewEFT
		{
			get;
			set;
		}
		#endregion

		#region SaveCard
		public abstract class saveCard : PX.Data.BQL.BqlBool.Field<saveCard> { }
		[PXBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Save this card for future payments")]
		public virtual bool? SaveCard
		{
			get;
			set;
		}
		#endregion

		#region SaveEFT
		public abstract class saveEFT : PX.Data.BQL.BqlBool.Field<saveEFT> { }
		[PXBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Save this EFT for future payments")]
		public virtual bool? SaveEFT
		{
			get;
			set;
		}
		#endregion

		#region ProceedWithoutPayment
		public abstract class proceedWithoutPayment : PX.Data.BQL.BqlBool.Field<proceedWithoutPayment> { }
		[PXBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Proceed Without Payment")]
		public virtual bool? ProceedWithoutPayment
		{
			get;
			set;
		}
		#endregion
	}
}
