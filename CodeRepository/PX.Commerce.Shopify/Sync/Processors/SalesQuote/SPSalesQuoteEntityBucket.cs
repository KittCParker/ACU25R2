#nullable enable

using PX.Commerce.Core;

namespace PX.Commerce.Shopify;

/// <summary>
/// A container for objects necessary to sync Sales Quote Entity between internal and external systems.
/// </summary>
public class SPSalesQuoteEntityBucket : EntityBucketBase, IEntityBucket
{
	/// <summary>
	/// Gets the primary entity in this bucket, which is the sales order.
	/// </summary>
	public IMappedEntity Primary { get => SalesQuote!; }

	/// <summary>
	/// Gets an array of entities included in this bucket.
	/// </summary>
	public IMappedEntity[] Entities => [Primary];

	/// <summary>
	/// Gets the entities that should be processed before the primary entity.
	/// </summary>
	public override IMappedEntity[] PreProcessors { get => [.. (new IMappedEntity[] { Customer, Company })]; }

	/// <summary>
	/// Represents the mapped sales order entity.
	/// </summary>
	public MappedSalesQuote? SalesQuote { get; set; }

	/// <summary>
	/// Represents the mapped customer entity associated with the order.
	/// </summary>
	public MappedCustomer? Customer { get; set; }

	/// <summary>
	/// Represents the mapped company entity associated with the order.
	/// </summary>
	public MappedCompany? Company { get; set; }

	/// <summary>
	/// Represents the mapped location entity associated with the order.
	/// </summary>
	public MappedLocation? Location { get; set; }
}
