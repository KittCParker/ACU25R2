#nullable enable

using System;
using System.ComponentModel;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Filter for inbound plan
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class FilterInboundPlan : Filter
{
	/// <summary>
	/// To create FilterInboundPlan instance
	/// </summary>
	/// <param name="minDateTime">minDateTime</param>
	/// <param name="status">status</param>
	/// <returns>FilterInboundPlan</returns>
	public static FilterInboundPlan Create(DateTime? minDateTime, string status)
	{
		return new()
		{
			LastModifiedAfter = minDateTime,
			SortBy = Constants.SortBy.LastUpdatedTime,
			SortOrder =Constants.SortOrder.Desc,
			Status = status
		};
	}

	/// <summary>
	/// PageSize MAX=30
	/// </summary>
	[Description("pageSize")]
	public int PageSize { get; set; } = 30;

	/// <summary>
	/// Restrict results to status
	/// </summary>
	[Description("status")]
	public string? Status { get; set; }

	/// <summary>
	/// Sorts result by specific field
	/// </summary>
	[Description("sortBy")]
	public string? SortBy { get; set; }

	/// <summary>
	/// Sorts Result is Asc or Desc 
	/// </summary>
	[Description("sortOrder")]
	public string? SortOrder { get; set; }

	/// <summary>
	/// Last Modified date After
	/// </summary>
	public DateTime? LastModifiedAfter { get; set; }
}
