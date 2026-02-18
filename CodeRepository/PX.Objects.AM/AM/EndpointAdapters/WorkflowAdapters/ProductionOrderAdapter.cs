using System.Linq;
using PX.Api.ContractBased;
using PX.Api;
using PX.Data;
using PX.Api.ContractBased.Models;
using PX.Objects.EndpointAdapters;

namespace PX.Objects.AM.EndpointAdapters.WorkflowAdapters
{
	[PXVersion("24.200.001", "MANUFACTURING")]
	[PXVersion("23.200.001", "MANUFACTURING")]
	[PXVersion("23.100.001", "MANUFACTURING")]
	[PXVersion("21.200.001", "MANUFACTURING")]
	internal class ProductionOrderAdapter
	{
		[FieldsProcessed(new[]
		{
			"OrderType",
			"OrderNbr",
			"Hold"
		})]
		protected virtual void ProductionOrder_Insert(PXGraph graph, EntityImpl entity, EntityImpl targetEntity)
		{
			var productionOrderGraph = (ProdMaint)graph;

			var orderTypeField = targetEntity.Fields.SingleOrDefault(f => f.Name == "OrderType") as EntityValueField;
			var prodOrdIDField = targetEntity.Fields.SingleOrDefault(f => f.Name == "ProductionNbr") as EntityValueField;
			var holdField = targetEntity.Fields.SingleOrDefault(f => f.Name == "Hold") as EntityValueField;

			var prodOrder = (AMProdItem)productionOrderGraph.ProdMaintRecords.Cache.CreateInstance();

			if (orderTypeField != null)
				prodOrder.OrderType = orderTypeField.Value;

			if (prodOrdIDField != null)
				prodOrder.ProdOrdID = prodOrdIDField.Value;

			productionOrderGraph.ProdMaintRecords.Current = productionOrderGraph.ProdMaintRecords.Insert(prodOrder);
			productionOrderGraph.SubscribeToPersistDependingOnBoolField(holdField, productionOrderGraph.putOnHold, productionOrderGraph.releaseFromHold);
		}

		[FieldsProcessed(new[]
		{
			"Hold"
		})]
		protected virtual void ProductionOrder_Update(PXGraph graph, EntityImpl entity, EntityImpl targetEntity)
		{
			var productionOrderGraph = (ProdMaint)graph;

			productionOrderGraph.ProdMaintRecords.View.Answer = WebDialogResult.Yes;

			var holdField = targetEntity.Fields.SingleOrDefault(f => f.Name == "Hold") as EntityValueField;

			productionOrderGraph.SubscribeToPersistDependingOnBoolField(holdField, productionOrderGraph.putOnHold, productionOrderGraph.releaseFromHold);
		}
	}
}
