#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Commerce.Core;
using PX.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace PX.Commerce.Amazon.API.Rest.Converters;

/// <summary>
/// Provides a base functionality for the financial event converter.
/// </summary>
/// <typeparam name="TEventsHolder">The type that declares the financial events.</typeparam>
/// <typeparam name="TConvertTo">The type to convert to.</typeparam>
public abstract class FinancialEventsConverterBase<TEventsHolder, TConvertTo> : IConverter<TEventsHolder, IEnumerable<TConvertTo>>
	where TEventsHolder : IExternEntity
{
	/// <summary>
	/// Gets the dictionary of converters by supported type.
	/// </summary>
	protected Dictionary<Type, Func<IExternEntity, IEnumerable<TConvertTo>>> Converters { get; set; } = [];

	/// <summary>
	/// Gets or sets the list of property of the <typeparamref name="TEventsHolder"/> type that should be considered as target for convertion.
	/// </summary>
	protected HashSet<string> TargetProperties { get; set; } = [];

	/// <summary>
	/// Converts the financial events of the specified <paramref name="source"/> of the <typeparamref name="TEventsHolder"/> type to the specified type <typeparamref name="TConvertTo"/>.
	/// </summary>
	/// <param name="source">The source of financial events to be converted.</param>
	/// <returns>The sequence of the converted items.</returns>
	/// <exception cref="PXArgumentException">Is thrown if <paramref name="source"/> is null.</exception>
	public IEnumerable<TConvertTo> Convert(TEventsHolder source)
	{
		if (source is null)
			throw new PXArgumentException(nameof(source), ErrorMessages.ArgumentNullException);

		foreach (var property in source.GetType().GetProperties())
		{
			//
			// Only those property have JsonPropertyAttribute should be considered for converting.
			//
			if (property.GetCustomAttribute<JsonPropertyAttribute>() is null)
				continue;

			Type propertyType = property.PropertyType;

			if (!propertyType.IsGenericType
				|| propertyType.GetGenericTypeDefinition() != typeof(List<>))
				continue;

			if (this.TargetProperties.Any() && !this.TargetProperties.Contains(property.Name))
				continue;

			Type listItemType = propertyType.GetGenericArguments()[0];

			if (!this.Converters.TryGetValue(listItemType, out Func<IExternEntity, IEnumerable<TConvertTo>> converterFunc) || converterFunc is null)
			{
				//
				// Log "There is no appropriate converter for the type {sourceType}. It should be implemented.", listItemType.ToString()
				//
				continue;
			}

			foreach (IExternEntity financialEvent in property.GetValue(source) as IEnumerable<IExternEntity> ?? [])
			{
				IEnumerable<TConvertTo> convertedItems = converterFunc(financialEvent);

				foreach (var convertedItem in convertedItems)
				{
					UpdateConverted(financialEvent, convertedItem);

					yield return convertedItem;
				}
			}
		}
	}

	/// <summary>
	/// Updates the converted <paramref name="convertedItem"/> with the additional data from the <paramref name="financialEvent"/>.
	/// </summary>
	/// <param name="financialEvent">The financial event that was a source for the converted item.</param>
	/// <param name="convertedItem">The converted item to update.</param>
	protected virtual void UpdateConverted(IExternEntity financialEvent, TConvertTo convertedItem)
	{
	}
}
