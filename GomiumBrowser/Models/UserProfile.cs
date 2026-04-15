using System;

namespace GomiumBrowser.Models
{
    public class UserProfile
    {
        public string Id          { get; set; } = Guid.NewGuid().ToString();
        public string Name        { get; set; } = "Guest";
        public string Email       { get; set; } = string.Empty;
        public string AvatarColor { get; set; } = "#FF1A73E8";
        public bool   IsSignedIn  { get; set; } = false;
        public bool   IsGuest     { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public string AvatarLetter => string.IsNullOrEmpty(Name) ? "G"
            : Name[0].ToString().ToUpper();
    }
}
