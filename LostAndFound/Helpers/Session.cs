namespace LostAndFound.Helpers
{
    public static class Session
    {
        public static int UserId { get; set; }
        public static string FullName { get; set; }
        public static string Role { get; set; }
        public static bool LoggedOut { get; set; }

        public static bool IsLoggedIn
        {
            get { return UserId > 0; }
        }

        public static void Clear()
        {
            UserId = 0;
            FullName = null;
            Role = null;
            LoggedOut = false;
        }
    }
}