using System;
using System.Collections.Generic;

namespace OnlineBankingSystem.Models;

public partial class User
{
    public int UserId { get; set; }

    public string FullName { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public string UserRole { get; set; } = null!;

    public DateTime? CreateAt { get; set; }

    public bool IsPremium {  get; set; }
    public DateTime? PremiumExpiryDate { get; set; } 

    public virtual ICollection<Account> Accounts { get; set; } = new List<Account>();

    public virtual ICollection<Bill> Bills { get; set; } = new List<Bill>();
}
