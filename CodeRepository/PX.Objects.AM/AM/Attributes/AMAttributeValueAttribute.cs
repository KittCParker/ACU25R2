using System;
using System.Linq;
using PX.Common;
using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.AM.Attributes
{
    public class AMAttributeValueAttribute : PXEventSubscriberAttribute, IPXFieldSelectingSubscriber, IPXFieldVerifyingSubscriber, IPXExceptionHandlingSubscriber
    {
        private Type _AttributeIDField;
        private Type _IsRequiredField;
        public int AnswerValueLength = 60;
        public Type AnswerValueField;

        public AMAttributeValueAttribute(Type attributeIDField)
        {
            _AttributeIDField = attributeIDField;
        }

        public AMAttributeValueAttribute(Type attributeIDField, Type isRequiredField)
        {
            _AttributeIDField = attributeIDField;
            _IsRequiredField = isRequiredField;
        }

		public virtual void FieldSelecting(PXCache sender, PXFieldSelectingEventArgs e)
		{
			if (e.Row == null)
				return;

			var attributeID = (string)sender.GetValue(e.Row, _AttributeIDField.Name);
			if (attributeID == null || Messages.SelectorFormula.Equals(attributeID))
				return;

			CSAttribute attribute = new PXSelect<CSAttribute>(sender.Graph).Search<CSAttribute.attributeID>(attributeID);
			var attributeDetails =
				PXSelect<CSAttributeDetail,
				Where<CSAttributeDetail.attributeID, Equal<Required<CSAttributeGroup.attributeID>>,
					And<CSAttributeDetail.disabled, Equal<False>>>,
				OrderBy<Asc<CSAttributeDetail.sortOrder>>>
				.Select(sender.Graph, attributeID).FirstTableItems;

			var question = attribute == null
				? null
				: new PX.CS.KeyValueHelper.Attribute(
					new PX.CS.CSAttribute().PopulateFrom(attribute),
					attributeDetails.Select(o => new PX.CS.CSAttributeDetail().PopulateFrom(o)));

			bool? isRequired = _IsRequiredField == null ? false : (bool?)sender.GetValue(e.Row, _IsRequiredField.Name);

			e.ReturnState = PX.CS.KeyValueHelper.MakeFieldState(question, AnswerValueField?.Name ?? "Value", e.ReturnState, isRequired == true ? 1 : -1);
		}

		public virtual void FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			var value = (string)e.NewValue;
			var oldValue = (string)sender.GetValue(e.Row, FieldName);
			var attributeID = (string)sender.GetValue(e.Row, _AttributeIDField.Name);
			if (value == null || attributeID == null || Messages.SelectorFormula.Equals(attributeID)) return;

			CSAttributeDetail detail = CSAttributeDetail.PK.Find(sender.Graph, attributeID, value);			
			if(detail != null && detail.Disabled.GetValueOrDefault())
			{
				e.NewValue = oldValue;
				sender.RaiseExceptionHandling(FieldName, e.Row, null, new PXException(Messages.AttrNotCopiedValueDisabled, attributeID));
			}
		}

        public virtual void ExceptionHandling(PXCache sender, PXExceptionHandlingEventArgs e)
		{
			var state = sender.GetStateExt(e.Row, FieldName);
			if((sender.Graph.IsImport || sender.Graph.IsContractBasedAPI || sender.Graph.IsCopyPasteContext)
				&& state is PXStringState stringState
				&& stringState.Value is string val
				&& stringState.HasFixedValuesList()
				&& stringState.ExclusiveValues
				&& !stringState.ValueLabelDic.TryGetValue(val, out _))
			{
				var attributeID = (string)sender.GetValue(e.Row, _AttributeIDField.Name);
				var exception = new PXException(Messages.AttrNotCopiedValueDisabled, attributeID);
				if (!exception.Message.Equals(e.Exception.Message))
				{
					e.Cancel = true;
					sender.RaiseExceptionHandling(FieldName, e.Row, null, exception);
				}
			}
		}
    }
}
