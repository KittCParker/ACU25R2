#nullable enable

using PX.Commerce.Core;
using PX.Commerce.Objects;
using PX.Commerce.Objects.Model.ProductAvailabilityServices;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.SM;
using System.Collections.Generic;

namespace PX.Commerce.BigCommerce;

internal class BCImageDataProvider : BaseImageDataProvider<BCImageProcessor>
{
	public static bool IsActive()
	{
		return PXAccess.FeatureInstalled<FeaturesSet.bigCommerceIntegration>();
	}

	public override FetchCommand PrepareCommand(List<BCSyncStatus> ids, BCImageProcessor processorGraph)
	{
		BqlCommand baseQuery = new SelectFrom<InventoryItem>.
			InnerJoin<NoteDoc>.On<InventoryItem.noteID.IsEqual<NoteDoc.noteID>>
			.InnerJoin<UploadFile>.On<NoteDoc.fileID.IsEqual<UploadFile.fileID>>
			.InnerJoin<UploadFileRevision>.On<UploadFile.fileID.IsEqual<UploadFileRevision.fileID>
										.And<UploadFile.lastRevisionID.IsEqual<UploadFileRevision.fileRevisionID>>>
			 .LeftJoin<BCSyncStatus>.On<BCSyncStatus.connectorType.IsEqual<@P.AsString.Fixed.ASCII>
										.And<BCSyncStatus.bindingID.IsEqual<@P.AsInt>>
										.And<BCSyncStatus.entityType.IsEqual<@P.AsString.Fixed.ASCII>>
										.And<BCSyncStatus.localID.IsEqual<InventoryItem.noteID>>>
			.LeftJoin<BCSyncStatusForInventoryItem>.On<BCSyncStatusForInventoryItem.connectorType.IsEqual<@P.AsString.Fixed.ASCII>
													   .And<BCSyncStatusForInventoryItem.bindingID.IsEqual<@P.AsInt>
													   .And<BCSyncStatusForInventoryItem.entityType.IsInSequence<InventoryItemsEntityTypeSequence>>
													   .And<BCSyncStatusForInventoryItem.localID.IsEqual<InventoryItem.noteID>>
													   .And<InventoryItem.templateItemID.IsNull>>>
			.LeftJoin<BCSyncDetailForVariantInventoryItem>.On<Brackets<BCSyncDetailForVariantInventoryItem.entityType.IsEqual<@P.AsString.Fixed.ASCII>
															.And<InventoryItem.noteID.IsEqual<BCSyncDetailForVariantInventoryItem.localID>>
															.And<InventoryItem.templateItemID.IsNotNull>>>
			.LeftJoin<BCSyncStatusForVariantInventoryItem>.On<BCSyncStatusForVariantInventoryItem.connectorType.IsEqual<@P.AsString.Fixed.ASCII>
													  .And<BCSyncStatusForVariantInventoryItem.bindingID.IsEqual<@P.AsInt>
													  .And<BCSyncStatusForVariantInventoryItem.entityType.IsInSequence<InventoryItemsEntityTypeSequence>>
													  .And<BCSyncStatusForVariantInventoryItem.syncID.IsEqual<BCSyncDetailForVariantInventoryItem.syncID>>>>
			.Where<InventoryItem.exportToExternal.IsEqual<True>
			 .And<Brackets<Brackets<BCSyncStatusForInventoryItem.syncID.IsNotNull
									.And<BCSyncStatusForInventoryItem.status.IsEqual<@P.AsString.Fixed.ASCII>>>>
						.Or<Brackets<BCSyncStatusForVariantInventoryItem.syncID.IsNotNull
									.And<BCSyncStatusForVariantInventoryItem.status.IsEqual<P.AsString.Fixed.ASCII>>>>>>();

		var prepareMode = processorGraph.Operation.PrepareMode;
		var connectorType = processorGraph.Operation.ConnectorType;
		var bindingId = processorGraph.Operation.Binding;
		List<object> parameters = new() {

			connectorType,bindingId, BCEntitiesAttribute.ProductImage,
			connectorType, bindingId,
			BCEntitiesAttribute.Variant,
			connectorType, bindingId,
			BCSyncStatusAttribute.Synchronized,
			BCSyncStatusAttribute.Synchronized
		};

		return AddFilterConditions(ids, processorGraph, baseQuery, parameters);
	}

}
