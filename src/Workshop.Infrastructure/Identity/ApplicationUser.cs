using Microsoft.AspNetCore.Identity;

namespace Workshop.Infrastructure.Identity
{
    // A person who logs in (Manager or Accountant). User name, password hash and the other login
    // fields come from IdentityUser; FullName is the Persian name shown in the user menu.
    public class ApplicationUser : IdentityUser<long>
    {
        public string FullName { get; private set; }
        public List<IdentityUserRole<long>> UserRoles { get; private set; }

        public ApplicationUser(string userName, string fullName) : base(userName)
        {
            FullName = fullName;
            UserRoles = new List<IdentityUserRole<long>>();
        }

        // The role row is added through the user, so the user and its role are saved with one SaveChanges.
        public void AddRole(long roleId)
        {
            UserRoles.Add(new IdentityUserRole<long> { RoleId = roleId });
        }
    }
}
