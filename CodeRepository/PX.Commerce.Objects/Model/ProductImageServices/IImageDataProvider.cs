#nullable enable

using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Objects.Model.ProductAvailabilityServices;
using PX.Data;
using System.Collections.Generic;

namespace PX.Commerce.Objects;

/// <summary>
/// A data provider for the image processor for the Shopify and BigCommerce connectors.
/// </summary>
/// <remarks>You need to implement this interface
/// if you need to customize the BQL query that retrieves the image details for the Product Image entity.</remarks>
public interface IImageDataProvider<TGraph> where TGraph : PXGraph, IProcessor
{
	/// <summary>
	/// Specifies a base BQL query to fetch the image details for the Product Image entity.
	/// You can specify additional conditions for this BQL query in the <see cref="SelectByIds"/> and <see cref="Select"/> methods.
	/// </summary>
	/// <param name="ids">The list of sync IDs.</param>
	/// <param name="processorGraph">The processor graph.</param>
	/// <returns>The method returns the fetch command.</returns>
	/// <example>
	/// <para>A developer can specify a custom BQL query that fetches the image details for the Product Image entity
	/// in their implementation of the method. The following code shows an example.</para>
	/// <code>
	/// public override FetchCommand PrepareCommand(List&lt;BCSyncStatus> ids,
	///   BCImageProcessor processorGraph)
	/// {
	///   // Define the custom BQL query in the following line
	///   BqlCommand baseQuery = ...;
	///
	///   var prepareMode = processorGraph.Operation.PrepareMode;
	///   var connectorType = processorGraph.Operation.ConnectorType;
	///   var bindingId = processorGraph.Operation.Binding;
	///   List&lt;object> parameters = new() {
	///   connectorType,bindingId, BCEntitiesAttribute.ProductImage,
	///   connectorType, bindingId,
	///   BCEntitiesAttribute.Variant,
	///   connectorType, bindingId,
	///   BCSyncStatusAttribute.Synchronized,
	///   BCSyncStatusAttribute.Synchronized
	/// };
	///     return AddFilterConditions(ids, processorGraph, baseQuery, parameters);
	/// }
	/// </code>
	/// </example>
	FetchCommand PrepareCommand(List<BCSyncStatus> ids, TGraph processorGraph);

	/// <summary>
	/// Fetches the image details for the Product Image entity by calling the <see cref="PrepareCommand"/> method.
	/// This method, which specifies a list of sync IDs, is called during the synchronization process
	/// on the Sync History (BC301000) and Process Data (BC501500) forms.
	/// </summary>
	/// <param name="ids">The list of sync IDs.</param>
	/// <param name="processorGraph">The processor graph.</param>
	/// <returns>The method returns a list of details for an image for a product item.</returns>
	IEnumerable<ItemImageDetails> SelectByIds(List<BCSyncStatus> ids, TGraph processorGraph);

	/// <summary>
	/// Fetches the image details for the Product Image entity by calling the <see cref="PrepareCommand"/> method.
	/// This method does not specify any sync IDs and is called from the Process Data (BC501000) form.
	/// </summary>
	/// <param name="processorGraph">The processor graph.</param>
	/// <returns>The method returns a list of details for an image for a product item.</returns>
	IEnumerable<ItemImageDetails> Select(TGraph processorGraph);
}
