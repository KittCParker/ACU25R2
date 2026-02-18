#nullable enable
using PX.Commerce.Objects.BC.Descriptor.Slots;
using PX.Data;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Objects;

/// <summary>
/// Provide a base functionality for handling fee types for the payment method.
/// </summary>
public abstract class PaymentMethodFeeTypeServiceBase : IPaymentMethodFeeTypeService
{
	/// <summary>
	/// Gets the <see cref="BCFeeMapping"/> record PXCache.
	/// </summary>
	protected PXCache<BCFeeMapping> Cache { get; }

	/// <summary>
	/// Gets the binding id.
	/// </summary>
	protected int BindingId { get; }

	/// <summary>
	/// Gets the message for a user in case the 
	/// </summary>
	/// <remarks>The value must be localizable.</remarks>
	protected abstract string FeeMappingIsAbsentMessage { get; }

	/// <summary>
	/// Gets the fee type to be assigned to the newly added <see cref="BCFeeMapping"/> records.
	/// </summary>
	protected abstract string FeeType { get; }

	/// <summary>
	/// Initializes a new instance of the <see cref="PaymentMethodFeeTypeServiceBase"/>.
	/// </summary>
	/// <param name="bindingId">The binding id that defines the store.</param>
	/// <param name="bcFeeMappingGraphCache">The graph cache that stores the <see cref="BCFeeMapping"/> records.</param>
	/// <exception cref="PXArgumentException">Throws an exception if the <paramref name="bcFeeMappingGraphCache"/> is null.</exception>
	public PaymentMethodFeeTypeServiceBase(int bindingId, PXCache<BCFeeMapping> bcFeeMappingGraphCache)
	{
		if (bcFeeMappingGraphCache is null)
			throw new PXArgumentException(nameof(bcFeeMappingGraphCache));

		BindingId = bindingId;
		Cache = bcFeeMappingGraphCache;
	}

	/// <inheritdoc/>
	public void AddMissedFeeTypes(IEnumerable<string> feeDescriptions, BCPaymentMethods paymentMethod)
	{
		if (feeDescriptions is null || !feeDescriptions.Any())
			return;

		if (paymentMethod is null)
			throw new PXArgumentException(nameof(paymentMethod));

		var notLinkedFeeTypes = new HashSet<string>();
		var missedFeeTypes = new HashSet<string>();

		foreach (string feeDescription in feeDescriptions)
		{
			if (!TryGetCachedFeeMapping(new FeeMappingCacheKey(feeDescription, paymentMethod.PaymentMappingID!.Value), out BCFeeMapping? feeMapping))
			{
				missedFeeTypes.Add(feeDescription);
				continue;
			}

			if (string.IsNullOrWhiteSpace(feeMapping!.EntryTypeID) && feeMapping.Active == true)
				notLinkedFeeTypes.Add(GetDescriptionTypeIdentifier(feeMapping));
		}

		foreach (string missedFeeTypeDescription in missedFeeTypes)
		{
			notLinkedFeeTypes.Add(missedFeeTypeDescription);

			BCFeeMapping newFeeMapping = CreateFeeMapping(missedFeeTypeDescription, paymentMethod.PaymentMappingID!.Value);
			Cache.Insert(newFeeMapping);
		}

		if (missedFeeTypes.Any())
		{
			using (PXTransactionScope transactionScope = new())
			{
				Cache.Persist(PXDBOperation.Insert);
				transactionScope.Complete();
			}
				
			Cache.Persisted(false);
		}

		if (notLinkedFeeTypes.Any())
			HandleNotLinkedFeeMappings(notLinkedFeeTypes, paymentMethod);
	}

	private BCFeeMapping CreateFeeMapping(string feeTypeDescription, int paymentMappingId)
	{
		BCFeeMapping feeMapping = (BCFeeMapping)Cache.CreateInstance();
		feeMapping.BindingID = BindingId;
		feeMapping.PaymentMappingID = paymentMappingId;

		InitializeCustomFields(feeMapping, feeTypeDescription);

		return feeMapping;
	}

	/// <summary>
	/// Try-gets the cached <see cref="BCFeeMapping"/> record.
	/// </summary>
	/// <param name="feeMappingCacheKey">The key to look for the appropriate <see cref="BCFeeMapping"/> record.</param>
	/// <param name="feeMapping">The found <see cref="BCFeeMapping"/> record.</param>
	/// <returns>True, if the cache contains the matched to the filter value; otherwise - false.</returns>
	protected abstract bool TryGetCachedFeeMapping(FeeMappingCacheKey feeMappingCacheKey, out BCFeeMapping? feeMapping);

	/// <summary>
	/// Get the fee description identifier for cache dictionary key.
	/// </summary>
	/// <param name="feeMapping">The fee mapping record.</param>
	/// <returns>The fee description identifier for cache dictionary key.</returns>
	protected abstract string GetDescriptionTypeIdentifier(BCFeeMapping feeMapping);

	/// <inheritdoc/>
	public BCFeeMapping GetStoredFeeMapping(string feeDescription, BCPaymentMethods bCPaymentMethod)
	{
		if (string.IsNullOrWhiteSpace(feeDescription))
			throw new PXArgumentException(nameof(feeDescription), ErrorMessages.ArgumentNullException, nameof(feeDescription));

		if (bCPaymentMethod is null)
			throw new PXArgumentException(nameof(bCPaymentMethod), ErrorMessages.ArgumentNullException, nameof(bCPaymentMethod));

		if (TryGetCachedFeeMapping(new FeeMappingCacheKey(feeDescription, bCPaymentMethod.PaymentMappingID!.Value), out BCFeeMapping? feeMapping))
			return feeMapping!;

		if (!string.IsNullOrWhiteSpace(FeeMappingIsAbsentMessage))
			// Acuminator disable once PX1050 HardcodedStringInLocalizationMethod - the message is obtained from localizable strings
			// Acuminator disable once PX1051 NonLocalizableString - the message is obtained from localizable strings
			throw new PXArgumentException(nameof(feeDescription), FeeMappingIsAbsentMessage, feeDescription);

		return null!;
	}

	/// <summary>
	/// Handles the not linked fee mappings.
	/// </summary>
	/// <param name="notLinkedFeeTypes">The list of not linked fee types.</param>
	/// <param name="paymentMethod">The payment method the fee types belong to.</param>
	protected abstract void HandleNotLinkedFeeMappings(IEnumerable<string> notLinkedFeeTypes, BCPaymentMethods paymentMethod);

	/// <summary>
	/// Initializes connector-specific fields.
	/// </summary>
	/// <param name="feeMapping">The fee mapping record to be updated.</param>
	/// <param name="feeTypeDescription">The fee description.</param>
	protected abstract void InitializeCustomFields(BCFeeMapping feeMapping, string feeTypeDescription);
}
