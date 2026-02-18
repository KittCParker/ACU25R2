using PX.Common;
using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN.DAC;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.IN.GraphExtensions
{
	public abstract class DocumentLotSerialAttributesGridExt<TGraph, TDocument, TLine, TSplit, TAttributesHeader>
		: LotSerialAttributesGridExt<TGraph, TAttributesHeader>
		where TGraph : PXGraph
		where TDocument : class, IBqlTable, ILotSerialTrackableDocument, new()
		where TLine : class, IBqlTable, ILotSerialTrackableLine, new()
		where TSplit : class, IBqlTable, ILotSerialTrackableLineSplit, new()
		where TAttributesHeader : class, ILotSerialAttributesHeader, IBqlTable, new()
	{
		#region Views

		public IEnumerable LotSerialAttributes()
		{
			var internalView = new PXView(Base, true, PXView.View.BqlSelect);

			int startRow = PXView.StartRow;
			int maximumRows = PXView.MaximumRows;
			int totalRows = 0;

			foreach (INItemLotSerialAttribute attribute in internalView.Select(
				PXView.Currents, PXView.Parameters, PXView.Searches, PXView.SortColumns, PXView.Descendings, PXView.Filters,
				ref startRow, maximumRows, ref totalRows))
			{
				if (string.IsNullOrEmpty(attribute.LotSerialNbr))
					continue;

				internalView.Cache.SetStatus(attribute, PXEntryStatus.Held);
				yield return attribute;
			}
			PXView.StartRow = 0;
		}

		#endregion

		#region Actions
		public PXAction<TDocument> useAttributesFromFirstLine;

		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField(DisplayName = Messages.UseAttributesFromFirstLine, Enabled = false, MapEnableRights = PXCacheRights.Update)]
		protected virtual IEnumerable UseAttributesFromFirstLine(PXAdapter adapter)
		{
			var allSplits = GetCurrentDocumentLineOrderedSplits();
			TSplit firstSplit = null;
			TAttributesHeader firstLineAttributesHeader = null;

			foreach (var split in allSplits)
			{
				if (firstSplit == null)
				{
					firstSplit = split;
					firstLineAttributesHeader = GetAttributesHeader(split.InventoryID, split.LotSerialNbr, false);

					continue;
				}
				var splitAttributeHeader = GetAttributesHeader(split.InventoryID, split.LotSerialNbr, true);

				foreach (var attributeID in GetActiveAttributeIdentifiers(split.InventoryID))
				{
					var attributeValue = GetValue(firstLineAttributesHeader, attributeID);
					splitAttributeHeader = SetValue(splitAttributeHeader, attributeID, attributeValue);
				}
			}

			return adapter.Get();
		}

		#endregion

		#region Initialize
		public override void Initialize()
		{
			base.Initialize();

			const string FieldName = nameof(ILotSerialTrackableLineSplit.MfgLotSerialNbr);
			Base.FieldSelecting.AddAbstractHandler<TSplit>(FieldName, (e) => MfgLotSerialNbrFieldSelecting(FieldName, e));
			Base.FieldUpdating.AddAbstractHandler<TSplit>(FieldName, (e) => MfgLotSerialNbrFieldUpdating(FieldName, e));
		}
		#endregion Initialize

		#region Event Handlers
		protected virtual void MfgLotSerialNbrFieldSelecting(string fieldName, AbstractEvents.IFieldSelecting<TSplit, IBqlField> e)
		{
			var split = e.Row;

			object returnState = GetAttributesHeaderView().Cache.GetStateExt(
				GetAttributesHeader(split?.InventoryID, split?.LotSerialNbr, false), fieldName);

			if (returnState is PXFieldState state)
			{
				if (!PXAccess.FeatureInstalled<FeaturesSet.lotSerialAttributes>())
				{
					state.Visibility = PXUIVisibility.Invisible;
					state.Visible = false;
				}

				state.Enabled = LotSerialGenerated(split)
					&& !IsAttributeReadonlyForDocument(Base.Caches<TDocument>().Rows.Current);

				state.SetFieldName(fieldName);
				e.ReturnState = state;
				e.ReturnValue = state.Value;
			}
		}

		protected virtual void MfgLotSerialNbrFieldUpdating(string fieldName, AbstractEvents.IFieldUpdating<TSplit, IBqlField> e)
		{
			var split = e.Row;

			if (split?.InventoryID == null || split.LotSerialNbr == null)
				return;

			var attributesHeader = GetAttributesHeader(split.InventoryID, split.LotSerialNbr, true);

			var cache = GetAttributesHeaderView().Cache;
			cache.SetValueExt(attributesHeader, fieldName, e.NewValue);
			cache.Update(attributesHeader);
		}

		protected virtual void _(Events.RowSelected<TDocument> e)
		{
			if (e.Row == null) return;
			useAttributesFromFirstLine.SetEnabled(!IsAttributeReadonlyForDocument(e.Row));
			Base.Caches<INItemLotSerialAttribute>().AllowUpdate = !IsAttributeReadonlyForDocument(e.Row);
		}

		protected virtual void _(Events.RowSelected<TSplit> e)
		{
			TLine currentLine = Base.Caches<TLine>().Rows.Current;
			var inventoryID = e.Row?.InventoryID ?? currentLine?.InventoryID;

			var itemAttributes = GetActiveAttributeIdentifiers(inventoryID);
			var hasAttributes = itemAttributes?.Any() == true;
			useAttributesFromFirstLine.SetVisible(hasAttributes);

			Base.Caches<INItemLotSerialAttribute>().AllowSelect = hasAttributes;
		}

		protected virtual void _(Events.RowUpdated<TSplit> e)
		{
			if (e.OldRow.LotSerialNbr != e.Row.LotSerialNbr && LotSerialGenerated(e.Row))
			{
				CopyLotSerialAttributeValues(e.Row);
			}
		}

		protected virtual void _(Events.RowInserted<TSplit> e)
		{
			if (LotSerialGenerated(e.Row))
			{
				CopyLotSerialAttributeValues(e.Row);
			}
		}

		#endregion Event Handlers
		#region Overrides

		/// Overrides <seealso cref="PXGraph.PrePersist()"/>
		[PXOverride]
		public bool PrePersist(
			Func<bool> base_PrePersist)
		{
			var documentCache = Base.Caches<TDocument>();
			var document = documentCache.Rows.Current;

			if (document != null && documentCache.GetStatus(document).IsIn(PXEntryStatus.Inserted, PXEntryStatus.Updated) &&
					(Base.Caches<TSplit>().IsDirty || Base.Caches<TAttributesHeader>().IsDirty ||
					(document.Hold != true && documentCache.GetOriginal(document)?.Hold == true)))
			{
				var existingSplitHeaderSet = DeleteOrphanedLotSerialAttributes();

				foreach (var splitHeader in existingSplitHeaderSet)
				{
					if (!string.IsNullOrEmpty(splitHeader.Key.lotSerialNbr))
					{
						VerifyRequiredAttributes(splitHeader.Value ??
							new TAttributesHeader() { InventoryID = splitHeader.Key.inventoryID, LotSerialNbr = splitHeader.Key.lotSerialNbr });
					}
				}
			}

			return base_PrePersist();
		}

		protected override bool AllowEmptyRequiredAttribute()
		{
			return Base.Caches<TDocument>().Rows.Current?.Hold == true;
		}

		protected override bool ShowErrorOnAttributeField()
		{
			return false;
		}

		protected override bool GetAttributeEnabled(INItemLotSerialAttribute attribute)
		{
			return LotSerialGenerated(Base.Caches<TSplit>().Rows.Current);
		}

		#endregion Overrides
		#region Methods

		#region Abstract
		protected abstract bool IsAttributeReadonlyForDocument(TDocument document);
		protected abstract IEnumerable<TSplit> GetAllCurrentDocumentSplits();
		protected abstract IEnumerable<TAttributesHeader> GetAllCurrentDocumentLotSerialAttributesHeaders();
		protected abstract IEnumerable<TSplit> GetCurrentDocumentLineOrderedSplits();

		protected virtual TAttributesHeader FillAttributesHeaderKeys(TSplit split)
		{
			return new TAttributesHeader()
			{
				InventoryID = split.InventoryID,
				LotSerialNbr = split.LotSerialNbr
			};
		}
		#endregion Abstract

		protected virtual bool LotSerialGenerated(TSplit split)
		{
			return !string.IsNullOrEmpty(split?.LotSerialNbr) &&
				(string.IsNullOrEmpty(split.AssignedNbr) || !INLotSerialNbrAttribute.StringsEqual(split.AssignedNbr, split.LotSerialNbr));
		}

		protected virtual IEnumerable<string> GetActiveAttributeIdentifiers(int? inventoryID)
		{
			return base.GetAttributes(inventoryID)
				.Where(a => a.IsActive == true)
				.Select(a => a.AttributeID);
		}

		private Dictionary<(int? inventoryID, string lotSerialNbr), TAttributesHeader> DeleteOrphanedLotSerialAttributes()
		{
			var lotSerialNumbers = GetAllCurrentDocumentSplits()
				.GroupBy(s => (s.InventoryID, s.LotSerialNbr.ToUpper()))
				.ToDictionary(s => s.Key, s => (TAttributesHeader)null);

			var attributeHeaders = GetAllCurrentDocumentLotSerialAttributesHeaders();

			foreach (var attributeHeader in attributeHeaders)
			{
				var key = (attributeHeader.InventoryID, attributeHeader.LotSerialNbr?.ToUpper());

				if (!lotSerialNumbers.ContainsKey(key))
				{
					GetAttributesHeaderView().Delete(attributeHeader);
				}
				else
				{
					lotSerialNumbers[key] = attributeHeader;
				}
			}

			return lotSerialNumbers;
		}

		protected virtual TAttributesHeader CopyLotSerialAttributeValues(TSplit split)
		{
			var existingAttributesHeader = GetAttributesHeader(split.InventoryID, split.LotSerialNbr, false);
			if (existingAttributesHeader != null)
				return existingAttributesHeader;

			INItemLotSerialAttributesHeader releasedAttributesHeader =
				INItemLotSerialAttributesHeader.PK.Find(Base, split.InventoryID, split.LotSerialNbr);

			if (releasedAttributesHeader == null)
				return null;

			var attributesHeaderView = GetAttributesHeaderView();
			TAttributesHeader currentAttributesHeader = FillAttributesHeaderKeys(split);
			currentAttributesHeader = attributesHeaderView.Insert(currentAttributesHeader);

			currentAttributesHeader.MfgLotSerialNbr = releasedAttributesHeader.MfgLotSerialNbr;
			currentAttributesHeader = attributesHeaderView.Update(currentAttributesHeader);

			foreach (string attributeID in GetActiveAttributeIdentifiers(split.InventoryID))
			{
				object attributeValue = GetValue(releasedAttributesHeader, attributeID);
				if (attributeValue != null)
				{
					SetValue(currentAttributesHeader, attributeID, attributeValue);
				}
			}

			return currentAttributesHeader;
		}

		#endregion Methods
	}
}
