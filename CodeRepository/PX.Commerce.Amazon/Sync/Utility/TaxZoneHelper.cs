#nullable enable

using System.Linq;
using PX.Commerce.Core;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.Common;
using PX.Objects.TX;

namespace PX.Commerce.Amazon.Sync.Utility;

/// <summary>
/// Helper class for managing tax zones.
/// </summary>
public class TaxZoneHelper : BaseHelper
{
	/// <summary>
	/// Tax Zone base query
	/// </summary>
	/// <returns>BQlCommand </returns>
	protected virtual BqlCommand BuildTaxZoneBaseQuery() => new SelectFrom<BCAmazonTaxMapping>
										.InnerJoin<TaxZoneAddressMapping>.On<TaxZoneAddressMapping.taxZoneID.IsEqual<BCAmazonTaxMapping.taxZoneID>
											.And<BCAmazonTaxMapping.active.IsEqual<True>>>
										.Where<BCAmazonTaxMapping.bindingID.IsEqual<P.AsInt>>();

	/// <summary>
	/// Retrieves the tax zone based on the provided address details.
	/// The search sequence is postal code, state, country, and if not found, the default tax zone is used.
	/// </summary>
	/// <param name="country">The country of the shipping address.</param>
	/// <param name="state">The state of the shipping address.</param>
	/// <param name="postalCode">The postal code of the shipping address.</param>
	/// <returns>Returns a <see cref="BCAmazonTaxMapping"/> object representing the tax zone.</returns>
	/// <exception cref="PXException">Thrown if no tax zone is found.</exception>
	public virtual BCAmazonTaxMapping GetTaxZoneByAddress(string country, string state, string postalCode)
	{
		BCAmazonTaxMapping taxMapping;
		if (string.IsNullOrWhiteSpace(country))
		{
			taxMapping = GetDefaultTaxZone();
		}
		else
		{
			taxMapping = SearchTaxZoneByCountryAndPostalCode(country, postalCode) ?? SearchTaxZoneByCountryAndState(country, state)
										   ?? SearchTaxZoneByCountry(country) ?? GetDefaultTaxZone();
		}

		if (taxMapping is null)
		{
			throw new PXException(AmazonMessages.TaxZoneNotFound, postalCode, state, country);
		}

		ValidateTaxZone(taxMapping);

		return taxMapping;
	}

	/// <summary>
	/// Searches the tax zone by country and postal code.
	/// </summary>
	/// <param name="country">The country.</param>
	/// <param name="postalCode">The postal code.</param>
	/// <returns>The tax mapping if found or null.</returns>
	protected virtual BCAmazonTaxMapping SearchTaxZoneByCountryAndPostalCode(string country, string postalCode)
	{
		if (string.IsNullOrWhiteSpace(postalCode))
			return null;

		return BuildTaxZoneBaseQuery()
			.WhereAnd<Where<TaxZoneAddressMapping.countryID.IsEqual<P.AsString>
					.And<TaxZoneAddressMapping.stateID.IsEqual<Empty>>
					.And<P.AsString.IsBetween<TaxZoneAddressMapping.fromPostalCode, TaxZoneAddressMapping.toPostalCode>>>>()
			.CreateView(this)
			.SelectSingle(_processor.Operation.Binding, country, postalCode)
			.With(_ => PXResult.Unwrap<BCAmazonTaxMapping>(_));
	}

	/// <summary>
	/// Searches the tax zone by country and state.
	/// </summary>
	/// <param name="country">The country.</param>
	/// <param name="state">The state.</param>
	/// <returns>The tax mapping if found or null.</returns>
	protected virtual BCAmazonTaxMapping SearchTaxZoneByCountryAndState(string country, string state)
	{
		if (string.IsNullOrWhiteSpace(state))
			return null;

		return BuildTaxZoneBaseQuery()
			.WhereAnd<Where<TaxZoneAddressMapping.countryID.IsEqual<P.AsString>
					.And<TaxZoneAddressMapping.stateID.IsEqual<P.AsString>
					.And<TaxZoneAddressMapping.fromPostalCode.IsEqual<Empty>>>>>()
			.CreateView(this)
			.SelectSingle(_processor.Operation.Binding, country, state)
			.With(_ => PXResult.Unwrap<BCAmazonTaxMapping>(_));
	}

	/// <summary>
	/// Searches the tax zone by country.
	/// </summary>
	/// <param name="country">The country.</param>
	/// <returns>The tax mapping.</returns>
	protected virtual BCAmazonTaxMapping SearchTaxZoneByCountry(string country)
	{
		return BuildTaxZoneBaseQuery()
			.WhereAnd<Where<TaxZoneAddressMapping.countryID.IsEqual<P.AsString>
					.And<TaxZoneAddressMapping.stateID.IsEqual<Empty>
					.And<TaxZoneAddressMapping.fromPostalCode.IsEqual<Empty>>>>>()
			.CreateView(this)
			.SelectSingle(_processor.Operation.Binding, country)
			.With(_ => PXResult.Unwrap<BCAmazonTaxMapping>(_));
	}

	/// <summary>
	/// Get default taxzone mapping
	/// </summary>
	/// <returns>The default tax mapping</returns>
	protected virtual BCAmazonTaxMapping GetDefaultTaxZone()
	{
		return SelectFrom<BCAmazonTaxMapping>
			.Where<BCAmazonTaxMapping.bindingID.IsEqual<P.AsInt>
				.And<BCAmazonTaxMapping.isDefault.IsEqual<True>
				.And<BCAmazonTaxMapping.active.IsEqual<True>>>>
			.View.Select(this, _processor.Operation.Binding)
			.FirstOrDefault();
	}

	/// <summary>
	/// Validate Tax id belongs to tax zone
	/// </summary>
	/// <param name="bCTaxMapping">The tax mapping</param>
	/// <exception cref="PXException">Thrown if tax id does not belong to tax zone</exception>
	protected virtual void ValidateTaxZone(BCAmazonTaxMapping bCTaxMapping)
	{
		if (TaxZoneDet.PK.Find(this, bCTaxMapping.TaxZoneID, bCTaxMapping.TaxID) is null)
		{
			throw new PXException(AmazonMessages.TaxNotValid, bCTaxMapping.TaxID, bCTaxMapping.TaxZoneID);
		}
	}
}
