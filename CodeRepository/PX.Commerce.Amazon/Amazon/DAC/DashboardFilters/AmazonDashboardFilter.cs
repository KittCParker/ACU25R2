#nullable enable

using PX.Commerce.Core;
using PX.Data;
using PX.Objects.IN;
using System;

namespace PX.Commerce.Amazon;
/// <summary>
/// Filter specific to Amazon InventoryReconcilationFilter dashboard
/// </summary>
[Serializable]
[PXCacheName("Inventory Reconciliation Filter")]
public class InventoryReconciliationFilter : PXBqlTable, IBqlTable
{
	/// <summary>
	/// The binding ID of the binding to display records for.
	/// </summary>
	[PXDBInt()]
	[PXUIField(DisplayName = "Store")]
	[PXSelector(typeof(Search<BCBinding.bindingID, Where<BCBinding.connectorType, Equal<AmazonConnector.azConnectorType>>>),
				[typeof(BCBinding.bindingName),
				typeof(BCBinding.isActive),
				typeof(BCBinding.isDefault) ],
				SubstituteKey = typeof(BCBinding.bindingName))]
	public virtual int? BindingID { get; set; }
	public abstract class bindingID : Data.BQL.BqlInt.Field<bindingID> { }

	/// <summary>
	/// Release Invoices
	/// </summary>
	#region ReleaseInvoices
	[PXDBBool]
	[PXUIField(DisplayName = "Release Invoices")]
	[PXDefault(false)]
	public virtual bool? ReleaseInvoices { get; set; }
	public abstract class releaseInvoices : PX.Data.BQL.BqlBool.Field<releaseInvoices> { }
	#endregion

	#region OrderDate
	/// <summary>
	/// The date of the document.
	/// </summary>
	[PXDBDate()]
	[PXDefault(typeof(AccessInfo.businessDate))]
	[PXUIField(DisplayName = "Date", Visibility = PXUIVisibility.SelectorVisible)]
	public virtual DateTime? OrderDate { get; set; }
	public abstract class orderDate : PX.Data.BQL.BqlDateTime.Field<orderDate> { }
	#endregion

	#region InventoryID

	/// <summary>
	/// The inventory ID of the Inventory Item to be sold or returned.
	/// </summary>
	[PXSelector(typeof(Search<InventoryItem.inventoryID, Where<InventoryItem.itemStatus, NotEqual<InventoryItemStatus.noSales>, And<Match<Current<AccessInfo.userName>>>>>),
				typeof(InventoryItem.inventoryCD), typeof(InventoryItem.descr),typeof(InventoryItem.itemStatus),typeof(InventoryItem.stkItem),typeof(InventoryItem.kitItem),
				SubstituteKey = typeof(InventoryItem.inventoryCD))]
	[PXDefault()]
	public virtual int? InventoryID { get; set; }

	public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }
	#endregion
}
