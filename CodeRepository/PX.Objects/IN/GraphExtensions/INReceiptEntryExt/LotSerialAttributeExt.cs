using PX.Common;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.BQLConstants;
using PX.Objects.CS;
using PX.Objects.IN.DAC;
using PX.Objects.IN.Interfaces;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.IN.GraphExtensions.INReceiptEntryExt
{
	public class LotSerialAttributeExt :
		DocumentLotSerialAttributesGridExt<INReceiptEntry, INRegister, INTran, INTranSplit, INRegisterItemLotSerialAttributesHeader>,
		ICopyLotSerialAttributesExt<INRegisterItemLotSerialAttributesHeader>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.lotSerialAttributes>();

		#region Views

		[PXCopyPasteHiddenView]
		public
			SelectFrom<INRegisterItemLotSerialAttributesHeader>
			.Where<INRegisterItemLotSerialAttributesHeader.docType.IsEqual<INTranSplit.docType.FromCurrent.NoDefault>
				.And<INRegisterItemLotSerialAttributesHeader.refNbr.IsEqual<INTranSplit.refNbr.FromCurrent.NoDefault>>
				.And<INRegisterItemLotSerialAttributesHeader.inventoryID.IsEqual<INTranSplit.inventoryID.FromCurrent.NoDefault>>
				.And<INRegisterItemLotSerialAttributesHeader.lotSerialNbr.IsEqual<INTranSplit.lotSerialNbr.FromCurrent.NoDefault>>>
			.View lotSerialAttributesHeader;

		[PXCopyPasteHiddenView]
		public
			SelectFrom<INItemLotSerialAttribute>
			.Where<INItemLotSerialAttribute.inventoryID.IsEqual<INTranSplit.inventoryID.FromCurrent.NoDefault>
				.And<INItemLotSerialAttribute.isActive.IsEqual<True>>
				.And<INTranSplit.lotSerialNbr.FromCurrent.NoDefault.IsNotNull>>
			.OrderBy<INItemLotSerialAttribute.sortOrder.Asc>
			.View lotSerialAttributes;

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXStringAttribute), nameof(PXStringAttribute.IsKey), true)]
		[PXDBCalced(typeof(CurrentValue<INTranSplit.lotSerialNbr>), typeof(string))]
		protected virtual void _(Events.CacheAttached<INItemLotSerialAttribute.lotSerialNbr> e) { }

		#endregion

		#region Overrides

		public override PXSelectBase<INRegisterItemLotSerialAttributesHeader> GetAttributesHeaderView()
			=> lotSerialAttributesHeader;

		protected override INRegisterItemLotSerialAttributesHeader GetAttributesHeader(int? inventoryID, string lotSerialNbr, bool insert = false)
		{
			var doc = Base.CurrentDocument.Current;

			var split = new INTranSplit()
			{
				DocType = doc?.DocType,
				RefNbr = doc?.RefNbr,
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

			var header = (INRegisterItemLotSerialAttributesHeader)
				lotSerialAttributesHeader.View.SelectSingleBound(new object[] { split });

			if (header == null && insert)
				header = lotSerialAttributesHeader.Insert(attributeHeaderKeys);

			return header;
		}

		protected override INRegisterItemLotSerialAttributesHeader FillAttributesHeaderKeys(INTranSplit split)
		{
			var attributesHeader = base.FillAttributesHeaderKeys(split);

			attributesHeader.DocType = split.DocType;
			attributesHeader.RefNbr = split.RefNbr;

			return attributesHeader;
		}

		protected override IEnumerable<INTranSplit> GetAllCurrentDocumentSplits()
		{
			return SelectFrom<INTranSplit>
				.Where<INTranSplit.FK.Register.SameAsCurrent
					.And<INTranSplit.lotSerialNbr.IsNotNull>
					.And<INTranSplit.lotSerialNbr.IsNotEqual<EmptyString>>>
				.View.Select(Base)
				.RowCast<INTranSplit>();
		}

		protected override IEnumerable<INRegisterItemLotSerialAttributesHeader> GetAllCurrentDocumentLotSerialAttributesHeaders()
		{
			return SelectFrom<INRegisterItemLotSerialAttributesHeader>
				.Where<INRegisterItemLotSerialAttributesHeader.FK.INRegister.SameAsCurrent>
				.View.Select(Base)
				.RowCast<INRegisterItemLotSerialAttributesHeader>();
		}

		protected override IEnumerable<INTranSplit> GetCurrentDocumentLineOrderedSplits()
		{
			return Base.splits.Select().RowCast<INTranSplit>().OrderBy(x => x.SplitLineNbr);
		}

		protected override bool IsAttributeReadonlyForDocument(INRegister document) => document?.Released == true;

		#endregion
	}
}
