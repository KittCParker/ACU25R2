using System;
using System.Collections;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.Common;
using PX.Objects.Common.GraphExtensions.Abstract;

namespace PX.Objects.IN.GraphExtensions
{
	/// <exclude/>
	[PXCacheName(Messages.InventoryLinkFilter)]
	public class InventoryLinkFilter : PXBqlTable, IBqlTable
	{
		#region InventoryID
		[Inventory(IsKey = true)]
		public virtual Int32? InventoryID { get; set; }
		public abstract class inventoryID : BqlInt.Field<inventoryID> { }
		#endregion

		// Acuminator disable once PX1076 CallToInternalApi [Justification]
		[PXUIField(DisplayName = "Description", Enabled = false)]
		public abstract class AttachedInventoryDescription<TSelf, TGraph> : PXFieldAttachedTo<InventoryLinkFilter>.By<TGraph>.AsString.Named<TSelf>
			where TGraph : PXGraph
			where TSelf : PXFieldAttachedTo<InventoryLinkFilter>.By<TGraph>.AsString
		{
			public override string GetValue(InventoryLinkFilter Row) => InventoryItem.PK.Find(Base, Row?.InventoryID)?.Descr;
		}
	}

	public abstract class InventoryLinkFilterExtensionBase<TGraph, TGraphFilter, TGraphFilterInventoryID> : EntityLinkFilterExtensionBase<TGraph, TGraphFilter, TGraphFilterInventoryID, InventoryLinkFilter, InventoryLinkFilter.inventoryID, int?>
		where TGraph : PXGraph, PXImportAttribute.IPXPrepareItems, PXImportAttribute.IPXProcess
		where TGraphFilter : class, IBqlTable, new()
		where TGraphFilterInventoryID : class, IBqlField, IImplement<IBqlInt>
	{
		protected override string EntityViewName => nameof(SelectedItems);

		[PXVirtualDAC]
		[PXImport]
		[PXReadOnlyView]
		public PXSelect<InventoryLinkFilter> SelectedItems;
		public IEnumerable selectedItems() => GetEntities();

		[PXButton, PXUIField(DisplayName = "List")]
		public virtual void selectItems() => SelectedItems.AskExt();
		public PXAction<TGraphFilter> SelectItems;

		public abstract class AttachedInventoryDescription<TSelf> : InventoryLinkFilter.AttachedInventoryDescription<TSelf, TGraph>
			where TSelf : PXFieldAttachedTo<InventoryLinkFilter>.By<TGraph>.AsString
		{
		}
	}
}
