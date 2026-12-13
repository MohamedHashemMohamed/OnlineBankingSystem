using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace OnlineBankingSystem.Models;

public partial class Transaction
{
    
    [Key] public int TransactionsId { get; set; }

    public int SourceAccountId { get; set; }

    public int? DestinationAccountId { get; set; }

    public decimal Amount { get; set; }

    public string TransactionsType { get; set; } = null!;

    public DateTime? TransactionsTime { get; set; }

    public virtual Account SourceAccount { get; set; } = null!;
}
