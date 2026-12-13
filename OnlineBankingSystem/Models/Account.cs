using System;
using System.Collections.Generic;

namespace OnlineBankingSystem.Models;

public partial class Account
{
    public int AccountId { get; set; }

    public int UserId { get; set; }

    public string AccountNumber { get; set; } = null!;

    public string AccountType { get; set; } = null!;

    public decimal? Balance { get; set; }

    public string? AccountStatus { get; set; }

    public virtual ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();

    public virtual User User { get; set; } = null!;
}
