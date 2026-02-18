using PX.Data;
using System;
using System.Collections;

namespace PX.Objects.AR
{
	public class ECMCertificateTemplateSelectorAttribute : PXCustomSelectorAttribute
	{
		public ECMCertificateTemplateSelectorAttribute()
			: base(typeof(CertificateTemplate.templateID), typeof(CertificateTemplate.templateName))
		{
		}
		public ECMCertificateTemplateSelectorAttribute(Type type)
			: base(type)
		{
		}
		protected IEnumerable GetRecords()
		{
			foreach (CertificateTemplate template in _Graph.Caches[typeof(CertificateTemplate)].Cached)
			{
				yield return template;
			}
		}
	}
}
