#nullable enable
using PX.Data;
using PX.Objects.AM.Attributes;
using PX.Objects.AM.CacheExtensions;
using PX.Objects.GL;
using PX.Objects.IN;

namespace PX.Objects.AM.GraphExtensions
{
	public class RedirectToSourceDocumentFromJournalEntryExtensionAMExtension : PXGraphExtension<JournalEntry.RedirectToSourceDocumentFromJournalEntryExtension, JournalEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.manufacturing>();

		public delegate void RedirectToSourceDocumentDelegate(GLTran tran, Batch batch);

		/// Overrides <seealso cref="GL.GraphBaseExtensions.RedirectToSourceDocumentExtensionBase{TGraph}.RedirectToSourceDocument(GLTran, Batch)"/>
		[PXOverride]
		public void RedirectToSourceDocument(GLTran tran, Batch batch,
			RedirectToSourceDocumentDelegate base_RedirectToSourceDocument) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			if (batch == null || batch.OrigModule != BatchModule.AM)
			{
				base_RedirectToSourceDocument(tran, batch!);
				return;
			}

			if (batch.Module == BatchModule.IN && tran?.InventoryID != null)
			{
				var destGraph = PXGraph.CreateInstance<INProductionEntry>();
				destGraph.Document.Current = destGraph.Document.Search<INRegister.refNbr>(tran.RefNbr);
				if (destGraph.Document.Current != null)
				{
					throw new PXRedirectRequiredException(destGraph, true, GL.Messages.ViewSourceDocument)
					{
						Mode = PXBaseRedirectException.WindowMode.NewWindow
					};
				}
			}

			var extension = PXCache<Batch>.GetExtension<BatchExt>(Base.BatchModule.Current);
			var amDocType = extension?.AMDocType;
			var amBatNbr = extension?.AMBatNbr;
			if (string.IsNullOrWhiteSpace(amDocType))
			{
				amDocType = AMDocType.ProdCost;
				amBatNbr = tran?.RefNbr;
			}

			if (extension != null && !string.IsNullOrWhiteSpace(amDocType) && !string.IsNullOrWhiteSpace(amBatNbr))
			{
				AMDocType.DocTypeRedirectRequiredException(amDocType, amBatNbr, Base);
			}

			base_RedirectToSourceDocument(tran!, batch!);
		}
	}
}
