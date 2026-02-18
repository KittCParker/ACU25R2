using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon.API.Rest
{
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class Filter
	{
		public const string ISO8601_DATETIME_FORMAT = "o";

		public virtual List<(string, string)> AddFilter()
		{
			var parameters = new List<(string, string)>();
			foreach (var propertyInfo in GetType().GetProperties())
			{
				DescriptionAttribute attr = propertyInfo.GetCustomAttribute<DescriptionAttribute>();
				if (attr == null) continue;
				String key = attr.Description;
				object value = propertyInfo.GetValue(this);
				if (value != null)
				{
					if (propertyInfo.GetCustomAttribute<UTCKindQueryParamsAttribute>() is not null)
					{
						var utcValue = DateTime.SpecifyKind((DateTime)value, DateTimeKind.Utc);
						parameters.Add((key, utcValue.ToString(ISO8601_DATETIME_FORMAT)));
					}
					else if (propertyInfo.PropertyType == typeof(DateTime) || propertyInfo.PropertyType == typeof(DateTime?))
					{
						parameters.Add((key,((DateTime)value).ToString(ISO8601_DATETIME_FORMAT)));
					}
					else if (value is IList || value is ICollection)
					{
						var flattenedString = new StringBuilder();
						foreach (var param in (IList)value)
						{
							if (flattenedString.Length > 0)
								flattenedString.Append(",");
							flattenedString.Append(param);
						}
						parameters.Add((key, flattenedString.ToString()));
					}
					else
						parameters.Add((key, value.ToString()));


				}
			}
			return parameters;
		}
	}
}
