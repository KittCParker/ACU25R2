using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using PX.Api;
using PX.Api.ContractBased;
using PX.Api.ContractBased.Models;
using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.SO;

namespace PX.Commerce.Objects
{
	[PXVersion("20.200.001", "eCommerce")]
	[PXVersion("22.200.001", "eCommerce")]
	[PXVersion("23.200.001", "eCommerce")]
	[PXVersion("24.200.001", "eCommerce")]
	public class CommerceEndpointImpl20
	{
		[FieldsProcessed(new[] {
			"Freight"
		})]
		protected virtual void Totals_Insert(PXGraph graph, EntityImpl entity, EntityImpl targetEntity)
		{
			Totals_Handler(graph, targetEntity);
		}
		[FieldsProcessed(new[] {
			"Freight"
		})]
		protected virtual void Totals_Update(PXGraph graph, EntityImpl entity, EntityImpl targetEntity)
		{
			Totals_Handler(graph, targetEntity);
		}
		protected virtual void Totals_Handler(PXGraph graph, EntityImpl targetEntity)
		{
			SOOrderEntry sograph = graph as SOOrderEntry;

			decimal? freight = null;
			EntityValueField freightField = targetEntity.Fields.SingleOrDefault(f => f.Name == "Freight") as EntityValueField;
			if (freightField?.Value != null)
				freight = decimal.Parse(freightField.Value, CultureInfo.InvariantCulture);
			if (freight != null && sograph.Document.Current != null)
			{
				SOOrder order = sograph.Document.Current;
				ShipTerms shipTerms = order.ShipTermsID != null ? PXSelectorAttribute.Select<SOOrder.shipTermsID>(sograph.Document.Cache, order) as ShipTerms : null;

				bool saveToFreight = order.OverrideFreightAmount == true || shipTerms == null || shipTerms.FreightAmountSource == FreightAmountSourceAttribute.OrderBased;
				if (saveToFreight)
				{
					if (order.OverrideFreightAmount != true)
						order.OverrideFreightAmount = true;
					order.CuryFreightAmt = freight;
				}
				else
					order.CuryPremiumFreightAmt = freight;

				order = sograph.Document.Update(order);
			}
		}

		[FieldsProcessed(new[] {
			"AttributeID",
			"AttributeDescription",
			"RefNoteID",
			"Value",
			"ValueDescription"
		})]
		protected new void AttributeValue_Insert(PXGraph graph, EntityImpl entity, EntityImpl targetEntity)
		{
			var attributeID = targetEntity.Fields.OfType<EntityValueField>().FirstOrDefault(f => f.Name == "AttributeID")?.Value;
			if (attributeID == null)
			{
				return;
			}
			ProcessAttribute(graph, targetEntity, attributeID);
		}

		[FieldsProcessed(new[] {
			"AttributeID",
			"AttributeDescription",
			"RefNoteID",
			"Value",
			"ValueDescription"
		})]
		protected void AttributeValue_Update(PXGraph graph, EntityImpl entity, EntityImpl targetEntity)
		{
			var attributeID = targetEntity.Fields.OfType<EntityValueField>().FirstOrDefault(f => f.Name == "AttributeID")?.Value;
			if (attributeID == null)
			{
				return;
			}
			ProcessAttribute(graph, targetEntity, attributeID);
		}

		private void ProcessAttribute(PXGraph graph, EntityImpl targetEntity, string attributeID)
		{
			var value = targetEntity.Fields.OfType<EntityValueField>().FirstOrDefault(f => f.Name == "Value");
			var isActive = targetEntity.Fields.OfType<EntityValueField>().FirstOrDefault(f => f.Name == "IsActive");
			if (value == null && isActive == null)
				return;

			var view = graph.Views[PX.Objects.CS.Messages.CSAnswers];
			var cache = view.Cache;

			var rows = view.SelectMulti().OrderBy(row =>
			{
				var orderState = cache.GetStateExt<CSAnswers.order>(row) as PXFieldState;
				return orderState.Value;
			}).ToArray();

			OrderedDictionary updatedAttributes = new();

			foreach (CSAnswers row in rows)
			{
				var attributeDescr = (cache.GetStateExt<CSAnswers.attributeID>(row) as PXFieldState)?.Value?.ToString();
				if (attributeID.OrdinalEquals(row.AttributeID) || attributeID.OrdinalEquals(attributeDescr))
				{
					bool skipAttribute = false;

					if (value != null)
					{
						if (cache.GetStateExt<CSAnswers.value>(row) is PXStringState state)
						{
							if (state.Enabled is false)
							{
								skipAttribute = true;
							}
							else
							{
								if (state.ValueLabelDic != null)
								{
									foreach (var rec in state.ValueLabelDic)
									{
										if (rec.Value == value.Value)
										{
											value.Value = rec.Key;
											break;
										}
									}
								}
							}
						}
						cache.SetValueExt<CSAnswers.value>(row, value.Value);
						cache.Update(row);
						updatedAttributes.Add(row.AttributeID, value.Value);
					}

					if (isActive != null)
					{
						cache.SetValueExt<CSAnswers.isActive>(row, isActive.Value);
						cache.Update(row);
					}

					if (skipAttribute)
						continue;

					break;
				}
			}
			graph.ExecuteUpdate(PX.Objects.CS.Messages.CSAnswers, updatedAttributes, updatedAttributes);
		}
	}
}
