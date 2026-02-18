using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest
{
	public interface IEntityResponse<T>
	{
		T Payload { get; set; }
	}

	public interface IEntityPayloadResponse<TL>
	{
		TL Payload { get; set; }
	}

	public interface IEntityListResponse<T>
	{
		IEnumerable<T> Data { get; set; }

		string NextToken { get; set; }
	}

	public interface IEntitiesResponse<T>
	{
		IEnumerable<T> Payload { get; set; }

		Pagination Pagination { get; set; }
	}
}
