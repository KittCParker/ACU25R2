#nullable enable

using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Objects;
using PX.Commerce.Objects.Model;
using PX.Commerce.Objects.Model.ProductAvailabilityServices;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.CS;
using PX.Objects.IN;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon.Processors.ProductAvailability.GraphExtensions
{
	public class AmazonDetailedAvailabilityServiceGraphExtension : DetailedAvailabilityProviderGraphExtension<AmazonAvailabilityProcessor>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.amazonIntegration>();

		public override FetchCommand PrepareCommand(IEnumerable<Guid?> LocalIDs)
		{
			List<object> parameters = new();
			int? bindingID = Base.GetBindingExt<BCBindingExt>().BindingID;

			List<Type> typesList = new List<Type> {
				typeof(Select5<,,,,>),
				typeof(BCSyncStatus),
				typeof(LeftJoin<,,>), typeof(BCSyncDetail),
				typeof(On<BCSyncStatus.syncID, Equal<BCSyncDetail.syncID>,
						And<BCSyncDetail.entityType, Equal<BCEntitiesAttribute.variant>>>),
				typeof(InnerJoin<,,>), typeof(Objects.Availability.ChildInventoryItem),
				typeof(On<Objects.Availability.ChildInventoryItem.noteID, Equal<BCSyncDetail.localID>,
						Or<Objects.Availability.ChildInventoryItem.noteID, Equal<BCSyncStatus.localID>>>),
				typeof(LeftJoin<,,>), typeof(PX.Objects.IN.InventoryItem),
				typeof(On<PX.Objects.IN.InventoryItem.noteID, Equal<BCSyncStatus.localID>>),
				typeof(LeftJoin<,,>), typeof(PX.Objects.IN.INSite),
				typeof(On<PX.Objects.IN.INSite.active, Equal<True>>),
				typeof(LeftJoin<,,>), typeof(Objects.Availability.InventoryItemINUnit),
				typeof(On<Objects.Availability.InventoryItemINUnit.inventoryID, Equal<PX.Objects.IN.InventoryItem.inventoryID>,
						And<Objects.Availability.InventoryItemINUnit.fromUnit, Equal<PX.Objects.IN.InventoryItem.salesUnit>,
						And<Objects.Availability.InventoryItemINUnit.toUnit, Equal<PX.Objects.IN.InventoryItem.baseUnit>>>>),
				typeof(LeftJoin<,,>), typeof(Objects.Availability.ItemClassINUnit),
				typeof(On<Objects.Availability.ItemClassINUnit.itemClassID, Equal<PX.Objects.IN.InventoryItem.itemClassID>,
						And<Objects.Availability.ItemClassINUnit.fromUnit, Equal<PX.Objects.IN.InventoryItem.salesUnit>,
						And<Objects.Availability.ItemClassINUnit.toUnit, Equal<PX.Objects.IN.InventoryItem.baseUnit>>>>),
				typeof(LeftJoin<,,>), typeof(Objects.Availability.GlobalINUnit),
				typeof(On<Objects.Availability.GlobalINUnit.unitType, Equal<Objects.Availability.GlobalINUnit.globalUnitType>,
						And<Objects.Availability.GlobalINUnit.fromUnit, Equal<PX.Objects.IN.InventoryItem.salesUnit>,
						And<Objects.Availability.GlobalINUnit.toUnit, Equal<PX.Objects.IN.InventoryItem.baseUnit>>>>),
			};

			Type groupBy = typeof(Aggregate<GroupBy<Objects.Availability.ChildInventoryItem.inventoryID, GroupBy<INSiteStatusByCostCenter.siteID>>>);
			if (BCLocationSlot.GetExportBCLocations(bindingID).Any(x => x.LocationID != null))
			{
				groupBy = typeof(Aggregate<GroupBy<Objects.Availability.ChildInventoryItem.inventoryID, GroupBy<INSiteStatusByCostCenter.siteID, GroupBy<INLocationStatusByCostCenter.locationID>>>>);
				typesList.Add(typeof(LeftJoin<,,>));
				typesList.Add(typeof(INSiteStatusByCostCenter));
				typesList.Add(typeof(On<INSiteStatusByCostCenter.inventoryID, Equal<Objects.Availability.ChildInventoryItem.inventoryID>,
					And<PX.Objects.IN.INSite.siteID, Equal<INSiteStatusByCostCenter.siteID>,
					And<INSiteStatusByCostCenter.costCenterID, Equal<CostCenter.freeStock>>>>));
				typesList.Add(typeof(LeftJoin<INLocationStatusByCostCenter,
					On<INSiteStatusByCostCenter.inventoryID.IsEqual<INLocationStatusByCostCenter.inventoryID>
						.And<INSiteStatusByCostCenter.siteID.IsEqual<INLocationStatusByCostCenter.siteID>
						.And<INLocationStatusByCostCenter.costCenterID.IsEqual<CostCenter.freeStock>>>>>));
			}
			else
			{
				typesList.Add(typeof(LeftJoin<,>));
				typesList.Add(typeof(INSiteStatusByCostCenter));
				typesList.Add(typeof(On<INSiteStatusByCostCenter.inventoryID, Equal<Objects.Availability.ChildInventoryItem.inventoryID>,
					And<PX.Objects.IN.INSite.siteID, Equal<INSiteStatusByCostCenter.siteID>,
					And<INSiteStatusByCostCenter.costCenterID, Equal<CostCenter.freeStock>>>>));
			}

			Type where = typeof(Where<Objects.Availability.ChildInventoryItem.stkItem.IsEqual<True>
					.And<Objects.Availability.ChildInventoryItem.exportToExternal.IsEqual<True>>
					.And<BCSyncStatus.connectorType.IsEqual<P.AsString>>
					.And<BCSyncStatus.bindingID.IsEqual<P.AsInt>>
					.And<Brackets<BCSyncStatus.entityType.IsEqual<BCEntitiesAttribute.productLinkingOnly>
						.Or<BCSyncStatus.entityType.IsEqual<BCEntitiesAttribute.productWithVariant>>>>
					.And<BCSyncStatus.localID.IsNotNull>
					.And<BCSyncStatus.externID.IsNotNull>
					.And<BCSyncStatus.deleted.IsNotEqual<True>>>);

			typesList.Add(where);
			typesList.Add(groupBy);
			typesList.Add(typeof(OrderBy<Asc<BCSyncStatus.syncID, Asc<Objects.Availability.ChildInventoryItem.inventoryID>>>));

			Type select = BqlCommand.Compose(typesList.ToArray());
			BqlCommand cmd = BqlCommand.CreateInstance(select);
			PXView view = new PXView(Base, true, cmd);

			parameters.Add(Base.Operation.ConnectorType);
			parameters.Add(bindingID);

			Type siteConditions = null;
			foreach (var key in BCLocationSlot.GetWarehouseLocations(bindingID).Keys)
			{
				siteConditions = siteConditions == null ? BqlCommand.Compose(typeof(Where<,>), typeof(PX.Objects.IN.INSite.siteID), typeof(Equal<>), typeof(P.AsInt)) :
					BqlCommand.Compose(typeof(Where2<,>), siteConditions, typeof(Or<,>), typeof(PX.Objects.IN.INSite.siteID), typeof(Equal<>), typeof(P.AsInt));
				parameters.Add(key);
			}
			if (siteConditions != null)
				view.WhereAnd(siteConditions);

			Type condition = null;
			foreach (var localID in LocalIDs)
			{
				if (localID == null) continue;
				if (condition == null)
					condition = BqlCommand.Compose(typeof(Where<,,>), typeof(PX.Objects.IN.InventoryItem.noteID), typeof(Equal<>), typeof(P.AsGuid),
						typeof(Or<,>), typeof(Objects.Availability.ChildInventoryItem.noteID), typeof(Equal<>), typeof(P.AsGuid));
				else
					condition = BqlCommand.Compose(typeof(Where2<,>), condition, typeof(Or<,,>), typeof(PX.Objects.IN.InventoryItem.noteID), typeof(Equal<>), typeof(P.AsGuid),
						typeof(Or<,>), typeof(Objects.Availability.ChildInventoryItem.noteID), typeof(Equal<>), typeof(P.AsGuid));
				parameters.Add(localID);
				parameters.Add(localID);
			}

			if (condition != null)
				view.WhereAnd(condition);

			return new FetchCommand(view, parameters);

		}

		public override IEnumerable<StorageDetailsResult> GetGroupedByResult(IEnumerable<Guid?> localIDs, WarehouseMappingInfo warehouseMappingInfo)
		{
			var rawResponse = base.Select(localIDs);

			foreach (var detailsGroup in rawResponse.GroupBy(r => new { InventoryID = r.InventoryCD?.Value, /*SiteID = r.SiteID?.Value*/ }))
			{
				if (detailsGroup.First().Availability?.Value == BCItemAvailabilities.DoNotUpdate)
					continue;
				StorageDetailsResult storageDetail = detailsGroup.First();
				storageDetail.SiteLastModifiedDate = detailsGroup.Where(d => d.SiteLastModifiedDate?.Value != null).Select(d => d.SiteLastModifiedDate.Value).Max().ValueField();
				storageDetail.LocationLastModifiedDate = detailsGroup.Where(d => d.LocationLastModifiedDate?.Value != null).Select(d => d.LocationLastModifiedDate.Value).Max().ValueField();
				storageDetail.SiteOnHand = detailsGroup.Sum(k => k.SiteOnHand?.Value ?? 0m).ValueField();
				storageDetail.SiteAvailable = detailsGroup.Sum(k => k.SiteAvailable?.Value ?? 0m).ValueField();
				storageDetail.SiteAvailableforIssue = detailsGroup.Sum(k => k.SiteAvailableforIssue?.Value ?? 0m).ValueField();
				storageDetail.SiteAvailableforShipping = detailsGroup.Sum(k => k.SiteAvailableforShipping?.Value ?? 0m).ValueField();
				if (Base.GetBindingExt<BCBindingExt>().WarehouseMode == BCWarehouseModeAttribute.SpecificWarehouse && warehouseMappingInfo.LocationMappings.Any() == false)//if warehouse is specific but nothing is configured in table
				{
					storageDetail.LocationOnHand = storageDetail.LocationAvailable = storageDetail.LocationAvailableforIssue = storageDetail.LocationAvailableforShipping = 0m.ValueField();
				}
				else
				{
					if (detailsGroup.Any(i => i.SiteID?.Value != null))
					{
						storageDetail.LocationOnHand = warehouseMappingInfo.AnyLocation ? detailsGroup.Where
							(k => warehouseMappingInfo.Warehouses.Count <= 0
							|| (warehouseMappingInfo.SiteLocationIDs.ContainsKey(k.SiteID?.Value ?? 0)
								&& (warehouseMappingInfo.SiteLocationIDs[k.SiteID?.Value ?? 0].Count == 0
								|| (k.LocationID?.Value != null
									&& warehouseMappingInfo.SiteLocationIDs[k.SiteID?.Value ?? 0].ContainsKey(k.LocationID.Value.Value)))))
							.Sum(k => k.LocationOnHand?.Value ?? 0m).ValueField() : null;
						storageDetail.LocationAvailable = warehouseMappingInfo.AnyLocation ? detailsGroup.Where(
							k => warehouseMappingInfo.Warehouses.Count <= 0
							|| (warehouseMappingInfo.SiteLocationIDs.ContainsKey(k.SiteID?.Value ?? 0)
								&& (warehouseMappingInfo.SiteLocationIDs[k.SiteID?.Value ?? 0].Count == 0
								|| (k.LocationID?.Value != null
									&& warehouseMappingInfo.SiteLocationIDs[k.SiteID?.Value ?? 0].ContainsKey(k.LocationID.Value.Value)))))
							.Sum(k => k.LocationAvailable?.Value ?? 0m).ValueField() : null;
						storageDetail.LocationAvailableforIssue = warehouseMappingInfo.AnyLocation ? detailsGroup.Where(
							k => warehouseMappingInfo.Warehouses.Count <= 0
							|| (warehouseMappingInfo.SiteLocationIDs.ContainsKey(k.SiteID?.Value ?? 0)
								&& (warehouseMappingInfo.SiteLocationIDs[k.SiteID?.Value ?? 0].Count == 0
								|| (k.LocationID?.Value != null
								&& warehouseMappingInfo.SiteLocationIDs[k.SiteID?.Value ?? 0].ContainsKey(k.LocationID.Value.Value)))))
							.Sum(k => k.LocationAvailableforIssue?.Value ?? 0m).ValueField() : null;
						storageDetail.LocationAvailableforShipping = warehouseMappingInfo.AnyLocation ? detailsGroup.Where(
							k => warehouseMappingInfo.Warehouses.Count <= 0
							|| (warehouseMappingInfo.SiteLocationIDs.ContainsKey(k.SiteID?.Value ?? 0)
								&& (warehouseMappingInfo.SiteLocationIDs[k.SiteID?.Value ?? 0].Count == 0
								|| (k.LocationID?.Value != null
								&& warehouseMappingInfo.SiteLocationIDs[k.SiteID?.Value ?? 0].ContainsKey(k.LocationID.Value.Value)))))
							.Sum(k => k.LocationAvailableforShipping?.Value ?? 0m).ValueField() : null;
					}
					else
						storageDetail.LocationOnHand = storageDetail.LocationAvailable = storageDetail.LocationAvailableforIssue = storageDetail.LocationAvailableforShipping = null;
				}

				storageDetail.LastModifiedDateTime =
					new[] { storageDetail.LocationLastModifiedDate?.Value, storageDetail.SiteLastModifiedDate?.Value, storageDetail.InventoryLastModifiedDate?.Value }
					.Where(d => d != null)
					.Max(d => d.Value)
					.ValueField();

				yield return storageDetail;
			}

			yield break;
		}
	}
}
