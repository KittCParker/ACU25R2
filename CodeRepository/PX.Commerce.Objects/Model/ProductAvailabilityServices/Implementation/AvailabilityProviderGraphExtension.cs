#nullable enable

using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Objects.Availability;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.IN;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Objects.Model.ProductAvailabilityServices
{
	public abstract class FetchAvailabilityServiceGraphExtension<TGraph> : PXGraphExtension<TGraph>, IFetchAvailabilityService<StorageDetailsResult>
		where TGraph : PXGraph
	{
		public abstract FetchCommand PrepareCommand(DateTime? startDateTime, DateTime? endDateTime);

		public virtual IEnumerable<StorageDetailsResult> Select(DateTime? startDateTime, DateTime? endDateTime)
		{
			FetchCommand fetchCommand = PrepareCommand(startDateTime, endDateTime);
			var totalRows = WebConfig.GetInt(BCConstants.CommerceInquiryPageSize, BCConstants.InquiryPageSize);
			int startRow = 0;

			while (true)
			{
				int resultCount = 0;

				using (new PXFieldScope(fetchCommand.View, typeof(PX.Objects.IN.InventoryItem.noteID), typeof(PX.Objects.IN.InventoryItem.inventoryCD), typeof(PX.Objects.IN.InventoryItem.isTemplate),
					typeof(PX.Objects.IN.InventoryItem.inventoryID), typeof(PX.Objects.IN.InventoryItem.lastModifiedDateTime), typeof(ChildInventoryItem.lastModifiedDateTime),
					typeof(BCSyncStatus.syncID), typeof(INSiteStatusByCostCenter.lastModifiedDateTime), typeof(PX.Objects.IN.InventoryItem.availability)))
				{
					foreach (PXResult row in fetchCommand.View.SelectWindowed(null, fetchCommand.Parameters, null, null, startRow, totalRows))
					{
						resultCount++;

						yield return ParseResult(row);
					}

					startRow += resultCount;
					if (resultCount != totalRows)
						break;
				}
			}
			yield break;
		}

		public virtual StorageDetailsResult ParseResult(PXResult row)
		{
			PX.Objects.IN.InventoryItem item = row.GetItem<PX.Objects.IN.InventoryItem>();
			ChildInventoryItem childItem = row.GetItem<ChildInventoryItem>();
			BCSyncStatus parentStatus = row.GetItem<BCSyncStatus>();
			INSiteStatusByCostCenter siteStatus = row.GetItem<INSiteStatusByCostCenter>();

			StorageDetailsResult result = new StorageDetailsResult();
			result.ParentSyncId = parentStatus.SyncID.ValueField();
			result.InventoryID = item.InventoryID.ValueField();
			result.InventoryCD = item.InventoryCD.Trim().ValueField();
			result.InventoryNoteID = item.NoteID.ValueField();
			result.InventoryLastModifiedDate = childItem?.LastModifiedDateTime != null && childItem?.LastModifiedDateTime > item.LastModifiedDateTime
				? childItem?.LastModifiedDateTime.ValueField()
				: item.LastModifiedDateTime.ValueField();
			result.SiteLastModifiedDate = siteStatus?.LastModifiedDateTime.ValueField();
			result.IsTemplate = item.IsTemplate.ValueField();
			result.Availability = item.Availability?.ValueField();
			result.LastModifiedDateTime = new[] { result.SiteLastModifiedDate?.Value, result.InventoryLastModifiedDate?.Value }.Max().ValueField();

			return result;
		}
	}

	public class StockItemFetchAvailabilityServiceGraphExtension<TGraph> : FetchAvailabilityServiceGraphExtension<TGraph>, IStockItemFetchAvailabilityService<StorageDetailsResult>
		where TGraph : PXGraph, IProcessor
	{
		public override FetchCommand PrepareCommand(DateTime? startDateTime, DateTime? endTime)
		{
			int? bindingID = Base.GetBindingExt<BCBindingExt>().BindingID;

			List<object> parameters = new List<object>();

			List<Type> typeList = new()
			{
				typeof(Select5<,,,,>),
				typeof(BCSyncStatus),
				typeof(InnerJoin<,,>),
				typeof(PX.Objects.IN.InventoryItem),
				typeof(On<PX.Objects.IN.InventoryItem.noteID, Equal<BCSyncStatus.localID>,
									And<BCSyncStatus.entityType, Equal<BCEntitiesAttribute.stockItem>>>),
				typeof(LeftJoin<,>),
				typeof(INSiteStatusByCostCenter),
				typeof(On<PX.Objects.IN.InventoryItem.inventoryID, Equal<INSiteStatusByCostCenter.inventoryID>,
									And<INSiteStatusByCostCenter.costCenterID, Equal<CostCenter.freeStock>>>),
				typeof(Where<BCSyncStatus.connectorType.IsEqual<P.AsString>
								.And<BCSyncStatus.bindingID.IsEqual<P.AsInt>>>),
				typeof(Aggregate<>),
				typeof(GroupBy<PX.Objects.IN.InventoryItem.inventoryID>),
				typeof(OrderBy<PX.Objects.IN.InventoryItem.inventoryID.Asc>)
			};

			Type select = BqlCommand.Compose(typeList.ToArray());
			BqlCommand cmd = BqlCommand.CreateInstance(select);
			PXView view = new PXView(Base, true, cmd);

			parameters.Add(Base.Operation.ConnectorType);
			parameters.Add(bindingID);

			view.WhereAnd(typeof(Where<BCSyncStatus.entityType, Equal<BCEntitiesAttribute.stockItem>>));
			view.WhereAnd(typeof(Where<BCSyncStatus.localID.IsNotNull>));
			view.WhereAnd(typeof(Where<BCSyncStatus.externID.IsNotNull>));
			view.WhereAnd(typeof(Where<BCSyncStatus.deleted.IsNotEqual<True>>));
			view.WhereAnd(typeof(Where<PX.Objects.IN.InventoryItem.stkItem.IsEqual<True>>));
			view.WhereAnd(typeof(Where<PX.Objects.IN.InventoryItem.exportToExternal.IsEqual<True>>));

			if (startDateTime != null)
			{
				view.WhereAnd(BqlCommand.Compose(typeof(Where<,,>), typeof(INSiteStatusByCostCenter.lastModifiedDateTime), typeof(GreaterEqual<Required<INSiteStatusByCostCenter.lastModifiedDateTime>>),
					typeof(Or<,>), typeof(PX.Objects.IN.InventoryItem.lastModifiedDateTime), typeof(GreaterEqual<Required<PX.Objects.IN.InventoryItem.lastModifiedDateTime>>)));
				parameters.Add(startDateTime);
				parameters.Add(startDateTime);
			}

			if (endTime != null)
			{
				view.WhereAnd(BqlCommand.Compose(typeof(Where<,,>), typeof(INSiteStatusByCostCenter.lastModifiedDateTime), typeof(LessEqual<>), typeof(P.AsDateTime),
					typeof(Or<,>), typeof(PX.Objects.IN.InventoryItem.lastModifiedDateTime), typeof(LessEqual<>), typeof(P.AsDateTime)));
				parameters.Add(endTime);
				parameters.Add(endTime);
			}

			if (view == null) throw new NotSupportedException();

			var siteLocations = BCLocationSlot.GetWarehouseLocations(bindingID);
			if (siteLocations != null || siteLocations.Count > 0)
			{
				Type condition = null;
				foreach (var siteId in siteLocations)
				{
					if (condition == null)
						condition = BqlCommand.Compose(typeof(Where<,>), typeof(INSiteStatusByCostCenter.siteID), typeof(IsNull));

					Type siteConditions = BqlCommand.Compose(typeof(Where<,>), typeof(INSiteStatusByCostCenter.siteID), typeof(Equal<>), typeof(P.AsInt));
					parameters.Add(siteId.Key);

					condition = BqlCommand.Compose(typeof(Where2<,>), condition, typeof(Or<>), siteConditions);
				}
				view.WhereAnd(BqlCommand.Compose(typeof(Brackets<>), condition));
			}

			return new FetchCommand(view, parameters);
		}
	}

	public class TemplateItemFetchAvailabilityServiceGraphExtension<TGraph> : FetchAvailabilityServiceGraphExtension<TGraph>, ITemplateItemFetchAvailabilityService<StorageDetailsResult>
		where TGraph : PXGraph, IProcessor
	{
		public override FetchCommand PrepareCommand(DateTime? startDateTime, DateTime? endDateTime)
		{
			int? bindingID = Base.GetBindingExt<BCBindingExt>().BindingID;

			List<object> parameters = new List<object>();

			List<Type> typeList = new()
			{
				typeof(Select5<,,,,>),
				typeof(BCSyncStatus),
				typeof(LeftJoin<,,>),
				typeof(BCSyncDetail),
				typeof(On<BCSyncStatus.syncID, Equal<BCSyncDetail.syncID>, And<BCSyncDetail.entityType, Equal<BCEntitiesAttribute.variant>>>),
				typeof(LeftJoin<,,>),
				typeof(ChildInventoryItem),
				typeof(On<ChildInventoryItem.noteID, Equal<BCSyncDetail.localID>>),
				typeof(LeftJoin<,,>),
				typeof(PX.Objects.IN.InventoryItem),
				typeof(On<PX.Objects.IN.InventoryItem.noteID, Equal<BCSyncStatus.localID>, And<BCSyncStatus.entityType, Equal<BCEntitiesAttribute.productWithVariant>>>),
				typeof(LeftJoin<,>),
				typeof(INSiteStatusByCostCenter),
				typeof(On<ChildInventoryItem.inventoryID, Equal<INSiteStatusByCostCenter.inventoryID>, And<INSiteStatusByCostCenter.costCenterID, Equal<CostCenter.freeStock>>>),
				typeof(Where<BCSyncStatus.connectorType.IsEqual<P.AsString>
								.And<BCSyncStatus.bindingID.IsEqual<P.AsInt>>>),
				typeof(Aggregate<>),
				typeof(GroupBy<PX.Objects.IN.InventoryItem.inventoryID>),
				typeof(OrderBy<PX.Objects.IN.InventoryItem.inventoryID.Asc>)
			};

			parameters.Add(Base.Operation.ConnectorType);
			parameters.Add(bindingID);

			Type select = BqlCommand.Compose(typeList.ToArray());
			BqlCommand cmd = BqlCommand.CreateInstance(select);
			PXView view = new PXView(Base, true, cmd);

			view.WhereAnd(typeof(Where<BCSyncStatus.entityType, Equal<BCEntitiesAttribute.productWithVariant>>));
			view.WhereAnd(typeof(Where<BCSyncStatus.localID.IsNotNull>));
			view.WhereAnd(typeof(Where<BCSyncStatus.externID.IsNotNull>));
			view.WhereAnd(typeof(Where<BCSyncStatus.deleted.IsNotEqual<True>>));
			view.WhereAnd(typeof(Where<PX.Objects.IN.InventoryItem.stkItem.IsEqual<True>>));
			view.WhereAnd(typeof(Where<PX.Objects.IN.InventoryItem.exportToExternal.IsEqual<True>>));

			if (startDateTime != null)
			{
				view.WhereAnd(BqlCommand.Compose(typeof(Where<,,>), typeof(INSiteStatusByCostCenter.lastModifiedDateTime), typeof(GreaterEqual<Required<INSiteStatusByCostCenter.lastModifiedDateTime>>),
					typeof(Or<,,>), typeof(PX.Objects.IN.InventoryItem.lastModifiedDateTime), typeof(GreaterEqual<Required<PX.Objects.IN.InventoryItem.lastModifiedDateTime>>),
					typeof(Or<,>), typeof(ChildInventoryItem.lastModifiedDateTime), typeof(GreaterEqual<Required<ChildInventoryItem.lastModifiedDateTime>>)));
				parameters.Add(startDateTime);
				parameters.Add(startDateTime);
				parameters.Add(startDateTime);
			}

			if (endDateTime != null)
			{
				view.WhereAnd(BqlCommand.Compose(typeof(Where<,,>), typeof(INSiteStatusByCostCenter.lastModifiedDateTime), typeof(LessEqual<Required<INSiteStatusByCostCenter.lastModifiedDateTime>>),
					typeof(Or<,,>), typeof(PX.Objects.IN.InventoryItem.lastModifiedDateTime), typeof(LessEqual<Required<PX.Objects.IN.InventoryItem.lastModifiedDateTime>>),
					typeof(Or<,>), typeof(ChildInventoryItem.lastModifiedDateTime), typeof(LessEqual<Required<ChildInventoryItem.lastModifiedDateTime>>)));
				parameters.Add(endDateTime);
				parameters.Add(endDateTime);
				parameters.Add(endDateTime);
			}

			if (view == null) throw new NotSupportedException();

			var siteLocations = BCLocationSlot.GetWarehouseLocations(bindingID);
			if (siteLocations != null || siteLocations.Count > 0)
			{
				Type condition = null;
				foreach (var siteId in siteLocations)
				{
					if (condition == null)
						condition = BqlCommand.Compose(typeof(Where<,>), typeof(INSiteStatusByCostCenter.siteID), typeof(IsNull));

					Type siteConditions = BqlCommand.Compose(typeof(Where<,>), typeof(INSiteStatusByCostCenter.siteID), typeof(Equal<>), typeof(P.AsInt));
					parameters.Add(siteId.Key);

					condition = BqlCommand.Compose(typeof(Where2<,>), condition, typeof(Or<>), siteConditions);
				}
				view.WhereAnd(BqlCommand.Compose(typeof(Brackets<>), condition));
			}

			return new FetchCommand(view, parameters);
		}
	}
}
