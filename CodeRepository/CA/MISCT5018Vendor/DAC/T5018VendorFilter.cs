using System;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;

namespace PX.Objects.Localizations.CA
{
	/// <exclude/>
	[PXHidden]
	[Serializable]
	[PXCacheName("T5018 Vendor Report Details Filter")]
	public class T5018VendorFilter : T5018EFileRow, IBqlTable
	{
		#region Report Fields

		#region BAccountID
		public abstract class bAccountID : BqlInt.Field<bAccountID> { }
		[PXDBInt(BqlField = typeof(T5018EFileRow.bAccountID))]
		[PXSelector(typeof(SearchFor<T5018EFileRow.bAccountID>.In<
				SelectFrom<T5018EFileRow>.
				AggregateTo<GroupBy<T5018EFileRow.bAccountID>>>),
			SubstituteKey = typeof(T5018EFileRow.vAcctCD))]
		public virtual int? BAccountID
		{
			get;
			set;
		}
		#endregion

		#endregion
	}
}
