namespace LostAndFound.Models
{
    public static class Roles
    {
        public const string User = "User";
        public const string Admin = "Admin";
    }

    public static class ItemStatus
    {
        public const string Open = "Open";           // lost item, no possible match yet
        public const string Unclaimed = "Unclaimed"; // found item, no possible match yet
        public const string Matched = "Matched";     // has at least one possible match
        public const string Returned = "Returned";
    }

    public static class ClaimStatus
    {
        public const string Pending = "Pending";
        public const string Approved = "Approved";
        public const string Rejected = "Rejected";
    }

    // "Item Type" in the screens
    public static class Categories
    {
        public static readonly string[] All =
        {
            "Bag", "Books/Notebooks", "Clothing", "Electronics", "ID/Cards",
            "Keys", "Wallet/Money", "Water Bottle", "Umbrella", "Other"
        };
    }

    public static class ItemColors
    {
        public static readonly string[] All =
        {
            "Black", "White", "Gray", "Brown", "Red", "Orange", "Yellow", "Green",
            "Blue", "Purple", "Pink", "Gold", "Silver", "Multicolor", "Other"
        };
    }

    // Campus locations (dropdown). Edit this list to match your school.
    // Keep "Other" last: it is never counted as a location match.
    public static class Locations
    {
        public static readonly string[] All =
        {
            "Main Gate / Guard House", "Lobby / Reception", "Library", "Cafeteria / Canteen",
            "Classroom", "Computer Laboratory", "Faculty Room",
            "Registrar's Office", "Guidance / Admin Office", "Hallway", "Stairs",
            "Restroom", "Gym", "Parking Area", "Outside the Campus", "Other"
        };
    }
}