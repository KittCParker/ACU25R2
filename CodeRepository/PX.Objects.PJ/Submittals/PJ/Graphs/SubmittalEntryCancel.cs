using System;
using System.Collections;
using PX.Objects.PJ.Common.Actions;
using PX.Data;
using PX.Objects.PJ.Submittals.PJ.DAC;
using PX.Objects.Common.Extensions;

namespace PX.Objects.PJ.Submittals.PJ.Graphs
{
	public partial class SubmittalEntry
	{
		public class CancelAction<TNode> : PXCancel<TNode>
			where TNode : class, IBqlTable, new()
		{
			public CancelAction(PXGraph graph, string name) : base(graph, name)
			{
			}

			public CancelAction(PXGraph graph, Delegate handler) : base(graph, handler)
			{
			}

			[PXUIField(DisplayName = ActionsMessages.Cancel, MapEnableRights = PXCacheRights.Select)]
			[PXCancelButton]
			protected override IEnumerable Handler(PXAdapter adapter)
			{
				string submittalIDToSelect = (string)adapter.Searches.GetSearchValueByPosition(0);

				PJSubmittal previousSubmittal = (PJSubmittal)Graph.GetPrimaryCache().Current;

				if (previousSubmittal?.SubmittalID != submittalIDToSelect)
				{
					adapter.SortColumns = adapter.SortColumns?.Length > 0
						? new[] { adapter.SortColumns[0] }
						: Array.Empty<string>();
					adapter.Searches = adapter.Searches?.Length > 0
						? new[] { adapter.Searches[0] }
						: Array.Empty<object>();
					adapter.Descendings = adapter.Descendings?.Length > 0
						? new[] { adapter.Descendings[0] }
						: Array.Empty<bool>();
				}

				return base.Handler(adapter);
			}

			protected override void Insert(PXAdapter adapter)
			{
				PXActionHelper.InsertNoKeysFromUI(adapter);
			}
		}
	}
}
