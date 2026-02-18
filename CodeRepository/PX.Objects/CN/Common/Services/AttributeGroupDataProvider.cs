using System.Collections.Generic;
using System.Linq;
using PX.Common;
using PX.Data;
using PX.Objects.CS;
using CommonMessages = PX.Objects.CN.Common.Descriptor.SharedMessages;

namespace PX.Objects.CN.Common.Services
{
	/// <summary>
	/// Adjusts UI controls for common attributes.
	/// </summary>
	public class AttributeGroupDataProvider
	{
		private readonly PXGraph graph;

		public AttributeGroupDataProvider(PXGraph graph)
		{
			this.graph = graph;
		}

		/// <summary>
		/// Configures the type of control for default value field on adding an attribute. Should be used on
		/// FieldSelecting event for <see cref="CSAttributeGroup.defaultValue"/>.
		/// </summary>
		public PXFieldState GetNewReturnState(object returnState, CSAttributeGroup attributeGroup)
		{
			CSAttribute attribute = new PXSelect<CSAttribute>(graph).Search<CSAttribute.attributeID>(attributeGroup.AttributeID);
			var attributeDetails =
				PXSelect<CSAttributeDetail,
				Where<CSAttributeDetail.attributeID, Equal<Required<CSAttributeGroup.attributeID>>>,
				OrderBy<Asc<CSAttributeDetail.sortOrder>>>
				.Select(graph, attributeGroup.AttributeID).FirstTableItems;

			var question = attribute == null
				? null
				: new PX.CS.KeyValueHelper.Attribute(
					new PX.CS.CSAttribute().PopulateFrom(attribute),
					attributeDetails.Select(o => new PX.CS.CSAttributeDetail().PopulateFrom(o)));

			return PX.CS.KeyValueHelper.MakeFieldState(question, CommonMessages.DefaultValue, returnState, attributeGroup.Required == true ? 1 : -1);
		}
	}
}
