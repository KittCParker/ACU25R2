#nullable enable

using PX.Data;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Objects;

#region BCPaymentTermsMappingSlot

public  class BCPaymentTermsMappingSlot : IPrefetchable<Int32>
{
	private List<BCPaymentTermsMapping> _paymentTerms = [];

	/// <summary>
	/// Get the BCPaymentTermsMapping mappings from SLOT
	/// </summary>
	/// <param name="bindingID">The bindingID of the store</param>
	/// <returns>The BCPaymentTermsMapping list</returns>
	public static List<BCPaymentTermsMapping> Get(Int32? bindingID)
	{
		if (bindingID == null) return [];

		BCPaymentTermsMappingSlot slot = PXDatabase.GetSlot<BCPaymentTermsMappingSlot, Int32>(
			nameof(BCPaymentTermsMappingSlot) + bindingID.ToString(), bindingID ?? 0, typeof(BCPaymentTermsMapping));
		return slot._paymentTerms;
	}

	/// <inheritdoc/>
	public void Prefetch(int binding)
	{
		_paymentTerms.Clear();
		foreach (PXDataRecord row in PXDatabase.SelectMulti<BCPaymentTermsMapping>(
				new PXAliasedDataField<BCPaymentTermsMapping.active>(),
				new PXAliasedDataField<BCPaymentTermsMapping.bindingID>(),
				new PXAliasedDataField<BCPaymentTermsMapping.paymentTermsMappingID>(),
				new PXAliasedDataField<BCPaymentTermsMapping.externPaymentTermsID>(),
				new PXAliasedDataField<BCPaymentTermsMapping.paymentTermsName>(),
				new PXAliasedDataField<BCPaymentTermsMapping.paymentTermsType>(),
				new PXAliasedDataField<BCPaymentTermsMapping.termsID>(),
				new PXDataFieldValue<BCPaymentTermsMapping.bindingID>(PXDbType.Int, binding)))
		{
			_paymentTerms.Add(new()
			{
				Active = row.GetBoolean(0),
				BindingID = row.GetInt32(1),
				PaymentTermsMappingID = row.GetInt32(2),
				ExternPaymentTermsID = row.GetString(3),
				PaymentTermsName = row.GetString(4),
				PaymentTermsType = row.GetString(5),
				TermsID = row.GetString(6)
			});
		}
	}
}
#endregion
