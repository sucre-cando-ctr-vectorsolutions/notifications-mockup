
namespace Application.Models;

public enum EmailStatus
{
    SUBMITTED = 0,
    INTRANSIT = 1,
    BOUNCE = 2,
    COMPLAINT = 3,
    DELIVERY = 4,
    DELIVERYDELAY = 5,
    REJECT = 6,
    SUPPRESSED = 7,
    ERROR = 8
}

public enum NotificationErrorCodes
{
    UNKNOWN,
    INVALID_INPUT,
    NOT_FOUND,
    UNAUTHORIZED,
    INTERNAL_ERROR,
    DUPLICATE,
    SUPPRESSED,
    SENDING_IDENTITY_NOT_VERIFIED,
    SENDING_IDENTITY_RESTRICTED,
    SENDING_IDENTITY_NOT_FOUND
}

public enum NotificationsOrderByFields
{
    CREATED_AT,
    UPDATED_AT,
    ID
}

public enum OrderByDirections
{
    ASC,
    DESC
}

public enum VerificationStatus
{
    PENDING,
    VERIFIED,
    FAILED,
    NOT_STARTED
}

public enum EmailSuppressionReason
{
    BOUNCE,
    COMPLAINT,
    MANUAL,
    OTHER
}

public enum SendingIdentityRestrictionType
{
    NO_EXTERNAL,
    INTERNAL_ONLY,
    ALLOWLIST,
    BLOCKLIST
}

public enum SendingIdentityType
{
    EMAIL,
    SMS,
    PUSH
}
