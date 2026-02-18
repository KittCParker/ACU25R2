#nullable enable

using System;

namespace PX.Objects.Portals;

public static class UrlMatcher
{
	public static bool IsUriSubstring(string? targetUri, string? subUriToMatch)
	{
		if ((targetUri is null && subUriToMatch is not null)
				|| (subUriToMatch is null && targetUri is not null))
			return false;

		if (targetUri is null && subUriToMatch is null)
			return false;

		// Make sure that both urls ends with '/'
		// To prevent false positive results like:
		// /portal and /portal1

		if (!targetUri!.EndsWith("/"))
		{
			targetUri = $"{targetUri}/";
		}
		if (!subUriToMatch!.EndsWith("/"))
		{
			subUriToMatch = $"{subUriToMatch}/";
		}

		return targetUri.StartsWith(subUriToMatch, StringComparison.OrdinalIgnoreCase);
	}
}
