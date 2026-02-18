#nullable enable
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Data;

namespace PX.Commerce.Amazon;

/// <summary>
/// Provides functionality to validate the <see cref="IMappedEntity"/> along with the <see cref="SalesOrder"/>
/// </summary>
public class AmazonMappedSalesOrderValidator : IMappedValidator
{
	///<inheritdoc/>
	public int Priority => 0;

	///<inheritdoc/>
	public void Validate(IProcessor processor, IMappedEntity mappedSalesOrder)
	{
		if (processor is not AmazonFBASalesOrderProcessor
			&& processor is not AmazonFBMSalesOrderProcessor)
			return;

		if (mappedSalesOrder is null)
			return;

		if (mappedSalesOrder.Local is not SalesOrder salesOrder)
			return;

		if (string.IsNullOrWhiteSpace(mappedSalesOrder.ExternID))
			return;

		string? externalReference = salesOrder.ExternalRef?.Value;

		if (string.IsNullOrWhiteSpace(externalReference))
			return;

		bool isExternalReferenceContainExternalId = false;

		if (mappedSalesOrder.ExternID.Length == externalReference!.Length)
		{
			isExternalReferenceContainExternalId = string.Equals(mappedSalesOrder.ExternID, externalReference);
		}
		else if (mappedSalesOrder.ExternID.Length < externalReference!.Length)
		{
			isExternalReferenceContainExternalId = externalReference.StartsWith(mappedSalesOrder.ExternID)
				&& !char.IsDigit(externalReference[mappedSalesOrder.ExternID.Length]);
		}

		if (!isExternalReferenceContainExternalId)
			throw new PXException(AmazonMessages.SalesOrderExternalRefDoesNotMatch);
	}
}
