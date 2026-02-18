using PX.Data;
using PX.Common;
using System.Web.Compilation;
using System;
using System.Reflection;

namespace PX.Objects.EP.ClockInClockOut
{
	[PXInternalUseOnly]
	public class DisplayEntityNameAttribute : PXEventSubscriberAttribute, IPXRowSelectingSubscriber, IPXRowInsertingSubscriber
	{
		Type _entityTypeField;

		public DisplayEntityNameAttribute(Type entityTypeField)
		{
			_entityTypeField = entityTypeField;
		}

		void IPXRowSelectingSubscriber.RowSelecting(PXCache sender, PXRowSelectingEventArgs e)
		{
			SetDisplayEntityName(sender, e.Row);
		}

		void IPXRowInsertingSubscriber.RowInserting(PXCache sender, PXRowInsertingEventArgs e)
		{
			SetDisplayEntityName(sender, e.Row);
		}

		private void SetDisplayEntityName(PXCache sender, object row)
		{
			if (row == null) return;

			string relatedEntityType = sender.GetValue(row, _entityTypeField.Name) as string;
			if (!string.IsNullOrEmpty(relatedEntityType))
			{
				Type cacheType = PXBuildManager.GetType(relatedEntityType, throwOnError: false);
				if (cacheType != null)
				{
					string displayEntityName = string.Concat(cacheType.GetCustomAttribute<PXCacheNameAttribute>(false)?.Name, ":");
					sender.SetValue(row, _FieldName, displayEntityName);
				}
			}
		}
	}
}
