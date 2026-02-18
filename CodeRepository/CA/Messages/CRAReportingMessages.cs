using PX.Common;

namespace PX.Objects.Localizations.CA.Messages
{
	[PXLocalizable]
	public static class CRAReportingMessages
	{
		public const string FilerIllegalCharacterError = "The {0} box contains illegal characters for submission. Illegal Characters: {1}";

		public const string RecipientIllegalCharacterError = "The {0} box for the {2} vendor contains illegal characters for submission. Illegal Characters: {1}";

		public const string CountryCodeInvalid = "The transmitter's {0} box must be filled in and the value must be ISO compliant.";

		public const string FieldRequiredForSubmission = "The {0} box is required for submission.";

		public const string ContactAreaCodeRequired = "The contact's {0} box is required for submission and should be 3 digits long.";

		public const string ContactPhoneNumberRequired = "The contact's {0} box is required for submission and must be a valid phone number in 000-0000 format.";

		public const string ContactExtensionNumberInvalid = "The contact's {0} box must be a numeric between 1 and 12 digits long.";

		public const string VendorRegistrationInvalid = "The {0} vendor is configured as the {1} type but their {2} number is invalid.";

		public const string VendorNotconfigured = "The {0} box is not configured for the {1} vendor.";

		public const string MainContactLastNameInvalid = "Main contact's {2} box is required for submission for the {0} vendor configured as the {1} type.";

		public const string InvalidVendorProvincialCode = "The {0} vendor has an invalid {1} box. Valid codes: {2}.";

		public const string InvalidProvincialCode = "Invalid {0} box for submission. Valid codes are: {1}.";

		public const string InvalidVendorField = "Invalid {1} box for submission for the {0} vendor.";

		public const string InvalidField = "Invalid {0} box for submission.";
	}
}
