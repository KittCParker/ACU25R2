using PX.Data;
using System.Collections;
namespace PX.Objects.AR
{
	public class ECMExemptionReasonSelectorAttribute : PXCustomSelectorAttribute
	{
		public ECMExemptionReasonSelectorAttribute()
			: base(typeof(CertificateReason.reasonID), typeof(CertificateReason.reasonName))
		{
		}

		protected IEnumerable GetRecords()
		{
			foreach (CertificateReason reason in _Graph.Caches[typeof(CertificateReason)].Cached)
			{
				yield return reason;
			}
		}
	}
}
