using System.Data;
using System.Text;
using LostAndFound.Data;

namespace LostAndFound.Helpers
{
    public static class ItemInfo
    {
        public static string Lost(int id)
        {
            var dt = Db.Query(
                "SELECT i.*, u.FullName AS Reporter FROM LostItems i JOIN Users u ON u.Id = i.ReportedById WHERE i.Id = @p0", id);
            if (dt.Rows.Count == 0) return "(lost report not found)";
            return Format("LOST ITEM", dt.Rows[0], "LocationLost", "DateLost", "Lost at", "Date lost", "Owner");
        }

        public static string Found(int id)
        {
            var dt = Db.Query(
                "SELECT i.*, u.FullName AS Reporter FROM FoundItems i JOIN Users u ON u.Id = i.ReportedById WHERE i.Id = @p0", id);
            if (dt.Rows.Count == 0) return "(found report not found)";
            return Format("FOUND ITEM", dt.Rows[0], "LocationFound", "DateFound", "Found at", "Date found", "Found by");
        }

        private static string Format(string heading, DataRow r, string locCol, string dateCol,
                                     string locLabel, string dateLabel, string whoLabel)
        {
            var sb = new StringBuilder();
            sb.AppendLine(heading);
            sb.AppendLine("Item: " + V(r["Title"]));
            sb.AppendLine("Item type: " + V(r["Category"]));
            sb.AppendLine("Color: " + V(r["Color"]));
            sb.AppendLine("Brand: " + V(r["Brand"]));
            sb.AppendLine("Content: " + V(r["Content"]));
            sb.AppendLine("Other details: " + V(r["Description"]));
            sb.AppendLine(locLabel + ": " + V(r[locCol]));
            sb.AppendLine(dateLabel + ": " + V(r[dateCol]));
            sb.AppendLine(whoLabel + ": " + V(r["Reporter"]));
            sb.AppendLine("Status: " + V(r["Status"]));
            return sb.ToString();
        }

        private static string V(object o)
        {
            var s = (o == null || o == System.DBNull.Value) ? "" : o.ToString().Trim();
            return s == "" ? "-" : s;
        }
    }
}