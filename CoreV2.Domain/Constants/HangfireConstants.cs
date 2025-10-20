namespace CoreV2.Domain.Constants
{
    public class HangfireConstants
    {
        public static readonly string LLMQueue = "llm_queue";
        public static readonly string FunctionQueue = "function_queue";
        public static readonly string SyncQueue = "sync_queue";
        public static readonly string EmailQueue = "email_queue";

        public const string ChatMessageJobQueue = "chat_message_job_queue";

        public static readonly string[] Queues = new[] { LLMQueue, FunctionQueue, EmailQueue };
    }
}

