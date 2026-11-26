using System;
using System.Data;
using LostAndFound.Data;
using LostAndFound.Models;

namespace LostAndFound.Helpers
{
    public static class NotificationHelper
    {
        public static void Notify(int userId, string message)
        {
            Db.Execute("INSERT INTO Notifications (UserId, Message, IsRead, CreatedAt) VALUES (@p0, @p1, 0, @p2)",
                userId, message, Db.Now());
        }

        public static void NotifyAdmins(string message)
        {
            var admins = Db.Query("SELECT Id FROM Users WHERE Role = @p0", Roles.Admin);
            foreach (DataRow r in admins.Rows)
                Notify(Convert.ToInt32(r["Id"]), message);
        }
    }
}