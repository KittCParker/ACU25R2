using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using System;
using System.Linq;

namespace PX.Objects.CR.Extensions.CRDuplicateEntities
{
	public class CRGramRecalculationExt<TGraph> : PXGraphExtension<TGraph> where TGraph : PXGraph
	{
		protected static bool IsFeatureActive() => PXAccess.FeatureInstalled<FeaturesSet.contactDuplicate>();

		public SelectFrom<CRSetup>.View Setup;

		/// Overrides <seealso cref="PXGraph.Persist()"/>
		[PXOverride]
		public virtual void Persist(
			Action base_Persist)
		{ // TODO: consider making this method non-virtual (do you actually expect C# overriding of it?)
			// already asked
			if (Setup.View.Answer.IsPositive())
			{
				PXRedirectHelper.TryRedirect(PXGraph.CreateInstance<CRGrammProcess>(), PXRedirectHelper.WindowMode.Same);
			}

			var requiresGrammCalculation = RequiresGramRecalculation();

			base_Persist();

			if (!Base.IsImport && !Base.IsExport && requiresGrammCalculation)
			{
				Setup.View.Ask(
					row: null,
					header: "Warning",
					message: PXMessages.Localize(MessagesNoPrefix.WouldYouLikeToRecalculateRecords),
					buttons: MessageButtons.YesNo,
					icon: MessageIcon.Warning);
			}
		}

		protected virtual bool RequiresGramRecalculation()
		{
			return Base
				.Caches<CRValidation>()
				.Updated
				.OfType<CRValidation>()
				.Any(v => v.GramValidationDateTime is null);
		}
	}
}
