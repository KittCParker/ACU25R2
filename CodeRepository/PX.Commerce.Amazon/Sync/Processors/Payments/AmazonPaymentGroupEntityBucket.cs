using PX.Commerce.Core;
using System.Collections.Generic;

namespace PX.Commerce.Amazon;

/// <summary>
/// A container for objects necessary to synchronize Amazon payments between local and external systems.
/// </summary>
public class AmazonPaymentGroupEntityBucket : EntityBucketBase, IEntityBucket
{
	/// <inheritdoc/>
	public IMappedEntity Primary => AmazonPayment;

	/// <inheritdoc/>
	public IMappedEntity[] Entities => new IMappedEntity[] { Primary };

	public MappedAmazonPaymentGroup AmazonPayment = new();

	public List<PaymentGroup> PaymentGroups = [];

	public override IMappedEntity[] PreProcessors { get => [.. (new IMappedEntity[] { FBMOrder, FBAOrder })]; }

	/// <summary>
	/// Represents the FBM mapped sales order entity.
	/// </summary>
	public MappedFBMOrder FBMOrder { get; set; }

	/// <summary>
	/// Represents the FBA mapped sales order entity.
	/// </summary>
	public MappedFBAOrder FBAOrder { get; set; }
}
