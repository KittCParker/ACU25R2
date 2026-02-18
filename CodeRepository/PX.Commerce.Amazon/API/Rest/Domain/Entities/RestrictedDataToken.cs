using Newtonsoft.Json;
using PX.Commerce.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon.API.Rest
{
	public class CreateRestrictedDataTokenResponse 
	{
		[JsonProperty("restrictedDataToken")]
		[PIIDataAttribute]
		public string RestrictedDataToken { get; set; }

		[JsonProperty("expiresIn")]
		[PIIDataAttribute]
		public int ExpiresIn { get; set; }

	}
	public class CreateRestrictedDataTokenRequest
	{
		[JsonIgnore]
		public string RequestType { get; set; }

		[JsonProperty("restrictedResources")]
		public RestrictedResource[] RestrictedResources { get; set; }
	}
	public class RestrictedResource
	{
		[JsonProperty("method")]
		public string Method { get; set; }
		[JsonProperty("path")] 
		public string Path { get; set; }

		[JsonProperty("dataElements")]
		public string[] DataElements { get; set; }
	}
}
