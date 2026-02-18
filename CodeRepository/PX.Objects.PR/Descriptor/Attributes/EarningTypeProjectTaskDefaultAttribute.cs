using System;
using PX.Data;
using PX.Objects.EP;
using PX.Objects.PM;

namespace PX.Objects.PR
{
	public class EarningTypeProjectTaskDefaultAttribute : PXEventSubscriberAttribute, IPXFieldUpdatedSubscriber
	{
		private Type _ProjectField;
		private Type _ProjectTaskField;
		private Type _CertifiedJobField;

		public EarningTypeProjectTaskDefaultAttribute(Type projectField, Type projectTaskField, Type certifiedJobField)
		{
			_ProjectField = projectField;
			_ProjectTaskField = projectTaskField;
			_CertifiedJobField = certifiedJobField;
		}

		public void FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			EPEarningType earningType = PXSelectorAttribute.Select(sender, e.Row, _FieldName) as EPEarningType;
			if (earningType?.ProjectID != null)
			{
				sender.SetValue(e.Row, _ProjectField.Name, earningType.ProjectID);
				sender.SetValue(e.Row, _ProjectTaskField.Name, earningType.TaskID);
				sender.SetValue(e.Row, _CertifiedJobField.Name, PMProject.PK.Find(sender.Graph, earningType.ProjectID)?.CertifiedJob);
			}
		}
	}
}
