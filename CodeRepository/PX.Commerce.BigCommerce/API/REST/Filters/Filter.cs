using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Reflection;
using PX.Commerce.Core;

namespace PX.Commerce.BigCommerce.API.REST
{
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class Filter : IFilter
    {
        protected const string RFC2822_DATE_FORMAT = "{0:ddd, dd MMM yyyy HH:mm:ss} GMT";
        protected const string ISO_DATE_FORMAT = "{0:yyyy-MM-ddTHH:mm:ss}";
		protected const string ISO_DATE_PART_ONLY_FORMAT = "{0:yyyy-MM-dd}";

		[Description("limit")]
        public int? Limit { get; set; }

		[Description("page")]
		public int? Page { get; set; }

		public virtual Dictionary<string, string> AddFilter()
		{
			Dictionary<string, string> urlSegments = new Dictionary<string, string>();
			foreach (var propertyInfo in GetType().GetProperties())
			{
				DescriptionAttribute attr = propertyInfo.GetCustomAttribute<DescriptionAttribute>();
				if (attr == null) continue;
				string key = attr.Description;
				object value = propertyInfo.GetValue(this);
				if (value != null)
				{
					BCDateTimeFormatAttribute dateFormatAttribute = propertyInfo.GetCustomAttribute<BCDateTimeFormatAttribute>();
					var format = dateFormatAttribute == null ? ISO_DATE_FORMAT : dateFormatAttribute.Format ?? ISO_DATE_FORMAT;

                    if (propertyInfo.PropertyType == typeof(DateTime) || propertyInfo.PropertyType == typeof(DateTime?))
					{
						value = string.Format(format, value);
					}
                    else if (propertyInfo.PropertyType == typeof(bool) ||
                             propertyInfo.PropertyType == typeof(bool?))
                    {
	                    value = value.ToString().ToLower();
                    }

					urlSegments.Add(key, value.ToString());
				}
			}
			return urlSegments;
		}
    }

}
