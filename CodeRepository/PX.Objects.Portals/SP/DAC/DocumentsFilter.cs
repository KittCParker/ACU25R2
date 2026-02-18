using System;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.CM;
using PX.Objects.IN;

namespace PX.Objects.Portals.SP.DAC;

[PXHidden]
public class SPDocumentsFilter : PXBqlTable, IBqlTable
{
	#region SelectedTotal
	public abstract class selectedTotal : BqlDecimal.Field<selectedTotal> { }
	[PXBaseCury()]
	[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
	[PXUIField(DisplayName = "Total Balance Selected", Enabled = false)]
	[CuryText(typeof(curyID))]
	public virtual decimal? SelectedTotal { get; set; }
	#endregion

	#region DocumentsSelected

	public abstract class documentsSelected : BqlInt.Field<documentsSelected> { }
	[PXInt]
	[PXDefault(0, PersistingCheck = PXPersistingCheck.Nothing)]
	[PXUIField(DisplayName = "Documents Selected", Enabled = false)]
	public virtual int? DocumentsSelected { get; set; }

	#endregion

	#region CuryID
	public abstract class curyID : PX.Data.BQL.BqlString.Field<curyID> { }
	[PXDBString(5, IsUnicode = true, InputMask = ">LLLLL", IsKey = true)]
	[PXSelector(typeof(Currency.curyID))]
	[PXDefault(typeof(Current<AccessInfo.baseCuryID>))]
	[PXUIField(DisplayName = "Payment Currency", Enabled = false)]
	public virtual string? CuryID { get; set; }
	#endregion
}

[PXHidden]
public class SPDocumentsTotal : PXBqlTable, IBqlTable
{
	#region UnbilledOrderQtyTotal
	public abstract class unbilledOrderQtyTotal : PX.Data.BQL.BqlDecimal.Field<unbilledOrderQtyTotal> { }
	[PXUIField(DisplayName = "Total Unbilled Quantity", Enabled = false)]
	[PXQuantity]
	public virtual decimal? UnbilledOrderQtyTotal { get; set; }
	#endregion

	#region OpenOrderQtyTotal
	public abstract class openOrderQtyTotal : PX.Data.BQL.BqlDecimal.Field<openOrderQtyTotal> { }
	[PXUIField(DisplayName = "Total Unshipped Quantity", Enabled = false)]
	[PXQuantity]
	public virtual decimal? OpenOrderQtyTotal { get; set; }
	#endregion

	#region OutstandingTotal
	public abstract class outstandingTotal : PX.Data.BQL.BqlDecimal.Field<outstandingTotal> { }
	[PXCury(typeof(curyID))]
	[CuryText(typeof(curyID))]
	[PXUIField(DisplayName = "Outstanding Total", Enabled = false)]
	public virtual decimal? OutstandingTotal { get; set; }
	#endregion

	#region OverdueTotal
	[PXCury(typeof(curyID))]
	[PXUIField(DisplayName = "Overdue Total", Enabled = false)]
	[CuryText(typeof(curyID))]
	public virtual decimal? OverdueTotal { get; set; }
	#endregion

	#region Due7Days
	[PXCury(typeof(curyID))]
	[PXUIField(DisplayName = "Overdue and due within 7 days", Enabled = false)]
	[CuryText(typeof(curyID))]
	public virtual decimal? Due7Days { get; set; }
	#endregion

	#region UnappliedPayment
	public abstract class unappliedPayment : BqlDecimal.Field<unappliedPayment> { }
	[PXCury(typeof(curyID))]
	[CuryText(typeof(curyID))]
	[PXUIField(DisplayName = "Unapplied Payments", Enabled = false)]
	public virtual decimal? UnappliedPayment { get; set; }
	#endregion
	
	#region CustomerBalance
	public abstract class customerBalance : PX.Data.BQL.BqlDecimal.Field<customerBalance> { }
	[PXCury(typeof(curyID))]
	[PXUIField(DisplayName = "Balance", Enabled = false)]
	[CuryText(typeof(curyID))]
	public virtual decimal? CustomerBalance
	{
		get;
		set;
	}
	#endregion

	#region CuryID
	public abstract class curyID : PX.Data.BQL.BqlString.Field<curyID> { }
	[PXDBString(5, IsUnicode = true, InputMask = ">LLLLL", IsKey = true)]
	[PXSelector(typeof(Currency.curyID))]
	[PXDefault(typeof(Current<AccessInfo.baseCuryID>))]
	[PXUIField(DisplayName = "Payment Currency", Enabled = false)]
	public virtual string? CuryID { get; set; }
	#endregion

	#region CurySymbol
	public abstract class curySymbol : PX.Data.BQL.BqlString.Field<curySymbol> { }
	[PXString()]
	public virtual string? CurySymbol { get; set; }
	#endregion
}
