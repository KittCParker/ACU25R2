using System;
using PX.Data;

namespace PX.Objects.Extensions.PaymentTransaction
{
	[PXHidden]
	public class InputCCTransaction : PXBqlTable, IBqlTable
	{
		#region TranType
		public abstract class tranType : PX.Data.BQL.BqlString.Field<tranType> { }
		[PXString(IsUnicode = true)]
		[TranTypeList]
		[PXUIField(DisplayName = "Transaction type", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string TranType { get; set; }
		#endregion

		#region PCTranNumber
		public abstract class pCTranNumber : PX.Data.BQL.BqlString.Field<pCTranNumber> { }
		[PXString(50, IsUnicode = true)]
		[PXDefault]
		public virtual string PCTranNumber { get; set; }
		#endregion

		#region PCTranApiNumber
		public abstract class pCTranApiNumber : PX.Data.BQL.BqlString.Field<pCTranApiNumber> { }
		[PXString(50, IsUnicode = true)]
		[PXDefault]
		public virtual string PCTranApiNumber { get; set; }
		#endregion

		#region CommerceTranNumber
		public abstract class commerceTranNumber : PX.Data.BQL.BqlString.Field<commerceTranNumber> { }
		[PXString(50, IsUnicode = true)]
		[PXDefault]
		public virtual string CommerceTranNumber { get; set; }
		#endregion

		#region OrigPCTranNumber
		public abstract class origPCTranNumber : PX.Data.BQL.BqlString.Field<origPCTranNumber> { }
		[PXString(50, IsUnicode = true)]
		[PXDefault]
		public virtual string OrigPCTranNumber { get; set; }
		#endregion

		#region AuthNumber
		public abstract class authNumber : PX.Data.BQL.BqlString.Field<authNumber> { }
		[PXString(50, IsUnicode = true)]
		[PXDefault]
		[PXUIField(DisplayName = "Proc. Center Auth. Nbr.")]
		public virtual string AuthNumber { get; set; }
		#endregion

		#region TransactionDate
		public abstract class tranDate : PX.Data.BQL.BqlString.Field<tranDate> { }
		[PXDate]
		[PXUIField(DisplayName = "Transaction Date")]
		public virtual DateTime? TranDate { get; set; }
		#endregion

		#region ExtProfileId
		public abstract class extProfileId : PX.Data.BQL.BqlString.Field<extProfileId> { }
		[PXString(255, IsUnicode = true)]
		public virtual string ExtProfileId { get; set; }
		#endregion

		#region NeedSync
		public abstract class needValidation : PX.Data.BQL.BqlBool.Field<needValidation> { }
		[PXBool]
		[PXDefault(false)]
		public virtual bool? NeedValidation { get; set; }
		#endregion

		#region Amount
		public abstract class amount : PX.Data.BQL.BqlDecimal.Field<amount> { }
		[PXDecimal(4)]
		[PXDefault]
		public virtual decimal? Amount { get; set; }
		#endregion

		#region ExpirationDate
		public abstract class expirationDate : PX.Data.BQL.BqlDateTime.Field<expirationDate> { }
		[PXDate]
		public virtual DateTime? ExpirationDate { get; set; }
		#endregion

		#region CardType
		public abstract class cardType : PX.Data.BQL.BqlString.Field<cardType> { }

		/// <summary>
		/// Type of a card associated with the document. 
		/// </summary>
		[PXString]
		[PXUIField(DisplayName = "Card Type")]
		public virtual string CardType
		{
			get;
			set;
		}
		#endregion
	}
}
