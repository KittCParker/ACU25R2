using PX.CCProcessingBase.Interfaces.V2;

namespace PX.Objects.AR.Repositories
{
	public interface ICCDisplayMaskService
	{
		string UseDisplayMaskForCardNumber(string aID, string aDisplayMask);
		string UseAdjustedDisplayMaskForCardNumber(string aID, string aDisplayMask);
		string UseDefaultMaskForCardNumber(string cardNbr, string cardType, MeansOfPayment? meansOfPayment);
	}
}
