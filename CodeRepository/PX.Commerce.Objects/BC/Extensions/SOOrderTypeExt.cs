using PX.Commerce.Core;
using PX.Data;
using PX.Objects.SO;
using PX.SM;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace PX.Commerce.Objects
{
	public class SOOrderTypeMaintExt : PXGraphExtension<SOOrderTypeMaint>
	{
		protected virtual void _(Events.FieldVerifying<SOOrderType, SOOrderTypeExt.encryptAndPseudonymizePII> e)
		{
			if (e.NewValue != null)
			{
				if ((bool)e.NewValue)
				{
					ValidateCertificate(e.Row);
				}
			}
		}
		public void ValidateCertificate(IBqlTable row)
		{
			try
			{
				bool invalid = false;
				PreferencesSecurity security = new PXSetup<PreferencesSecurity>(Base).Current;
				if (security?.DBCertificateName != null)
				{
					PXDBCryptStringAttribute.SetDecrypted<Certificate.password>(Base.Caches[typeof(CetrificateFile)], true);

					CetrificateFile certificate = PXSelect<CetrificateFile, Where<CetrificateFile.name, Equal<Required<Certificate.name>>>>.Select(Base, security.DBCertificateName);
					if (certificate != null)
					{
						UploadFileRevision revision = PXSelectJoin<UploadFileRevision,
						InnerJoin<UploadFile,
							On<UploadFile.fileID, Equal<UploadFileRevision.fileID>,
								And<UploadFile.lastRevisionID, Equal<UploadFileRevision.fileRevisionID>>>>,
						Where<UploadFile.fileID, Equal<Required<UploadFile.fileID>>>>
					.Select(Base, certificate.FileID);

						if (revision != null)
						{
							X509Certificate2 certificatefile = new X509Certificate2(revision.Data, certificate.Password,
								X509KeyStorageFlags.MachineKeySet | X509KeyStorageFlags.PersistKeySet | X509KeyStorageFlags.Exportable);

							if (certificatefile?.PrivateKey != null && certificatefile.PrivateKey.KeySize < 2048) invalid = true;
							if (certificatefile?.PublicKey?.Key == null || (certificatefile?.PublicKey?.Key != null && certificatefile?.PublicKey?.Key.KeySize < 2048)) invalid = true;


						}
						else invalid = true;
					}
					else invalid = true;
				}
				else invalid = true;
				if (invalid) throw new PXSetPropertyException(row, BCMessages.CertificateNotValid);
			}
			catch (CryptographicException e)
			{
				// Acuminator disable once PX1050 HardcodedStringInLocalizationMethod
				// Acuminator disable once PX1051 NonLocalizableString
				throw new PXSetPropertyException(row, e.Message);
			}
		}
	}
}
