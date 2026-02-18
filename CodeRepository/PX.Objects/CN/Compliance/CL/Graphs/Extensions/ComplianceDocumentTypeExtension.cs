using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CN.Compliance.CL.DAC;
using PX.Objects.CN.Compliance.CL.Descriptor;

namespace PX.Objects.CN.Compliance.CL.Graphs.Extensions
{
	public class ComplianceDocumentTypeExtension<TGraph>: PXGraphExtension<TGraph> where TGraph: PXGraph<TGraph>
	{
		public virtual ComplianceAttributeType GetComplianceDocumentType(string type)
		{
			var select = new SelectFrom<ComplianceAttributeType>
				.Where<ComplianceAttributeType.type.IsEqual<@P.AsString>>.View(Base);

			var result = select.SelectSingle(type);

			return result;
		}

		public virtual ComplianceAttribute GetComplianceDocumentTypeValue(string type, string typeValue)
		{
			var select = new SelectFrom<ComplianceAttribute>
				.InnerJoin<ComplianceAttributeType>.On<ComplianceAttributeType.complianceAttributeTypeID.IsEqual<
					ComplianceAttribute.type>>
				.Where<ComplianceAttributeType.type.IsEqual<@P.AsString>.And<
					ComplianceAttribute.value.IsEqual<@P.AsString>>>.View(Base);

			var result = select.SelectSingle(type, typeValue);

			return result;
		}

		public virtual ComplianceAttributeType GetLienWaiverDocumentType()
		{
			return GetComplianceDocumentType(ComplianceDocumentType.LienWaiver);
		}

		public virtual ComplianceAttribute GetLienWaiverDocumentTypeValue(string typeValue)
		{
			return GetComplianceDocumentTypeValue(ComplianceDocumentType.LienWaiver, typeValue);
		}

		public virtual ComplianceAttribute GetLienWaiverConditionalPartialType()
		{
			return GetComplianceDocumentTypeValue(ComplianceDocumentType.LienWaiver,
				Constants.LienWaiverDocumentTypeValues.ConditionalPartial);
		}

		public virtual ComplianceAttribute GetLienWaiverUnconditionalPartialType()
		{
			return GetComplianceDocumentTypeValue(ComplianceDocumentType.LienWaiver,
				Constants.LienWaiverDocumentTypeValues.UnconditionalPartial);
		}

		public virtual ComplianceAttribute GetLienWaiverConditionalFinalType()
		{
			return GetComplianceDocumentTypeValue(ComplianceDocumentType.LienWaiver,
				Constants.LienWaiverDocumentTypeValues.ConditionalFinal);
		}

		public virtual ComplianceAttribute GetLienWaiverUnconditionalFinalType()
		{
			return GetComplianceDocumentTypeValue(ComplianceDocumentType.LienWaiver,
				Constants.LienWaiverDocumentTypeValues.UnconditionalFinal);
		}
	}
}
