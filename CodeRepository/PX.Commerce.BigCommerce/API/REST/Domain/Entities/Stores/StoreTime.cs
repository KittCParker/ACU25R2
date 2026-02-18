using System;
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.BigCommerce.API.REST
{
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class StoreTime
    {
		[JsonIgnore]
		public virtual DateTime? CurrentDateTime { get; set; }

		[JsonProperty("time")]
		public virtual string CurrentDateTimeUT
		{
			get => CurrentDateTime.TDToString();
			set => CurrentDateTime = value.ToDate();
		}
	}

}
