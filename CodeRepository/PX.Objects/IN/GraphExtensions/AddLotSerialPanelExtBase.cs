using PX.Common;
using PX.CS;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.Common;
using PX.Objects.IN.DAC.Projections;
using PX.Objects.IN.DAC.Unbound;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.IN.GraphExtensions
{
	public abstract class AddLotSerialPanelExtBase<TGraph, TDocument, TLine, TSplit> : LotSerialGraphExtBase<TGraph>
		where TGraph : PXGraph
		where TDocument : class, IBqlTable, new()
		where TLine : class, IBqlTable, ILSPrimary, new()
		where TSplit : class, IBqlTable, ILSDetail, new()
	{
		public LineSplittingExtension<TGraph, TDocument, TLine, TSplit> LineSplittingExt => Base.FindImplementation<LineSplittingExtension<TGraph, TDocument, TLine, TSplit>>();

		public override void Initialize()
		{
			base.Initialize();

			LotSerialNbrResult.AllowDelete = LotSerialNbrResult.AllowInsert = false;

			var headerCache = Base.Caches<INItemLotSerialAttributesHeaderSelected>();

			PXUIFieldAttribute.SetEnabled(headerCache, null, false);
			PXUIFieldAttribute.SetEnabled<INItemLotSerialAttributesHeaderSelected.selected>(headerCache, null, true);
			PXUIFieldAttribute.SetEnabled<INItemLotSerialAttributesHeaderSelected.qtySelected>(headerCache, null, true);

			// we have to set UDFs Enabled property manually because platform doesn't return PXEventSubscriberAttribute for these fields in GetAttributes
			// when we set Enabled for all grid rows
			//todo: LotSerialAttributes: create a task for platform to add ability to disable UDF columns in SetEnabled(headerCache, null, false);
			foreach (var attributeField in headerCache.Fields.Where(f => f.StartsWith(KeyValueHelper.AttributePrefix, StringComparison.OrdinalIgnoreCase)))
			{
				Base.FieldSelecting.AddHandler(typeof(INItemLotSerialAttributesHeaderSelected), attributeField, OnAttributeFieldSelecting);
			}
		}

		protected virtual void OnAttributeFieldSelecting(PXCache sender, PXFieldSelectingEventArgs e)
		{
			var returnState = (PXFieldState)e.ReturnState;
			if (returnState == null)
			{
				e.ReturnState = returnState = PXFieldState.CreateInstance(e.ReturnState, typeof(object));
			}

			returnState.Enabled = false;
		}

		public PXFilter<AddLotSerialHeader> LotSerialNbrHeader;

		[PXCopyPasteHiddenView]
		public SelectFrom<INItemLotSerialAttributesHeaderSelected>
			.Where<
				Brackets<
					AddLotSerialHeader.onlyAvailable.FromCurrent.NoDefault.IsNotEqual<True>
					.Or<INItemLotSerialAttributesHeaderSelected.qtyHardAvail.IsGreater<CS.decimal0>>>
				.And<
					AddLotSerialHeader.lotSerClassID.FromCurrent.NoDefault.IsNull
					.Or<INItemLotSerialAttributesHeaderSelected.lotSerClassID.IsEqual<AddLotSerialHeader.lotSerClassID.FromCurrent.NoDefault>>>
				.And<
					AddLotSerialHeader.inventoryID.FromCurrent.NoDefault.IsNull
					.Or<INItemLotSerialAttributesHeaderSelected.inventoryID.IsEqual<AddLotSerialHeader.inventoryID.FromCurrent.NoDefault>>>
				>
			.View LotSerialNbrResult;

		protected virtual IEnumerable lotSerialNbrResult()
		{
			var internalView = new PXView(Base, false, PXView.View.BqlSelect);

			var newFilters = new List<PXFilterRow>();

			if (PXView.Filters != null)
			{
				foreach (PXFilterRow filter in PXView.Filters)
				{
					newFilters.AddRange(ProcessResultFilter(filter));
				}
			}

			int startRow = PXView.StartRow;
			int maximumRows = PXView.MaximumRows;
			int totalRows = 0;

			foreach (var res in internalView.Select(
				PXView.Currents, PXView.Parameters, PXView.Searches, PXView.SortColumns, PXView.Descendings, newFilters.ToArray(),
				ref startRow, maximumRows, ref totalRows))
			{
				yield return res;
			}
			PXView.StartRow = 0;
		}

		private IEnumerable<PXFilterRow> ProcessResultFilter(PXFilterRow filter)
		{
			if (filter.DataField?.StartsWith(KeyValueHelper.AttributePrefix, StringComparison.OrdinalIgnoreCase) == true)
			{
				return ProcessResultFilterAttribute(filter, ConvertFieldNameToAttributeID(filter.DataField));
			}

			return new PXFilterRow[] { filter };
		}

		private IEnumerable<PXFilterRow> ProcessResultFilterAttribute(PXFilterRow filter, string attributeID)
		{
			if (filter.Condition != PXCondition.LIKE)
			{
				return new PXFilterRow[] { filter };
			}

			var attribute = GetKeyValueAttribute(attributeID);

			switch (attribute.ControlType)
			{
				case AttributeControlType.Combo:
				case AttributeControlType.MultiSelectCombo:
					return ProcessResultFilterAttributeCombo(filter, attribute);

				case AttributeControlType.Text:
				case AttributeControlType.GISelector:
					return new PXFilterRow[] { filter };

				default:
					return new PXFilterRow[0];
			}
		}

		private IEnumerable<PXFilterRow> ProcessResultFilterAttributeCombo(
			PXFilterRow filter, KeyValueHelper.Attribute crAttribute)
		{
			var filters = crAttribute.Values
				.Where(v => !v.Disabled &&
					v.Description?.IndexOf(filter.Value as string, StringComparison.OrdinalIgnoreCase) >= 0)
				.Select(v =>
				{
					var newFilter = (PXFilterRow)filter.Clone();
					newFilter.Value = v.ValueID;
					return newFilter;
				}).ToList();

			if (filters.Count == 0)
				return filters;

			filters[0].OpenBrackets = 1;
			filters[filters.Count - 1].CloseBrackets = 1;

			return filters;
		}

		public PXAction<TDocument> showAddLotSerialNbrPanel;
		[PXUIField(DisplayName = "Add Lot/Serial Nbr.", Enabled = false, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable ShowAddLotSerialNbrPanel(PXAdapter adapter)
		{
			PXView.InitializePanel InitAddLotSerialNbrPanel = (g, v) =>
			{
				var ext = g.FindImplementation<AddLotSerialPanelExtBase<TGraph, TDocument, TLine, TSplit>>();
				ext.RefreshAttributes(ext.LotSerialNbrHeader.Current);
				ext.LotSerialNbrHeader.Cache.SetDefaultExt<AddLotSerialHeader.branchID>(ext.LotSerialNbrHeader.Current);
			};

			if (LotSerialNbrHeader.AskExt(InitAddLotSerialNbrPanel) == WebDialogResult.OK)
			{
				AddLines();
				return AddSelectedLotSerialNbrs(adapter);
			}

			LotSerialNbrResult.Cache.Clear();
			return adapter.Get();
		}

		public PXAction<TDocument> addSelectedLotSerialNbrs;
		[PXUIField(DisplayName = Messages.Add, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXLookupButton(CommitChanges = true, DisplayOnMainToolbar = false)]
		public virtual IEnumerable AddSelectedLotSerialNbrs(PXAdapter adapter)
		{
			AddLines();
			LotSerialNbrResult.Cache.Clear();
			return adapter.Get();
		}

		protected virtual void AddLines()
		{
			var headerCache = LotSerialNbrResult.Cache;
			var cachedHeaders = headerCache.Cached
				.RowCast<INItemLotSerialAttributesHeaderSelected>()
				.Where(a => !headerCache.GetStatus(a).IsIn(PXEntryStatus.Deleted, PXEntryStatus.InsertedDeleted));
			foreach (INItemLotSerialAttributesHeaderSelected lotSerial in cachedHeaders)
			{
				if (lotSerial.Selected == true && lotSerial.QtySelected > decimal.Zero)
				{
					AddLineWithSplit(lotSerial);

					lotSerial.Selected = false;
					lotSerial.QtySelected = decimal.Zero;
					headerCache.Update(lotSerial);
				}
			}
		}

		protected virtual void AddLineWithSplit(INItemLotSerialAttributesHeaderSelected lotSerial)
		{
			var newLine = InsertLine(Base.Caches<TLine>().Rows.CreateInstance(), lotSerial);
			InsertSplit(Base.Caches<TSplit>().Rows.CreateInstance(), newLine, lotSerial);
		}

		protected abstract TLine InsertLine(TLine newLine, INItemLotSerialAttributesHeaderSelected lotSerial);
		protected abstract TSplit InsertSplit(TSplit newSplit, TLine line, INItemLotSerialAttributesHeaderSelected lotSerial);

		protected virtual void _(Events.FieldUpdated<AddLotSerialHeader, AddLotSerialHeader.lotSerClassID> e)
		{
			ResetFilterInventoryID(e.Cache, e.Row);
		}

		protected virtual void _(Events.RowUpdated<AddLotSerialHeader> e)
		{
			if (!e.Cache.ObjectsEqual<AddLotSerialHeader.lotSerClassID, AddLotSerialHeader.inventoryID>(e.Row, e.OldRow))
			{
				RefreshAttributes(e.Row);
			}
		}

		protected virtual void RefreshAttributes(AddLotSerialHeader header)
		{
			IEnumerable<INItemLotSerialAttribute> attributes;
			if (header.InventoryID != null)
			{
				attributes =
					SelectFrom<INItemLotSerialAttribute>
					.Where<
						INItemLotSerialAttribute.inventoryID.IsEqual<@P.AsInt>
						.And<INItemLotSerialAttribute.isActive.IsEqual<True>>>
					.OrderBy<INItemLotSerialAttribute.sortOrder.Asc>
					.View.ReadOnly.Select(Base, header.InventoryID)
					.RowCast<INItemLotSerialAttribute>();
			}
			else if (header.LotSerClassID != null)
			{
				attributes =
					SelectFrom<INItemLotSerialAttribute>
					.Where<
						Exists<
							SelectFrom<InventoryItem>
							.Where<
								InventoryItem.inventoryID.IsEqual<INItemLotSerialAttribute.inventoryID>
								.And<InventoryItem.lotSerClassID.IsEqual<@P.AsString>>>>
						.And<INItemLotSerialAttribute.isActive.IsEqual<True>>>
					.AggregateTo<GroupBy<INItemLotSerialAttribute.attributeID>>
					.OrderBy<INItemLotSerialAttribute.sortOrder.Asc>
					.View.ReadOnly.Select(Base, header.LotSerClassID)
					.RowCast<INItemLotSerialAttribute>();
			}
			else
			{
				attributes =
					SelectFrom<INItemLotSerialAttribute>
					.Where<INItemLotSerialAttribute.isActive.IsEqual<True>>
					.AggregateTo<GroupBy<INItemLotSerialAttribute.attributeID>>
					.OrderBy<INItemLotSerialAttribute.sortOrder.Asc>
					.View.ReadOnly.Select(Base)
					.RowCast<INItemLotSerialAttribute>();
			}
			header.AttributeIdentifiers = attributes?.Select(a => a.AttributeID).ToArray();
		}

		private void ResetFilterInventoryID(PXCache cache, AddLotSerialHeader filter)
		{
			var inventoryID = filter?.InventoryID;
			if (inventoryID == null) return;

			var inventory = InventoryItem.PK.Find(Base, inventoryID);
			if (inventory == null) return;

			if (filter.LotSerClassID != null && inventory.LotSerClassID != filter.LotSerClassID)
			{
				cache.SetValueExt<AddLotSerialHeader.inventoryID>(filter, null);
			}
		}

		protected virtual void _(Events.FieldUpdated<INItemLotSerialAttributesHeaderSelected, INItemLotSerialAttributesHeaderSelected.selected> e)
		{
			bool? selected = e.Row.Selected;
			decimal? qty = e.Row.QtySelected;
			if (selected == true)
			{
				if (qty == null || qty == 0m)
					e.Cache.SetValueExt<INItemLotSerialAttributesHeaderSelected.qtySelected>(e.Row, 1m);
			}
			else
				e.Cache.SetValueExt<INItemLotSerialAttributesHeaderSelected.qtySelected>(e.Row, 0m);
		}

		protected virtual void _(Events.FieldUpdated<INItemLotSerialAttributesHeaderSelected, INItemLotSerialAttributesHeaderSelected.qtySelected> e)
		{
			bool? selected = e.Row.Selected;
			decimal? qty = e.Row.QtySelected;
			if (qty > 0m && selected != true)
			{
				e.Cache.SetValueExt<INItemLotSerialAttributesHeaderSelected.selected>(e.Row, true);
			}
			else if ((qty == null || qty == 0m) && selected == true)
				e.Cache.SetValueExt<INItemLotSerialAttributesHeaderSelected.selected>(e.Row, false);
		}

		protected virtual void _(Events.RowSelected<TDocument> e)
		{
			if (e.Row == null) return;
			showAddLotSerialNbrPanel.SetEnabled(!IsDocumentReadonly(e.Row));
		}

		protected abstract bool IsDocumentReadonly(TDocument document);
	}
}
