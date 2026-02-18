namespace PX.Objects.PR
{
	public interface IEncryptedAttribute
	{
		bool? IsEncryptionRequired { get; set; }
		bool? IsEncrypted { get; set; }
	}
}
