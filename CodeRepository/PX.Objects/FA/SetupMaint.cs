using System;
using System.Collections.Generic;
using PX.Data;
using PX.Metadata;

namespace PX.Objects.FA
{
	public class SetupMaint : PXGraph<SetupMaint>
	{
		public PXSelect<FASetup> FASetupRecord;
		public PXSave<FASetup> Save;
		public PXCancel<FASetup> Cancel;

		/// <summary>
		/// Collection of graphs, access to which depends on UpdateGL preference.
		/// </summary>
		private static readonly List<Type> UpdateGLDependentGraphs = new()
		{
			typeof(DisposalProcess),
			typeof(SplitProcess),
			typeof(TransferProcess),
			typeof(AssetGLTransactions),
			typeof(AssetTranRelease)
		};

		public override void Persist()
		{
			if (FASetupRecord.Current != null)
			{
				bool? oldvalue = (bool?)FASetupRecord.Cache.GetValueOriginal<FASetup.updateGL>(FASetupRecord.Current);
				if (oldvalue.GetValueOrDefault() != FASetupRecord.Current.UpdateGL.GetValueOrDefault())
				{
					foreach (var graphType in UpdateGLDependentGraphs)
					{
						var screenId = PXSiteMap.Provider.FindSiteMapNodeUnsecure(graphType)?.ScreenID;
						if (!string.IsNullOrEmpty(screenId))
						{
							ScreenInfoCacheControl.InvalidateCache(screenId);
						}
					}
				}
			}

			base.Persist();
		}

		[InjectDependency]
		protected IScreenInfoCacheControl ScreenInfoCacheControl { get; set; }
	}
}
