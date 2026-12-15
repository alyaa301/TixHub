using System;
using System.Collections.Generic;
using System.Text;
using TixHub.Modules.Identity.Contracts;
namespace TixHub.Modules.Identity.Domain
{

    internal sealed class User
    {
        public Guid Id { get; private set; }
        public string Email { get; private set; } = null!;
        public string PasswordHash { get; private set; } = null!;
        public List<string> Roles { get; private set; } = [];
        public DateTime CreatedAtUtc { get; private set; }

        private User() { }

        public static User Register(string email, string passwordHash)
        {
            return new User
            {
                Id = Guid.CreateVersion7(),
                Email = email.Trim().ToLowerInvariant(),
                PasswordHash = passwordHash,
                Roles = [Role.Customer],
                CreatedAtUtc = DateTime.UtcNow
            };
        }
        public void GrantRole(string role)
        {
            if (!Role.IsValid(role))
            {
                throw new ArgumentException($"Unknown role '{role}'.", nameof(role));
            }

            if (!Roles.Contains(role))
            {
                Roles.Add(role);
            }
        }
    }
}
