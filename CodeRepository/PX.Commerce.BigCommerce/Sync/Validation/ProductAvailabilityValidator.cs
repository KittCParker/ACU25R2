#nullable enable

using System.Linq;
using PX.Commerce.BigCommerce.API.REST;
using PX.Commerce.BigCommerce.Processors.ProductAvailability;
using PX.Commerce.Core;
using PX.Data;

namespace PX.Commerce.BigCommerce;

/// <summary>
/// Validator for Product Availability export
/// </summary>
public class ProductAvailabilityValidator : BCBaseValidator, IExternValidator
{
	public int Priority => 0;

	/// <inheritdoc />
	public void Validate(IProcessor processor, IExternEntity extenEntity)
	{
		Validate<BCAvailabilityProcessor, ProductQtyData>(processor, extenEntity, (proc, entity) =>
		{
			if (!BCHelper.ShouldEnableMultiLocationSupport()) return;

			var store = proc.GetBinding();

			var mappedExternalIds = entity.WarehouseLocations.Select(x => x.ExternalLocationID.ToInt()).ToList();

			if (mappedExternalIds is not { Count: > 0 }) return;

			var existingExternalIds = entity.Locations.Select(x => x.Id).OfType<int>().ToHashSet();

			var inactiveLocations = mappedExternalIds
				.Distinct()
				.Join(entity.Locations.Where(x => x.Enabled == false), id => id, x => x.Id!.Value, (_, location) => location)
				.ToList();

			// if idsToCheck is empty, Intersect yields empty sequence
			if (inactiveLocations.Count > 0)
				throw new PXException(
					BigCommerceMessages.LocationUsedForExportMappingIsDisabled,
					string.Join(", ", inactiveLocations.Select(x => x.Label)),
					store.BindingName);

			var missingLocationsInMapping = mappedExternalIds.OfType<int>().Except(existingExternalIds).ToList();

			if (missingLocationsInMapping.Count > 0)
				throw new PXException(
					BigCommerceMessages.LocationUsedForExportMappingIsDisabled,
					string.Join(", ", missingLocationsInMapping),
					store.BindingName);

			if (mappedExternalIds.Any(x => !x.HasValue))
				throw new PXException(
					BigCommerceMessages.ExportMappingContainsLocationsNotBoundToExternalLocations,
					store.BindingName);
		});
	}
}
