using System;
using System.Collections.Generic;

namespace OnlineBankingSystem.Models;

public partial class Bill
{
    public int BillId { get; set; }

    public int UserId { get; set; }

    public string BillerName { get; set; } = null!;

    public string SubscriberNumber { get; set; } = null!;

    public decimal Amount { get; set; }

    public string? PaymentStatus { get; set; }

    public DateTime? PaymentDate { get; set; }

    public virtual User User { get; set; } = null!;
}
