#nullable enable

using System;

using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AP;
using PX.Objects.CS;

namespace PX.Objects.PM
{
	public class APReleaseProcessPMExtension : PXGraphExtension<APReleaseProcess>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		/// Overrides <seealso cref="APReleaseProcess.OnBeforeRelease(APRegister)"/>
		[PXOverride]
		public APRegister? OnBeforeRelease(APRegister? document,
			Func<APRegister?, APRegister?> base_OnBeforeRelease)
		{
			document = base_OnBeforeRelease(document);
			if (document == null)
				return document;

			if (document.ProjectID == null)
			{
				document.ProjectID = ProjectDefaultAttribute.NonProject();
				document.HasMultipleProjects = true;
			}

			APTran differentFromHeader = SelectFrom<APTran>
				.Where<APTran.tranType.IsEqual<P.AsString>
					.And<APTran.refNbr.IsEqual<P.AsString>>
					.And<APTran.projectID.IsNotEqual<P.AsInt>>>
				.View.ReadOnly
				.Select(Base, document.DocType, document.RefNbr, document.ProjectID);

			if (differentFromHeader == null)
			{
				document.HasMultipleProjects = false;
				return document;
			}

			APTran secondProjectID = SelectFrom<APTran>
				.Where<APTran.tranType.IsEqual<P.AsString>
					.And<APTran.refNbr.IsEqual<P.AsString>>
					.And<APTran.projectID.IsNotEqual<P.AsInt>>>
				.View.ReadOnly
				.Select(Base, document.DocType, document.RefNbr, differentFromHeader.ProjectID);

			document.ProjectID = secondProjectID != null
				? ProjectDefaultAttribute.NonProject()
				: differentFromHeader.ProjectID;
			document.HasMultipleProjects = secondProjectID != null;
			return document;
		}
	}
}
