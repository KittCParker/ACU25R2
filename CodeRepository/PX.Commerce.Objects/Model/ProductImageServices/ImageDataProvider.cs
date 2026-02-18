#nullable enable

using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Objects.Model.ProductAvailabilityServices;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.Common;
using PX.Objects.IN;
using PX.SM;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace PX.Commerce.Objects;

public abstract class BaseImageDataProvider<TGraph> : IImageDataProvider<TGraph> where TGraph : PXGraph, IProcessor
{
	public abstract FetchCommand PrepareCommand(List<BCSyncStatus> ids, TGraph processorGraph);
	public virtual IEnumerable<ItemImageDetails> SelectByIds(List<BCSyncStatus> ids, TGraph processorGraph)
	{
		var command = PrepareCommand(ids, processorGraph);

		int startRow = 0;
		List<UploadAllowedFileTypes> allowedTypes = GetAllowedFileTypes(processorGraph);
		var totalRows = WebConfig.GetInt(BCConstants.CommerceInquiryPageSize, BCConstants.InquiryPageSize);
		var view = command.View;
		while (true)
		{
			int resultCount = 0;

			using (new PXFieldScope(view, typeof(InventoryItem.noteID), typeof(InventoryItem.inventoryCD), typeof(InventoryItem.templateItemID), typeof(InventoryItem.lastModifiedDateTime), typeof(InventoryItem.imageUrl)
			, typeof(UploadFile.name), typeof(UploadFile.noteID), typeof(UploadFile.fileID),
			  typeof(UploadFileRevision.createdDateTime),
			  typeof(BCSyncStatusForInventoryItem.externID), typeof(BCSyncStatusForInventoryItem.syncID), typeof(BCSyncStatusForInventoryItem.entityType)
			, typeof(BCSyncDetailForVariantInventoryItem.externID),
			  typeof(BCSyncStatusForVariantInventoryItem.externID), typeof(BCSyncStatusForVariantInventoryItem.syncID), typeof(BCSyncStatusForVariantInventoryItem.entityType),
			  typeof(InventoryItem.inventoryID)))
			{
				foreach (PXResult row
						in view.SelectWindowed(null, command.Parameters, null, null, startRow, totalRows))
				{
					resultCount++;
					ItemImageDetails itemImageDetails = ParseResult(allowedTypes, row);
					if (itemImageDetails != null)
						yield return itemImageDetails;
				}
				startRow += resultCount;
				if (resultCount != totalRows)
					break;
			}
		}

		yield break;
	}

	protected List<UploadAllowedFileTypes> GetAllowedFileTypes(PXGraph graph)
	{
		return SelectFrom<UploadAllowedFileTypes>.Where<UploadAllowedFileTypes.isImage.IsEqual<True>
															.And<UploadAllowedFileTypes.forbidden.IsEqual<False>>>.View.Select(graph).RowCast<UploadAllowedFileTypes>().ToList();
	}

	protected ItemImageDetails ParseResult(List<UploadAllowedFileTypes> allowedTypes, PXResult item)
	{
		UploadFileRevision uploadFileRevision = item.GetItem<UploadFileRevision>();
		InventoryItem inventoryItem = item.GetItem<InventoryItem>();
		UploadFile uploadFile = item.GetItem<UploadFile>();
		BCSyncStatusForInventoryItem parent = item.GetItem<BCSyncStatusForInventoryItem>();
		BCSyncDetailForVariantInventoryItem details = item.GetItem<BCSyncDetailForVariantInventoryItem>();
		BCSyncStatusForVariantInventoryItem parentForVariant = item.GetItem<BCSyncStatusForVariantInventoryItem>();

		string fileName = uploadFile.Name;
		string extension = Path.GetExtension(fileName);
		if (!allowedTypes.Any(x => string.Equals(x.FileExt, extension, StringComparison.OrdinalIgnoreCase))) return null;

		ItemImageDetails itemImageDetails = new();
		itemImageDetails.FileName = fileName.ValueField();
		itemImageDetails.FileID = uploadFile.FileID.ValueField();
		itemImageDetails.Extension = extension.ValueField();
		itemImageDetails.FileNoteID = uploadFile.NoteID.ValueField();
		itemImageDetails.InventoryID = inventoryItem.InventoryCD.ValueField();
		itemImageDetails.InventoryNoteID = inventoryItem.NoteID.ValueField();
		itemImageDetails.InventoryLastModifiedDateTime = inventoryItem.LastModifiedDateTime.ValueField();
		itemImageDetails.TemplateItemID = inventoryItem.TemplateItemID.ToString().ValueField();
		itemImageDetails.LastModifiedDateTime = uploadFileRevision.CreatedDateTime.ValueField();
		itemImageDetails.IsDefault = string.Equals(inventoryItem.ImageUrl, uploadFile.Name, StringComparison.OrdinalIgnoreCase).ValueField();
		itemImageDetails.ExternalInventoryID = parent.ExternID ?? parentForVariant.ExternID;
		itemImageDetails.ExternalVarientID = details.ExternID;
		itemImageDetails.SyncID = parent.SyncID ?? parentForVariant.SyncID;
		itemImageDetails.EntityType = parent.EntityType ?? parentForVariant.EntityType;
		return itemImageDetails;
	}

	protected FetchCommand AddFilterConditions(List<BCSyncStatus> ids, TGraph processorGraph, BqlCommand baseQuery, List<object> parameters)
	{
		DateTime? startDateTime = processorGraph.Operation.StartDate;
		DateTime? endDateTime = processorGraph.Operation.EndDate;
		PrepareMode prepareMode = processorGraph.Operation.PrepareMode;
		//if full or IncrementalBydate with statdate then filter by startdate
		if (prepareMode == PrepareMode.None && (ids != null && ids.Any()))
		{
			baseQuery = baseQuery.WhereAnd<Where<UploadFile.noteID.IsIn<@P.AsGuid>>>();
			parameters.Add(ids.Select(x => x.LocalID).ToList());
		}
		else if (prepareMode == PrepareMode.Full || prepareMode == PrepareMode.Reconciliation)
		{
			if (startDateTime.HasValue)
			{
				baseQuery = baseQuery.WhereAnd<Where<InventoryItem.lastModifiedDateTime.IsGreaterEqual<@P.AsDateTime>
																			.Or<UploadFileRevision.createdDateTime.IsGreaterEqual<@P.AsDateTime>>>>();
				parameters.Add(startDateTime);
				parameters.Add(startDateTime);
			}
			if (endDateTime.HasValue)
			{
				baseQuery = baseQuery.WhereAnd<Where<InventoryItem.lastModifiedDateTime.IsLessEqual<@P.AsDateTime>
																			.Or<UploadFileRevision.createdDateTime.IsLessEqual<@P.AsDateTime>>>>();
				parameters.Add(endDateTime);
				parameters.Add(endDateTime);
			}
		}
		else if (prepareMode != PrepareMode.Full)
		{
			//Look only for images that are new since the last sync
			baseQuery = baseQuery.WhereAnd<Where<BCSyncStatus.syncID.IsNull.Or<Brackets<BCSyncStatus.syncID.IsNotNull.And<Brackets<InventoryItem.lastModifiedDateTime.IsGreater<BCSyncStatus.lastOperationTS>
																			.Or<UploadFileRevision.createdDateTime.IsGreater<BCSyncStatus.lastOperationTS>>>>>>>>();
		}

		return new FetchCommand(baseQuery.CreateView(processorGraph), parameters);
	}

	public IEnumerable<ItemImageDetails> Select(TGraph processorGraph)
	{
		return SelectByIds(null, processorGraph);
	}
}
