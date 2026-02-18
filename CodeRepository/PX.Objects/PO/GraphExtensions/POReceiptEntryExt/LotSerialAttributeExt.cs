using PX.Common;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.BQLConstants;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.IN.DAC;
using PX.Objects.IN.GraphExtensions;
using PX.Objects.IN.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.PO.GraphExtensions.POReceiptEntryExt
{
	public class LotSerialAttributeExt :
		DocumentLotSerialAttributesGridExt<POReceiptEntry, POReceipt, POReceiptLine, POReceiptLineSplit, POReceiptItemLotSerialAttributesHeader>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.lotSerialAttributes>();

		#region Views

		[PXCopyPasteHiddenView]
		public
			SelectFrom<POReceiptItemLotSerialAttributesHeader>
			.Where<POReceiptItemLotSerialAttributesHeader.receiptType.IsEqual<POReceiptLineSplit.receiptType.FromCurrent.NoDefault>
				.And<POReceiptItemLotSerialAttributesHeader.receiptNbr.IsEqual<POReceiptLineSplit.receiptNbr.FromCurrent.NoDefault>>
				.And<POReceiptItemLotSerialAttributesHeader.inventoryID.IsEqual<POReceiptLineSplit.inventoryID.FromCurrent.NoDefault>>
				.And<POReceiptItemLotSerialAttributesHeader.lotSerialNbr.IsEqual<POReceiptLineSplit.lotSerialNbr.FromCurrent.NoDefault>>>
			.View lotSerialAttributesHeader;

		[PXCopyPasteHiddenView]
		public
			SelectFrom<INItemLotSerialAttribute>
			.Where<INItemLotSerialAttribute.inventoryID.IsEqual<POReceiptLineSplit.inventoryID.FromCurrent.NoDefault>
				.And<INItemLotSerialAttribute.isActive.IsEqual<True>>
				.And<POReceiptLineSplit.lotSerialNbr.FromCurrent.NoDefault.IsNotNull>>
			.OrderBy<INItemLotSerialAttribute.sortOrder.Asc>
			.View lotSerialAttributes;

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXStringAttribute), nameof(PXStringAttribute.IsKey), true)]
		[PXDBCalced(typeof(CurrentValue<POReceiptLineSplit.lotSerialNbr>), typeof(string))]
		protected virtual void _(Events.CacheAttached<INItemLotSerialAttribute.lotSerialNbr> e) { }

		#endregion

		#region Overrides

		public override PXSelectBase<POReceiptItemLotSerialAttributesHeader> GetAttributesHeaderView()
			=> lotSerialAttributesHeader;

		protected override POReceiptItemLotSerialAttributesHeader GetAttributesHeader(int? inventoryID, string lotSerialNbr, bool insert)
		{
			var doc = Base.CurrentDocument.Current;

			var split = new POReceiptLineSplit()
			{
				ReceiptType = doc?.ReceiptType,
				ReceiptNbr = doc?.ReceiptNbr,
				InventoryID = inventoryID,
				LotSerialNbr = lotSerialNbr
			};

			var attributeHeaderKeys = FillAttributesHeaderKeys(split);

			var cachedHeader = lotSerialAttributesHeader.Locate(attributeHeaderKeys);
			if (cachedHeader != null &&
				lotSerialAttributesHeader.Cache.GetStatus(cachedHeader)
					.IsNotIn(PXEntryStatus.InsertedDeleted, PXEntryStatus.Deleted))
			{
				return cachedHeader;
			}

			var header = (POReceiptItemLotSerialAttributesHeader)
				lotSerialAttributesHeader.View.SelectSingleBound(new object[] { split });

			if (header == null && insert)
				header = lotSerialAttributesHeader.Insert(attributeHeaderKeys);

			return header;
		}

		protected override POReceiptItemLotSerialAttributesHeader FillAttributesHeaderKeys(POReceiptLineSplit split)
		{
			var attributesHeader = base.FillAttributesHeaderKeys(split);

			attributesHeader.ReceiptType = split.ReceiptType;
			attributesHeader.ReceiptNbr = split.ReceiptNbr;

			return attributesHeader;
		}

		protected override IEnumerable<POReceiptLineSplit> GetAllCurrentDocumentSplits()
		{
			return SelectFrom<POReceiptLineSplit>
				.Where<POReceiptLineSplit.FK.Receipt.SameAsCurrent
					.And<POReceiptLineSplit.lotSerialNbr.IsNotNull>
					.And<POReceiptLineSplit.lotSerialNbr.IsNotEqual<EmptyString>>>
				.View.Select(Base)
				.RowCast<POReceiptLineSplit>();
		}

		protected override IEnumerable<POReceiptItemLotSerialAttributesHeader> GetAllCurrentDocumentLotSerialAttributesHeaders()
		{
			return SelectFrom<POReceiptItemLotSerialAttributesHeader>
				.Where<POReceiptItemLotSerialAttributesHeader.FK.POReceipt.SameAsCurrent>
				.View.Select(Base)
				.RowCast<POReceiptItemLotSerialAttributesHeader>();
		}

		protected override IEnumerable<POReceiptLineSplit> GetCurrentDocumentLineOrderedSplits()
		{
			return Base.splits.Select().RowCast<POReceiptLineSplit>().OrderBy(x => x.SplitLineNbr);
		}

		/// Overrides <seealso cref="POReceiptEntry.PopulateINReceiptAttributes(PXGraph, POReceipt, INRegister)"/>
		[PXOverride]
		public void PopulateINReceiptAttributes(PXGraph docgraph, POReceipt aDoc, INRegister copy,
			Action<PXGraph, POReceipt, INRegister> base_PopulateINReceiptAttributes)
		{
			base_PopulateINReceiptAttributes(docgraph, aDoc, copy);

			var processed = new HashSet<(int? inventoryID, string lotSerialNbr)>();

			var poAttributesHeaders =
				SelectFrom<POReceiptLineSplit>
				.LeftJoin<POReceiptItemLotSerialAttributesHeader>
					.On<POReceiptLineSplit.FK.ReceiptItemLotSerialAttributesHeader>
				.Where<POReceiptLineSplit.FK.Receipt.SameAsCurrent
					.And<POReceiptLineSplit.lotSerialNbr.IsNotNull>
					.And<POReceiptLineSplit.lotSerialNbr.IsNotEqual<StringEmpty>>>
				.View.ReadOnly.SelectMultiBound(Base, new object[] { aDoc });

			var inLotSerialAttributeExt = docgraph.FindImplementation<ICopyLotSerialAttributesExt<INRegisterItemLotSerialAttributesHeader>>();
			if (inLotSerialAttributeExt == null)
				throw new PXInvalidOperationException();

			foreach (PXResult<POReceiptLineSplit, POReceiptItemLotSerialAttributesHeader> poAttributesHeaderSet in poAttributesHeaders)
			{
				POReceiptLineSplit split = poAttributesHeaderSet;

				if (!processed.Add((split.InventoryID, split.LotSerialNbr?.ToUpper())))
					continue;

				POReceiptItemLotSerialAttributesHeader poAttributesHeader = poAttributesHeaderSet;

				if (poAttributesHeader.InventoryID != null)
				{
					var inAttributesHeader = new INRegisterItemLotSerialAttributesHeader
					{
						DocType = copy.DocType,
						RefNbr = copy.RefNbr,
						InventoryID = poAttributesHeader.InventoryID,
						LotSerialNbr = poAttributesHeader.LotSerialNbr,
					};
					var headerCache = inLotSerialAttributeExt.GetAttributesHeaderView();
					var locatedAttributesHeader = headerCache.Locate(inAttributesHeader);
					inAttributesHeader = locatedAttributesHeader == null || headerCache.Cache.GetStatus(locatedAttributesHeader).IsIn(PXEntryStatus.Deleted, PXEntryStatus.InsertedDeleted)
						? headerCache.Insert(inAttributesHeader)
						: locatedAttributesHeader;

					inAttributesHeader.MfgLotSerialNbr = poAttributesHeader.MfgLotSerialNbr;
					inAttributesHeader = headerCache.Update(inAttributesHeader);

					inLotSerialAttributeExt.CopyAttributes(poAttributesHeader, inAttributesHeader, Base.Caches<POReceiptItemLotSerialAttributesHeader>());
				}
				else
				{
					var requiredAttribute = GetRequiredAttributes(split.InventoryID)?.FirstOrDefault();
					if (requiredAttribute != null)
					{
						var item = InventoryItem.PK.Find(Base, split.InventoryID);

						throw new PXException(IN.Messages.LotSerialAttributesAreRequiredForReceipt, split.LotSerialNbr, item?.InventoryCD?.Trim());
					}
				}
			}
		}

		protected override bool IsAttributeReadonlyForDocument(POReceipt document)
		{
			return document?.Released == true || document?.ReceiptType == POReceiptType.TransferReceipt || document?.ReceiptType == POReceiptType.POReturn;
		}

		public override TAttributesHeader SetValue<TAttributesHeader>(
			TAttributesHeader attributesHeader, string attributeID, object value, PXCache<TAttributesHeader> attributesHeaderCache = null)
		{
			if (!Correction.IsActive())
				return base.SetValue(attributesHeader, attributeID, value, attributesHeaderCache);

			object previousValue = base.GetValue(attributesHeader, attributeID);
			var updated = base.SetValue(attributesHeader, attributeID, value, attributesHeaderCache);

			if (previousValue != value)
			{
				CorrectAffectedLines(attributesHeader.InventoryID, attributesHeader.LotSerialNbr);
			}
			return updated;
		}

		protected virtual IEnumerable<POReceiptLineSplit> GetAllCurrentDocumentSplits(int? inventoryID, string lotSerialNbr)
		{
			return SelectFrom<POReceiptLineSplit>
				.Where<POReceiptLineSplit.FK.Receipt.SameAsCurrent
					.And<POReceiptLineSplit.inventoryID.IsEqual<PX.Data.BQL.@P.AsInt>>
					.And<POReceiptLineSplit.lotSerialNbr.IsEqual<PX.Data.BQL.@P.AsString>>>
				.View.Select(Base, inventoryID, lotSerialNbr)
				.RowCast<POReceiptLineSplit>();
		}

		protected void _(Events.RowUpdated<POReceiptItemLotSerialAttributesHeader> e)
		{
			if (!e.Cache.ObjectsEqual<POReceiptItemLotSerialAttributesHeader.mfgLotSerialNbr>(e.Row, e.OldRow))
			{
				CorrectAffectedLines(e.Row.InventoryID, e.Row.LotSerialNbr);
			}
		}

		private void CorrectAffectedLines(int? inventoryID, string lotSerNbr)
		{
			if (!Correction.IsActive())
				return;

			var affectedSplits = GetAllCurrentDocumentSplits(inventoryID, lotSerNbr);
			var correctionExt = Base.GetExtension<Correction>();
			foreach (var split in affectedSplits)
			{
				correctionExt.SetLineCorrectedFromSplit(split);
			}
		}

		#endregion
	}
}
