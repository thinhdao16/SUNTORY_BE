namespace CoreV2.Domain.Constants
{
    public class AppEnums
    {
        public enum OrganizationTypeUpdate
        {
            All = 0,
            OnlyInfomation = 10,
        }

        public enum ResponseResult
        {
            SUCCESS = 20,
            ERROR = 90,
        }

        public enum CacheTech
        {
            Redis,
            Memory
        }

        public enum ForgetPasswordType
        {
            Confirm = 10,
            OTP = 20,
        }

        public enum RegisterType
        {
            Confirm = 10,
            OTP = 20,
            ByPass = 30,
        }

        public enum HashCodeType
        {
            Register = 10,
            ForgetPassword = 20,
            InviteOrganization = 30,
        }

        public enum OrganizationUserRole
        {
            Master = 10,
            Controller = 50,
            Member = 100,
        }

        public enum UserStatus
        {
            Active = 10,
            ActiveSimple = 20,
            ConfirmEmail = 50,
            OTPEmail = 60,
            InActive = 90,
            Removed = 190,
        }

        public enum Gender
        {
            None = 0,
            Male = 10,
            Female = 50,
            Other = 90,
        }

        public enum NormalStatus
        {
            Active = 10,
            InActive = 90,
            Remove = 190,
        }

        public enum UserType
        {
            Admin = 10,
            Developer = 25,
            Manager = 40,
            Staff = 50,
            Owner = 75,
            Member = 90,
            PublicUser = 175,
        }

        public enum DefaultStatus
        {
            True = 1,
            False = 0,
        }

        public enum HealthConditionCategory
        {
            Pathology = 1,
            Surgery = 2,
            Order = 3,
        }

        public enum AllergyCategory
        {
            Medicine = 1,
            Food = 2,
            Order = 3,
        }

        public enum MedicationCategory
        {
            Medicine = 1,
            Supplement = 2,
        }

        public enum LifestyleCategory
        {
            Diet = 1,
            Habit = 2,
        }

        public enum ChatTypeUpdate
        {
            Chat = 0,
            Messages = 10,
        }

        public enum SeverityAllergy
        {
            Mild = 1,
            Moderate = 2,
            Severe = 3,
            Dangerous = 4
        }
        
        public enum ChatInfoType{
            UserVsUser = 10,
            UserVsBot = 20,
            Group = 30
        }

        public enum TopicType{
            MedicalSupport = 10,
            DocumentTranslation = 20,
            ProductInformation = 30,
            FoodDiscovery = 40,
            Chat = 50,
        }

        public enum MessageType{
            Text = 10,
            File = 20
        }

        public enum SenderType{
            User = 10,
            Bot = 20
        }

        public enum ChatParticipantType{
            User = 10,
            Bot = 20
        }

        public enum ChatAttachmentType{
            Image = 10,
            Video = 20,
            Audio = 30,
            File = 40
        }

        public enum ChatMessageStatusType
        {
            PENDING_MESSAGE = 10,
            FAILED_MESSAGE = 20
        }

        public enum InviteStatusType
        {
            PENDING = 10,
            ACCEPTED = 20,
            REJECTED = 30,
            EXPIRED = 40
        }

        public enum InviteType
        {
            Normal = 10,
            QRCode = 20,
            Link = 30
        }

        public enum FriendshipHistoryStatus
        {
            SentRequest = 10,
            Accepted = 20,
            Rejected = 30,
            Expired = 40,
            Unfriend = 50,
            Blocked = 60,
            Unblocked = 70,
            Muted = 80,
            UnMuted = 90
        }

        public enum RoleChat{
            Admin = 10,
            User = 20,
            Bot = 30
        }

        public enum NotificationType{
            ChatMassage = 10,
            FriendRequest = 20,
            GroupChat = 30,
        }

        public enum ChatNotificationFirebaseType
        {
            CHAT_MESSAGE = 10,
            GROUP_CHAT_CREATED = 20,
            GROUP_CHAT_UPDATED = 30,
            GROUP_CHAT_KICKED = 40,
            MEMBER_ADDED_TO_GROUP = 50,
            GROUP_MEMBERS_ADDED = 60,
            GROUP_CHAT_REMOVED = 70,
            MEMBER_REMOVED_FROM_GROUP = 80,
            GROUP_MEMBERS_REMOVED = 90,
            FRIEND_REQUEST = 100,
            FRIEND_REQUEST_ACCEPTED = 110
        }

        public enum ChatNotificationType{
            ChatMessage = 10,
            GroupChatCreated = 20,
            GroupChatUpdated = 30,
        }

        public enum GroupChatNotificationType{
            GroupChatCreated = 10,
            GroupChatUpdated = 20,
            GroupChatKicked = 30,
        }

        public enum GroupMessageType
        {
            NOTIFY_GROUP_CHAT_CREATED = 10, 
            NOTIFY_GROUP_CHAT_KICKED = 20, 
            NOTIFY_GROUP_CHAT_ADD_MEMBER = 30, 
            NOTIFY_GROUP_CHAT_USER_LEAVE_GROUP = 40, 
            NOTIFY_GROUP_CHAT_ADMIN_RENAME_GROUP = 50, 
            NOTIFY_GROUP_CHAT_ADMIN_CHANGE_AVATAR_GROUP = 60, 
            NOTIFY_GROUP_CHAT_ADMIN_LEAVE_GROUP = 70, 
            NOTIFY_GROUP_CHAT_CHANGE_ADMIN = 80,  
            NOTIFY_FRIENDLY_ACCEPTED = 90
        }

        public enum MenuTranslationStatus
        {
            Translating = 10,
            Completed = 20,
            Failed = 30,
        }
    }

    public class HealthAnalysisTimeoutException : Exception
    {
        public int TimeoutSeconds { get; }
        
        public HealthAnalysisTimeoutException(int timeoutSeconds, string message) : base(message)
        {
            TimeoutSeconds = timeoutSeconds;
        }
        
        public HealthAnalysisTimeoutException(int timeoutSeconds, string message, Exception innerException) : base(message, innerException)
        {
            TimeoutSeconds = timeoutSeconds;
        }
    }

    public class DocumentTranslationTimeoutException : Exception
    {
        public int TimeoutSeconds { get; }
        
        public DocumentTranslationTimeoutException(int timeoutSeconds, string message) : base(message)
        {
            TimeoutSeconds = timeoutSeconds;
        }
        
        public DocumentTranslationTimeoutException(int timeoutSeconds, string message, Exception innerException) : base(message, innerException)
        {
            TimeoutSeconds = timeoutSeconds;
        }
    }

    public class DrugConsultationTimeoutException : Exception
    {
        public int TimeoutSeconds { get; }
        
        public DrugConsultationTimeoutException(int timeoutSeconds, string message) : base(message)
        {
            TimeoutSeconds = timeoutSeconds;
        }
        
        public DrugConsultationTimeoutException(int timeoutSeconds, string message, Exception innerException) : base(message, innerException)
        {
            TimeoutSeconds = timeoutSeconds;
        }
    }

    public class FoodConsultationTimeoutException : Exception
    {
        public int TimeoutSeconds { get; }
        
        public FoodConsultationTimeoutException(int timeoutSeconds, string message) : base(message)
        {
            TimeoutSeconds = timeoutSeconds;
        }
        
        public FoodConsultationTimeoutException(int timeoutSeconds, string message, Exception innerException) : base(message, innerException)
        {
            TimeoutSeconds = timeoutSeconds;
        }
    }

    public class ChatAgentTimeoutException : Exception
    {
        public int TimeoutSeconds { get; }
        
        public ChatAgentTimeoutException(int timeoutSeconds, string message) : base(message)
        {
            TimeoutSeconds = timeoutSeconds;
        }
        
        public ChatAgentTimeoutException(int timeoutSeconds, string message, Exception innerException) : base(message, innerException)
        {
            TimeoutSeconds = timeoutSeconds;
        }
    }
}

