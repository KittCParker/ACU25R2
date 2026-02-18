using PX.Common;
using PX.Data;

namespace PX.Objects.CR
{
	[PXInternalUseOnly]
	public static class DacHelper
	{
		public static string GetExplicitField<TField>() where TField : IBqlField
		{
			return GetExplicitField(typeof(TField).DeclaringType?.Name, typeof(TField).Name);
		}

		public static string GetExplicitField<TField>(string tableAlias) where TField : IBqlField
		{
			return GetExplicitField(tableAlias, typeof(TField).Name);
		}

		public static string GetExplicitField(string table, string field)
		{
			if (table != null)
				return $"{table}_{field}";
			return field;
		}
	}
}
