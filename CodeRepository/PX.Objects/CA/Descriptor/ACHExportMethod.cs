using PX.Data;

namespace PX.Objects.CA
{
	public class ACHExportMethod
	{
		public const string ExportScenario = "E";
		public const string PlugIn = "P";

		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base(_allowedValues, _allowedLabels)
			{ }
		}

		protected static string[] _allowedValues = new string[] { ExportScenario, PlugIn, };
		protected static string[] _allowedLabels = new string[] { "Export Scenario", "U.S. ACH Plug-In", };

		public class exportScenario : PX.Data.BQL.BqlString.Constant<exportScenario>
		{
			public exportScenario() : base(ExportScenario) { }
		}

		public class plugIn : PX.Data.BQL.BqlString.Constant<plugIn>
		{
			public plugIn() : base(PlugIn) { }
		}
	}
}
