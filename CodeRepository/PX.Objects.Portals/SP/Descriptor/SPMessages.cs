using PX.Common;

namespace PX.Objects.Portals
{

	[PXLocalizable]
	public static class SPMessages
	{
		//Contact
		public const string UsernameAlreadyExists = "A user with \"{0}\" username already exists.";
		public const string UsernameNotAvailable = "A user with \"{0}\" username is not available.";
		public const string UsernameFormatIncorrect = "Username must be a valid email address.";
		public const string UsernameCannotBeEmpty = "Username is required.";
		public const string ContactMustBeActive = "Enable the contact to grant user access.";
		public const string EmptyRolesWarningTitle = "User access to the Portal";
		public const string EmptyRolesWarningMessage = "This user will not be able to access the system because no roles have been assigned. Do you want to continue?";
		public const string EmptyRolesError = "Select at least one role for this user to grant access.";

		//Checkout
		public const string ShipComplete = "Ship All Items Together";
		public const string BackOrderAllowed = "Allow Partial Shipments";
		public const string CancelRemainder = "Ship Available Items Only";
		public const string ShipCompleteHint = "Ship the order only when all items are in stock.";
		public const string BackOrderAllowedHint = "Available items will be shipped as ready. Backordered items will be sent in separate shipments.";
		public const string CancelRemainderHint = "Ship in-stock items only. All unavailable items will be excluded from the order.";

		//Password
		public const string ChangePassword = "Change Password";
		public const string ChangePasswordRecoveryInfo = "Change Password Recovery Info";
		public const string CashAccountNotMatchBranch = "This Cash Account does not match selected Branch";
		public const string ResetPasswordConfirmationTitle = "Password Reset Confirmation";
		public const string ResetPasswordConfirmationMessage = "Do you want to proceed with resetting the user's password?";
		public const string ResetPasswordCompletedMessage = "Password reset request completed. An email with a link to reset the password has been sent to the user.";

		//Validation
		public const string ConfigurationError = "Configuration Error";
		public const string UrlValidation = "The URL {0} is not valid. This is an example of a valid portal URL: https://www.portal.acumatica.com.";
		public const string UrlDuplication = "The URL {0} is already in use by the {1} Portal. Each portal URL must be unique within a tenant.";
		public const string RecoveryInformationUpdated = "The recovery information has been updated.";
		public const string ResovleErrorsAndTryAgain = "Resolve the errors and try again.";
		public const string PasswordChangedSuccessfully = "The password has been changed successfully.";
		public const string UnableToPayDocument = "The {0} document cannot be paid. Contact your system administrator.";

		//Case
		public const string ReopenCase = "Reopen Case";
		public const string CloseCase = "Close Case";
		public const string AreYouSureToReopenThisCase = "Do you want to reopen this case?";
		public const string AreYouSureToCloseThisCase = "Do you want to close this case?";
		public const string CustomerHasReturnOrderWarning = "This customer already has at least one open return order.";
		public const string Case = "Portal Case";

		//Action
		public const string Save = "Save";
		public const string Cancel = "Cancel";

		//Catalog
		public const string InStock = "In Stock";
		public const string InStockWithQty = "In Stock: {0}";
		public const string OutOfStock = "Out Of Stock";
		public const string AnyAvailability = "All Availability";
		public const string AddToCart = "Add To Cart";
		public const string Remove = "Remove";
		public const string MoreThanAvailable = "You are ordering more than is in stock. We will process your order as soon as possible.";
		public const string ItemAddedToCart = "The item has been added to the cart.";
		public const string PriceFormat = "{0}{1}";

		//Cart
		public const string ClearCart = "Clear Cart";
		public const string ClearCartMessage = "Are you sure you want to clear the cart? All items will be removed.";
		public const string ViewPackages = "View Packages";
		public const string SPInventoryCartItem = "Products added to the shopping cart.";
		public const string SOOrder = "Portal Sales Order";

		//Invoices
		public const string ValueWithCurrency = "{0} {1}";
		public const string ARPayment = "Portal AR Payment";

		//Technical
		public const string AttributeCannotBeBound = "The attribute {0} is being used without the prerequisite {1} on the field {2}.{3}.";

		//Statement
		public const string Statement = "Portal AR Statement";

		//Payments
		public const string PaymentError = "The payment cannot be processed. Use a different payment method.";
		
		//Landing page
		public const string TopMessage = "";
		public const string BrowseCatalog = "Browse Catalog";
	}
}
