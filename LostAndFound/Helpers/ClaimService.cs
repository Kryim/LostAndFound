using System;
using LostAndFound.Data;
using LostAndFound.Models;

namespace LostAndFound.Helpers
{
    public static class ClaimService
    {
        // Validates and submits a claim for a found item. Returns true if a claim was created.
        public static bool Submit(int foundId)
        {
            int uid = Session.UserId;
            var dt = Db.Query("SELECT * FROM FoundItems WHERE Id = @p0", foundId);

            if (dt.Rows.Count == 0 || dt.Rows[0]["Status"].ToString() == ItemStatus.Returned)
            {
                UI.Error("This item is not available to claim.");
                return false;
            }
            if (Convert.ToInt32(dt.Rows[0]["ReportedById"]) == uid)
            {
                UI.Error("You can't claim an item you reported as found.");
                return false;
            }
            if (Db.Count("SELECT COUNT(*) FROM ClaimRequests WHERE FoundItemId = @p0 AND ClaimantId = @p1 AND Status = @p2",
                    foundId, uid, ClaimStatus.Pending) > 0)
            {
                UI.Error("You already have a pending claim for this item.");
                return false;
            }

            var proof = UI.Prompt("Claim item", "Prove it's yours: color, brand, contents, marks");
            if (string.IsNullOrWhiteSpace(proof)) return false;

            Db.Insert("INSERT INTO ClaimRequests (FoundItemId, ClaimantId, Proof, Status, CreatedAt) VALUES (@p0, @p1, @p2, @p3, @p4)",
                foundId, uid, proof, ClaimStatus.Pending, Db.Now());
            NotificationHelper.NotifyAdmins(Session.FullName + " submitted a claim for a found item (" + dt.Rows[0]["Title"] + ").");

            UI.Info("Claim submitted. An admin will review it and verify your details.");
            return true;
        }
    }
}