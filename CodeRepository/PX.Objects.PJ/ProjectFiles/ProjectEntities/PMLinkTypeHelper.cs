#nullable enable

using System;
using System.Linq;
using System.Collections.Generic;

namespace PX.Objects.PM.ProjectFiles.ProjectEntities
{
	public class PMLinkType
	{
		public string ID { get; set; } = default!;
		public string SectionName { get; set; } = default!;
		public Type MainEntityType { get; set; } = default!;
		public Type MainGraphType { get; set; } = default!;
		public Dictionary<string, string> LinkedDocumentTypeMap { get; set; } = default!;
	}

	public static class PMLinkTypeHelper
	{
		public static IEnumerable<PMLinkType> GetAllLinkTypes() => LinkTypes.Value.List;

		public static PMLinkType? GetLinkTypeByID(string? id)
			=> !string.IsNullOrEmpty(id) && LinkTypes.Value.Map.TryGetValue(id!, out var linkType)
				? linkType : null;

		// TODO Create dedicated attribute and move to CacheAttached of it (not in constructor)
		public static (string Value, string Label)[] GetLinkTypeSelectorList()
			=> LinkTypes.Value.List
				.Select(lt => (Value: lt.ID, Label: lt.SectionName))
				.OrderBy(t => t.Label)
				.ToArray();

		public static (string Value, string Label)[] GetLinkTypeWithAllSelectorList()
			=> LinkTypes.Value.List
				.Select(lt => (Value: lt.ID, Label: lt.SectionName))
				.OrderBy(t => t.Label)
				.Prepend((PMLinkTypeID.All, ProjectFiles.Messages.AllLinkType))
				.ToArray();

		public static string GetLinkedDocumentTypeName(string? linkTypeID, string? documentTypeID)
		{
			documentTypeID ??= string.Empty;
			if (string.IsNullOrEmpty(linkTypeID) || string.IsNullOrEmpty(documentTypeID))
				return documentTypeID;

			var linkType = GetLinkTypeByID(linkTypeID);
			if (linkType == null)
				return documentTypeID;

			return linkType.LinkedDocumentTypeMap.TryGetValue(documentTypeID, out var name)
				? name : documentTypeID;
		}

		public static void AddProvider(IPMLinkTypeProvider provider) => Providers.Add(provider);

		static PMLinkTypeHelper()
		{
			LinkTypes = new(Initialize);
		}

		private static readonly Lazy<(IEnumerable<PMLinkType> List, IDictionary<string, PMLinkType> Map)> LinkTypes;
		private static readonly List<IPMLinkTypeProvider> Providers = new();

		private static (IEnumerable<PMLinkType> List, IDictionary<string, PMLinkType> Map) Initialize()
		{
			Func<List<PMLinkType>, List<PMLinkType>> invokeNext = list => list;
			for (var i = Providers.Count - 1; i >= 0; i--)
			{
				var provider = Providers[i];
				var currentInvoke = invokeNext;
				invokeNext = list => provider.GetLinkTypes(list, currentInvoke);
			}

			var list = invokeNext(new());
			var map = list.ToDictionary(lt => lt.ID, lt => lt);
			return (list, map);
		}
	}
}
