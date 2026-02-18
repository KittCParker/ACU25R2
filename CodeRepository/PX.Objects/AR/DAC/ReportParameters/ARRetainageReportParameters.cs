using System;
using PX.Data;
using PX.Objects.CS;
using System.Collections.Generic;

namespace PX.Objects.AR.DAC.ReportParameters
{
	public class ARRetainageReportParameters : PXBqlTable, IBqlTable
	{
		#region Format
		public class FormatAttribute : PXStringListAttribute
		{
			public FormatAttribute() : base(
				new[]
				{
					Pair("S", AP.Messages.Summary),
					Pair("D", AP.Messages.Details),
					Pair("DR", AP.Messages.DetailsWithRetainage),
				}
			)
			{ }
		}

		[Obsolete(Common.Messages.ClassIsObsoleteRemoveInAcumatica2025R1)]
		public abstract class format : PX.Data.BQL.BqlString.Field<format>
		{
			public class ListAttribute : PXStringListAttribute
			{
				public const string Summary = "S";
				public const string Details = "D";
				public const string DetailsRetainage = "DR";

				public ListAttribute() : base(GetAllowedValues(), GetAllowedLabels()) { }

				public static string[] GetAllowedValues()
				{
					List<string> allowedValues = new List<string>
					{
						Summary,
						Details
					};

					if (PXAccess.FeatureInstalled<FeaturesSet.retainage>())
					{
						allowedValues.Add(DetailsRetainage);
					};

					return allowedValues.ToArray();
				}

				public static string[] GetAllowedLabels()
				{
					List<string> allowedLabels = new List<string>
					{
						AP.Messages.Summary,
						AP.Messages.Details
					};

					if (PXAccess.FeatureInstalled<FeaturesSet.retainage>())
					{
						allowedLabels.Add(AP.Messages.DetailsWithRetainage);
					};

					return allowedLabels.ToArray();
				}
			}
		}

		[Format]
		[PXDBString(2)]
		[PXUIField(DisplayName = AP.Messages.Format, Visibility = PXUIVisibility.SelectorVisible)]
		public String Format { get; set; }
		#endregion

		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }

		[ARActiveProjectAttribute]
		public Int32? ProjectID { get; set; }

		public abstract class anyStateProjectID : PX.Data.BQL.BqlInt.Field<anyStateProjectID> { }

		/// <summary>
		/// Any state project id
		/// </summary>
		[ARAnyStateProject(typeof(Where<PM.PMProject.isActive.IsEqual<True>.And<PM.PMProject.isCompleted.IsNotEqual<True>>
			.Or<PM.PMProject.isActive.AsOptional.IsNotEqual<True>>>))]
		public Int32? AnyStateProjectID { get; set; }

	}
}
