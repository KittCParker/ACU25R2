#nullable enable

using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Objects;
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
	public class AmazonStockItemAvailabilityServiceGraphExtension :
			StockItemFetchAvailabilityServiceGraphExtension<AmazonAvailabilityProcessor>, IStockItemFetchAvailabilityService<StorageDetailsResult>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.amazonIntegration>();

		public override FetchCommand PrepareCommand(DateTime? startDateTime, DateTime? endDateTime)
		{
			string connectorType = Base.Operation.ConnectorType;
			int? bindingID = Base.GetBindingExt<BCBindingExt>().BindingID;

			List<object> parameters = new List<object>();

			List<Type> typesList = new();
			typesList.Add(typeof(Select5<,,,,>));
			typesList.Add(typeof(BCSyncStatus));
			typesList.Add(typeof(InnerJoin<,,>));
			typesList.Add(typeof(PX.Objects.IN.InventoryItem));
			typesList.Add(typeof(On<PX.Objects.IN.InventoryItem.noteID, Equal<BCSyncStatus.localID>, And<BCSyncStatus.entityType, Equal<BCEntitiesAttribute.productLinkingOnly>>>));
			typesList.Add(typeof(LeftJoin<,>));
			typesList.Add(typeof(INSiteStatusByCostCenter));
			typesList.Add(typeof(On<PX.Objects.IN.InventoryItem.inventoryID, Equal<INSiteStatusByCostCenter.inventoryID>, And<INSiteStatusByCostCenter.costCenterID, Equal<CostCenter.freeStock>>>));
			typesList.Add(typeof(Where<BCSyncStatus.connectorType.IsEqual<P.AsString>
								.And<BCSyncStatus.bindingID.IsEqual<P.AsInt>>>));
			typesList.Add(typeof(Aggregate<>));
			typesList.Add(typeof(GroupBy<PX.Objects.IN.InventoryItem.inventoryID>));
			typesList.Add(typeof(OrderBy<PX.Objects.IN.InventoryItem.inventoryID.Asc>));

			parameters.Add(connectorType);
			parameters.Add(bindingID);

			Type select = BqlCommand.Compose(typesList.ToArray());
			BqlCommand cmd = BqlCommand.CreateInstance(select);
			PXView commandBQL = new PXView(Base, true, cmd);

			commandBQL.WhereAnd(typeof(Where<BCSyncStatus.entityType, Equal<BCEntitiesAttribute.productLinkingOnly>>));
			commandBQL.WhereAnd(typeof(Where<BCSyncStatus.localID.IsNotNull>));
			commandBQL.WhereAnd(typeof(Where<BCSyncStatus.externID.IsNotNull>));
			commandBQL.WhereAnd(typeof(Where<BCSyncStatus.deleted.IsNotEqual<True>>));
			commandBQL.WhereAnd(typeof(Where<PX.Objects.IN.InventoryItem.stkItem.IsEqual<True>>));
			commandBQL.WhereAnd(typeof(Where<PX.Objects.IN.InventoryItem.exportToExternal.IsEqual<True>>));

			if (startDateTime != null)
			{
				commandBQL.WhereAnd(BqlCommand.Compose(typeof(Where<,,>), typeof(INSiteStatusByCostCenter.lastModifiedDateTime), typeof(GreaterEqual<>), typeof(P.AsDateTime),
					typeof(Or<,>), typeof(PX.Objects.IN.InventoryItem.lastModifiedDateTime), typeof(GreaterEqual<>), typeof(P.AsDateTime)));
				parameters.Add(startDateTime);
				parameters.Add(startDateTime);
			}

			if (endDateTime != null)
			{
				commandBQL.WhereAnd(BqlCommand.Compose(typeof(Where<,,>), typeof(INSiteStatusByCostCenter.lastModifiedDateTime), typeof(LessEqual<>), typeof(P.AsDateTime),
					typeof(Or<,>), typeof(PX.Objects.IN.InventoryItem.lastModifiedDateTime), typeof(LessEqual<>), typeof(P.AsDateTime)));
				parameters.Add(endDateTime);
				parameters.Add(endDateTime);
			}

			if (commandBQL == null) throw new NotSupportedException();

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
				commandBQL.WhereAnd(BqlCommand.Compose(typeof(Brackets<>), condition));
			}

			return new FetchCommand(commandBQL, parameters);
		}
	}
}
