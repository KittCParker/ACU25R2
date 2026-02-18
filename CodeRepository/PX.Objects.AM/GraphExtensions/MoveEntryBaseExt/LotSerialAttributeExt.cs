using PX.Common;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.BQLConstants;
using PX.Objects.CS;
using PX.Objects.IN.GraphExtensions;
using PX.Objects.IN.Interfaces;
using System.Collections.Generic;
using System.Linq;
using PX.Objects.IN;
using PX.Data.BQL;
using System;

namespace PX.Objects.AM.GraphExtensions
{
	public class LotSerialAttributeExt :
		DocumentLotSerialAttributesGridExt<MoveEntry, AMBatch, AMMTran, AMMTranSplit, AMBatchItemLotSerialAttributesHeader>,
		ICopyLotSerialAttributesExt<AMBatchItemLotSerialAttributesHeader>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.lotSerialAttributes>();

		#region Views

		public
			SelectFrom<AMBatchItemLotSerialAttributesHeader>
			.Where<AMBatchItemLotSerialAttributesHeader.docType.IsEqual<AMMTranSplit.docType.FromCurrent.NoDefault>
				.And<AMBatchItemLotSerialAttributesHeader.batNbr.IsEqual<AMMTranSplit.batNbr.FromCurrent.NoDefault>>
				.And<AMBatchItemLotSerialAttributesHeader.inventoryID.IsEqual<AMMTranSplit.inventoryID.FromCurrent.NoDefault>>
				.And<AMBatchItemLotSerialAttributesHeader.lotSerialNbr.IsEqual<AMMTranSplit.lotSerialNbr.FromCurrent.NoDefault>>>
			.View lotSerialAttributesHeader;

		public
			SelectFrom<INItemLotSerialAttribute>
			.Where<INItemLotSerialAttribute.inventoryID.IsEqual<AMMTranSplit.inventoryID.FromCurrent.NoDefault>
				.And<INItemLotSerialAttribute.isActive.IsEqual<True>>
				.And<AMMTranSplit.lotSerialNbr.FromCurrent.NoDefault.IsNotNull>>
			.OrderBy<INItemLotSerialAttribute.sortOrder.Asc>
			.View lotSerialAttributes;

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXStringAttribute), nameof(PXStringAttribute.IsKey), true)]
		[PXDBCalced(typeof(CurrentValue<AMMTranSplit.lotSerialNbr>), typeof(string))]
		protected virtual void _(Events.CacheAttached<INItemLotSerialAttribute.lotSerialNbr> e) { }

		#endregion

		#region Overrides

		public override PXSelectBase<AMBatchItemLotSerialAttributesHeader> GetAttributesHeaderView()
			=> lotSerialAttributesHeader;

		protected override AMBatchItemLotSerialAttributesHeader GetAttributesHeader(int? inventoryID, string lotSerialNbr, bool insert = false)
		{

			AMBatchItemLotSerialAttributesHeader header = null;
			if (!string.IsNullOrEmpty(lotSerialNbr))
			{
				var doc = Base.batch.Current;

				var split = new AMMTranSplit()
				{
					DocType = doc?.DocType,
					BatNbr = doc?.BatNbr,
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

				header = (AMBatchItemLotSerialAttributesHeader)
				lotSerialAttributesHeader.View.SelectSingleBound(new object[] { split });

				if (header == null && insert)
					header = lotSerialAttributesHeader.Insert(attributeHeaderKeys);

				if (header == null && Base.splits.Cache.IsDirty && inventoryID != null && lotSerialNbr != null)
				{
					AMMTranSplit insertedSplit = Base.splits.Cache.Inserted.Cast<AMMTranSplit>()
					.Where(r => r.InventoryID == inventoryID && r.LotSerialNbr == lotSerialNbr).FirstOrDefault();
					if (insertedSplit != null)
					{
						if (LotSerialGenerated(insertedSplit))
						{
							header = lotSerialAttributesHeader.Insert(attributeHeaderKeys);
							CopyLotSerialAttributeValues(header, insertedSplit);
						}
					}
				}
			}
			return header;
		}

		protected override AMBatchItemLotSerialAttributesHeader FillAttributesHeaderKeys(AMMTranSplit split)
		{
			var attributesHeader = base.FillAttributesHeaderKeys(split);

			attributesHeader.DocType = split.DocType;
			attributesHeader.BatNbr = split.BatNbr;

			return attributesHeader;
		}

		protected override IEnumerable<AMMTranSplit> GetAllCurrentDocumentSplits()
		{
			return SelectFrom<AMMTranSplit>
				.Where<AMMTranSplit.FK.Batch.SameAsCurrent
					.And<AMMTranSplit.lotSerialNbr.IsNotNull>
					.And<AMMTranSplit.lotSerialNbr.IsNotEqual<EmptyString>>>
				.View.Select(Base)
				.RowCast<AMMTranSplit>();
		}

		protected override IEnumerable<AMBatchItemLotSerialAttributesHeader> GetAllCurrentDocumentLotSerialAttributesHeaders()
		{
			return SelectFrom<AMBatchItemLotSerialAttributesHeader>
				.Where<AMBatchItemLotSerialAttributesHeader.FK.AMBatch.SameAsCurrent>
				.View.Select(Base)
				.RowCast<AMBatchItemLotSerialAttributesHeader>();
		}

		protected override IEnumerable<AMMTranSplit> GetCurrentDocumentLineOrderedSplits()
		{
			return Base.splits.Select().RowCast<AMMTranSplit>().OrderBy(x => x.SplitLineNbr);
		}

		protected override bool IsAttributeReadonlyForDocument(AMBatch document) => document?.Released == true;

		protected virtual AMBatchItemLotSerialAttributesHeader CopyLotSerialAttributeValues(AMBatchItemLotSerialAttributesHeader currentAttributesHeader, AMMTranSplit split)
		{
			AMBatchItemLotSerialAttributesHeader savedAMAttributesHeader =
			SelectFrom<AMBatchItemLotSerialAttributesHeader>.
			Where<AMBatchItemLotSerialAttributesHeader.inventoryID.IsEqual<@P.AsInt>.
			And<AMBatchItemLotSerialAttributesHeader.lotSerialNbr.IsEqual<@AMP.AsUnicodeString>>>.
			View.Select(Base,split.InventoryID,split.LotSerialNbr).FirstOrDefault();

			if (savedAMAttributesHeader==null)
				return null;

			foreach (string attributeID in GetActiveAttributeIdentifiers(split.InventoryID))
			{
				object attributeValue = GetValue(savedAMAttributesHeader, attributeID);
				if (attributeValue != null)
				{
					SetValue(currentAttributesHeader, attributeID, attributeValue);
				}
			}
			return currentAttributesHeader;
		}		

		public delegate void CopyPasteGetScriptDelegate(bool isImportSimple, List<Api.Models.Command> script, List<Api.Models.Container> containers);
		/// Overrides <seealso cref="PXGraph.CopyPasteGetScript(bool, List{Api.Models.Command}, List{Api.Models.Container})"/>
		[PXOverride]
		public void CopyPasteGetScript(bool isImportSimple, List<Api.Models.Command> script, List<Api.Models.Container> containers,
			CopyPasteGetScriptDelegate base_CopyPasteGetScript) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			base_CopyPasteGetScript(isImportSimple, script, containers);
			Base.splits.Current = null;
		}

		/// Overrides <seealso cref="PXGraph.Persist()"/>
		[PXOverride]
		public void Persist( // TODO: override PrePersist instead
			Action base_Persist)
		{

			foreach (AMMTranSplit split in Base.splits.Select())
			{
				if (LotSerialGenerated(split))
				{
					AMBatchItemLotSerialAttributesHeader savedAMAttributesHeader =
					SelectFrom<AMBatchItemLotSerialAttributesHeader>.
					Where<AMBatchItemLotSerialAttributesHeader.inventoryID.IsEqual<@P.AsInt>.
					And<AMBatchItemLotSerialAttributesHeader.lotSerialNbr.IsEqual<@AMP.AsUnicodeString>>>.
					View.Select(Base, split.InventoryID, split.LotSerialNbr).FirstOrDefault();

					var attributeHeaderKeys = FillAttributesHeaderKeys(split);
					var cachedHeader = lotSerialAttributesHeader.Locate(attributeHeaderKeys);

					if (cachedHeader == null)
					{
						AMBatchItemLotSerialAttributesHeader header;
						if (savedAMAttributesHeader == null)
						{
							header = lotSerialAttributesHeader.Insert(attributeHeaderKeys);
						}
						else
						{
							header = lotSerialAttributesHeader.Update(attributeHeaderKeys);
						}
						CopyLotSerialAttributeValues(header, split);
					}
				}
			}
			base_Persist();
		}
		#endregion

	}
}
