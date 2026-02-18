using System;

using PX.Data;
using PX.Objects.AR;
using PX.Objects.CM.Extensions;

namespace PX.Objects.SO.DAC.Unbound
{
	/// <summary>
	/// All data needed to perform increase authorized amount operation for document
	/// </summary>
	[PXCacheName(Messages.IncreaseCCPayment)]
	[PXVirtual]
	public class SOIncreaseAuthorizedAmountDialog : PXBqlTable, IBqlTable
	{
		#region WarningMessage
		public abstract class warningMessage : PX.Data.BQL.BqlString.Field<warningMessage> { }

		/// <summary>
		/// Warning message shows in case of multiple application of the payment
		/// </summary>
		[PXString(IsUnicode = true)]
		[PXUIField(DisplayName = "Warning")]
		public virtual string WarningMessage
		{
			get;
			set;
		}
		#endregion
		#region InstanceType
		public abstract class instanceType : PX.Data.BQL.BqlString.Field<instanceType> { }

		/// <summary>
		/// Type of document to be increased by increase authorized amount operation
		/// </summary>
		[PXString]
		[ARPaymentType.ListEx()]
		[PXUIField(DisplayName = "Type", Enabled = false, TabOrder = 2)]
		public virtual string InstanceType
		{
			get;
			set;
		}
		#endregion

		#region Reference Number
		public abstract class referenceNumber : PX.Data.BQL.BqlString.Field<referenceNumber> { }

		/// <summary>
		/// Number of document to be increased by increase authorized amount operation
		/// </summary>
		[PXString(IsUnicode = true)]
		[PXUIField(DisplayName = "Reference Nbr", Enabled = false, TabOrder = 3)]
		public virtual string ReferenceNumber
		{
			get;
			set;
		}
		#endregion

		#region CuryID
		public abstract class curyID : PX.Data.BQL.BqlString.Field<curyID> { }

		/// <summary>
		/// Currency ID of document to be increased (display to user)
		/// </summary>
		[PXString(5, IsUnicode = true, InputMask = ">LLLLL")]
		[PXSelector(typeof(Currency.curyID))]
		[PXUIField(DisplayName = "Currency", Enabled = false, TabOrder = 4)]
		public virtual string CuryID
		{
			get;
			set;
		}
		#endregion

		#region CuryInfoID
		public abstract class curyInfoID : PX.Data.BQL.BqlLong.Field<curyInfoID> { }

		/// <summary>
		/// Currency info ID of document to be increased
		/// </summary>
		[PXLong]
		public virtual long? CuryInfoID
		{
			get;
			set;
		}
		#endregion

		#region CuryAuthorizedAmt
		public abstract class curyAuthorizedAmt : Data.BQL.BqlDecimal.Field<curyAuthorizedAmt> { }

		/// <summary>
		/// Authorized amount of document (in a currency of document)
		/// </summary>
		[PXCurrency(typeof(curyInfoID), typeof(authorizedAmt))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Authorized", Enabled = false, TabOrder = 5)]
		public virtual decimal? CuryAuthorizedAmt
		{
			get;
			set;
		}
		#endregion
		#region AuthorizedAmt
		public abstract class authorizedAmt : Data.BQL.BqlDecimal.Field<authorizedAmt> { }

		/// <summary>
		/// Authorized amount of document (in a base currency)
		/// </summary>
		[PXBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? AuthorizedAmt
		{
			get;
			set;
		}
		#endregion

		#region CuryOrigAdjAmt
		public abstract class curyOrigAdjAmt : PX.Data.BQL.BqlDecimal.Field<curyOrigAdjAmt> { }

		/// <summary>
		/// Applied amount of document (in a currency of document)
		/// </summary>
		[PXCurrency(typeof(curyInfoID), typeof(origAdjAmt))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Applied to Document", Enabled = false, TabOrder = 6)]
		public virtual decimal? CuryOrigAdjAmt
		{
			get;
			set;
		}
		#endregion
		#region OrigAdjAmt
		public abstract class origAdjAmt : PX.Data.BQL.BqlDecimal.Field<origAdjAmt> { }

		/// <summary>
		/// Applied amount of document (in a base currency)
		/// </summary>
		[PXBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual Decimal? OrigAdjAmt
		{
			get;
			set;
		}
		#endregion

		#region CuryAuthorizedAmtNew
		public abstract class curyAuthorizedAmtNew : Data.BQL.BqlDecimal.Field<curyAuthorizedAmtNew> { }

		/// <summary>
		/// New increased amount of document (in a currency of document)
		/// </summary>
		[PXCurrency(typeof(curyInfoID), typeof(authorizedAmtNew))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Authorized", TabOrder = 0)]
		public virtual decimal? CuryAuthorizedAmtNew
		{
			get;
			set;
		}
		#endregion
		#region CuryAuthorizedAmtMax
		public abstract class curyAuthorizedAmtMax : Data.BQL.BqlDecimal.Field<curyAuthorizedAmtMax> { }
		/// <summary>
		/// Maximum possible amount of document (in a currency of document)
		/// </summary>
		[PXDecimal]
		public virtual decimal? CuryAuthorizedAmtMax
		{
			get;
			set;
		}
		#endregion
		#region AuthorizedAmt
		public abstract class authorizedAmtNew : Data.BQL.BqlDecimal.Field<authorizedAmtNew> { }

		/// <summary>
		/// New increased amount of document (in a base currency)
		/// </summary>
		[PXBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? AuthorizedAmtNew
		{
			get;
			set;
		}
		#endregion

		#region CuryOrigAdjAmtNew
		public abstract class curyOrigAdjAmtNew : PX.Data.BQL.BqlDecimal.Field<curyOrigAdjAmtNew> { }

		/// <summary>
		/// New increased applied amount (in a currency of document)
		/// </summary>
		[PXCurrency(typeof(curyInfoID), typeof(origAdjAmtNew))]
		[PXFormula(typeof(Add<curyOrigAdjAmt, Sub<curyAuthorizedAmtNew, curyAuthorizedAmt>>))]
		[PXUIField(DisplayName = "Applied to Document", Enabled = false, TabOrder = 1)]
		public virtual decimal? CuryOrigAdjAmtNew
		{
			get;
			set;
		}
		#endregion
		#region OrigAdjAmtNew
		public abstract class origAdjAmtNew : PX.Data.BQL.BqlDecimal.Field<origAdjAmtNew> { }

		/// <summary>
		/// New increased applied amount (in a base currency)
		/// </summary>
		[PXBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? OrigAdjAmtNew
		{
			get;
			set;
		}
		#endregion
	}
}
