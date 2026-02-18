using PX.Data;

namespace PX.Objects.GL.GraphBaseExtensions
{
	public class RedirectToSourceDocumentExtensionBase<TGraph> : PXGraphExtension<TGraph>
		where TGraph : PXGraph
	{

		public virtual IDocGraphCreator GetGraphCreator(string tranModule, string batchType)
		{
			switch (tranModule)
			{
				case GL.BatchModule.GL:
					if (batchType == BatchTypeCode.TrialBalance)
					{
						return new JournalEntryImportGraphCreator();
					}
					return null;
				case GL.BatchModule.AP:
					return new APDocGraphCreator();
				case GL.BatchModule.AR:
					return new ARDocGraphCreator();
				case GL.BatchModule.CA:
					return new CADocGraphCreator();
				case GL.BatchModule.DR:
					return new DRDocGraphCreator();
				case GL.BatchModule.IN:
					return new INDocGraphCreator();
				case GL.BatchModule.FA:
					return new FADocGraphCreator();
				case GL.BatchModule.PM:
					return new PMDocGraphCreator();
				default:
					return null;
			}
		}

		public virtual void RedirectToSourceDocument(GLTran tran, Batch batch)
		{
			if (tran.TranType == null)
			{
				throw new PXException(Messages.InvalidReferenceNumberClicked);
			}

			IDocGraphCreator creator = GetGraphCreator(tran.Module, batch.BatchType);

			if (creator == null)
			{
				throw new PXException(Messages.InvalidReferenceNumberClicked);
			}

			PXGraph graph = creator.Create(tran);

			if (graph != null)
			{
				throw new PXRedirectRequiredException(graph, true, Messages.ViewSourceDocument)
				{
					Mode = PXBaseRedirectException.WindowMode.NewWindow
				};
			}
		}

	}
}
