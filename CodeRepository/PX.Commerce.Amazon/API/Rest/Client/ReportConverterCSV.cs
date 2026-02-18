using PX.Commerce.Core;
using PX.Common;
using PX.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Xml;

namespace PX.Commerce.Amazon.API.Rest
{
	public class ReportConverterCSV : IAmazonReportConverter
	{
		public IEnumerable<TOut> ConverFromBytesTo<TOut>(byte[] byteReport)
		where TOut : IExternEntity, new()
		{
			IEnumerable<TOut> listings = GetRecordsFromReport<TOut>(byteReport);
			return listings;
		}

		private IEnumerable<TOut> GetRecordsFromReport<TOut>(byte[] bytes)
		where TOut : IExternEntity, new()
		{
			List<TOut> result = new();
			Dictionary<string, (PropertyInfo propertyInfo, Type propertyType)> TOutPropertiesInfo = CreateObjPropertiesInfo(typeof(TOut));

			var codePage = Encoding.GetEncoding(Encoding.ASCII.EncodingName).CodePage;
			using (CSVReader csvReader = new CSVReader(bytes, codePage) { Separator = "\t" })
			{
				csvReader.Reset();
				Dictionary<int, string> headers = csvReader.IndexKeyPairs.ToDictionary(x => x.Key, x => x.Value);
				while (csvReader.MoveNext())
				{
					TOut externalAPIObject = new();

					foreach(var header in headers)
					{
						bool hasPropertyField = TOutPropertiesInfo.TryGetValue(header.Value, out var matchedPropertyInfo);
						if (!hasPropertyField)
							continue;

						var value = csvReader.GetValue(header.Key);
						object convertedObject = null;

						if (string.IsNullOrWhiteSpace(value) && (matchedPropertyInfo.propertyType != typeof(string) || matchedPropertyInfo.propertyType != typeof(char)))
							continue;

						try
						{
							convertedObject = matchedPropertyInfo.propertyType.IsEnum ? BCExtensions.ParseEnum(matchedPropertyInfo.propertyType, value)
																						: Convert.ChangeType(value, matchedPropertyInfo.propertyType);
						}
						finally
						{
							matchedPropertyInfo.propertyInfo.SetValue(externalAPIObject, convertedObject);
						}
					}

					result.Add(externalAPIObject);
				}
			}

			return result;
		}

		private Dictionary<string, (PropertyInfo propertyInfo, Type propertyType)> CreateObjPropertiesInfo(Type TOut)
		{
			Dictionary<string, (PropertyInfo propertyInfo, Type propertyType)> TOutPropertiesInfo = new();
			foreach (var propertyInfo in TOut.GetProperties())
			{
				string attributePropertyName = propertyInfo.GetCustomAttribute<Newtonsoft.Json.JsonPropertyAttribute>()?.PropertyName;
				if (string.IsNullOrEmpty(attributePropertyName)) continue;

				Type destinationType = propertyInfo.PropertyType;
				if (propertyInfo.PropertyType.IsGenericType && propertyInfo.PropertyType.GetGenericTypeDefinition().Equals(typeof(Nullable<>)))
				{
					destinationType = Nullable.GetUnderlyingType(propertyInfo.PropertyType);
				}

				if (!TOutPropertiesInfo.ContainsKey(attributePropertyName))
				{
					TOutPropertiesInfo.Add(attributePropertyName, (propertyInfo, destinationType));
				}
			}

			return TOutPropertiesInfo;
		}
	}
}
