using VillaSite360.Domain.Common;
using VillaSite360.Domain.Enums;

namespace VillaSite360.Domain.Entities;

public class TransactionType : BaseEntity
{
    public long TransactionTypeId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public TransactionDirection Direction { get; set; }
    public bool IsSystem { get; set; }
}

public class Account : BaseEntity, ISiteScoped
{
    public long AccountId { get; set; }
    public long SiteId { get; set; }
    public long? VillaId { get; set; }
    public long? OwnerId { get; set; }
    public long? TenantId { get; set; }
    public string AccountNo { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public AccountType AccountType { get; set; } = AccountType.Villa;
    public decimal OpeningBalance { get; set; }
    public bool IsActive { get; set; } = true;

    public Villa? Villa { get; set; }
    public Owner? Owner { get; set; }
    public Tenant? Tenant { get; set; }
    public ICollection<AccountTransaction> Transactions { get; set; } = new List<AccountTransaction>();
}

public class AccountTransaction : BaseEntity, ISiteScoped
{
    public long AccountTransactionId { get; set; }
    public long SiteId { get; set; }
    public long AccountId { get; set; }
    public long TransactionTypeId { get; set; }
    public DateTime TransactionDate { get; set; } = DateTime.UtcNow;
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
    public string? Description { get; set; }
    public long? DueId { get; set; }
    public long? CollectionId { get; set; }
    public long? IncomeId { get; set; }
    public long? ExpenseId { get; set; }
    public string? IdempotencyKey { get; set; }

    public Account? Account { get; set; }
    public TransactionType? TransactionType { get; set; }
}

public class DueDefinition : BaseEntity, ISiteScoped
{
    public long DueDefinitionId { get; set; }
    public long SiteId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Period { get; set; } = string.Empty; // yyyy-MM
    public DateTime DueDate { get; set; }
    public DueScope Scope { get; set; } = DueScope.AllVillas;
    public string? BlockIds { get; set; }
    public string? VillaIds { get; set; }
    public bool IsGenerated { get; set; }
    public DateTime? GeneratedDate { get; set; }
    public string? Description { get; set; }

    public ICollection<Due> Dues { get; set; } = new List<Due>();
}

public class Due : BaseEntity, ISiteScoped
{
    public long DueId { get; set; }
    public long SiteId { get; set; }
    public long VillaId { get; set; }
    public long AccountId { get; set; }
    public long? DueDefinitionId { get; set; }
    public long TransactionTypeId { get; set; }
    public string Period { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal PaidAmount { get; set; }
    public DateTime DueDate { get; set; }
    public DueStatus Status { get; set; } = DueStatus.Open;
    public decimal InterestAmount { get; set; }

    public decimal RemainingAmount => Math.Max(0, Amount + InterestAmount - PaidAmount);

    public Villa? Villa { get; set; }
    public Account? Account { get; set; }
    public DueDefinition? DueDefinition { get; set; }
    public ICollection<CollectionAllocation> Allocations { get; set; } = new List<CollectionAllocation>();
}

public class Collection : BaseEntity, ISiteScoped
{
    public long CollectionId { get; set; }
    public long SiteId { get; set; }
    public long VillaId { get; set; }
    public long AccountId { get; set; }
    public long? CashAccountId { get; set; }
    public long? BankAccountId { get; set; }
    public string ReceiptNo { get; set; } = string.Empty;
    public DateTime CollectionDate { get; set; } = DateTime.UtcNow;
    public decimal Amount { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
    public CollectionStatus Status { get; set; } = CollectionStatus.Active;
    public string? Description { get; set; }
    public DateTime? CancelledDate { get; set; }
    public string? CancelReason { get; set; }
    public long? CancelledByUserId { get; set; }
    public string? IdempotencyKey { get; set; }

    public Villa? Villa { get; set; }
    public Account? Account { get; set; }
    public ICollection<CollectionAllocation> Allocations { get; set; } = new List<CollectionAllocation>();
}

public class CollectionAllocation : BaseEntity
{
    public long CollectionAllocationId { get; set; }
    public long CollectionId { get; set; }
    public long DueId { get; set; }
    public decimal Amount { get; set; }

    public Collection? Collection { get; set; }
    public Due? Due { get; set; }
}

public class InterestParameter : BaseEntity, ISiteScoped
{
    public long InterestParameterId { get; set; }
    public long SiteId { get; set; }
    public string Name { get; set; } = "Varsayılan Gecikme Faizi";
    public decimal MonthlyRate { get; set; } = 2.5m;
    public int GraceDays { get; set; } = 5;
    public bool IsCompound { get; set; }
    public bool IsActive { get; set; } = true;
}

public class IncomeCategory : BaseEntity, ISiteScoped
{
    public long IncomeCategoryId { get; set; }
    public long SiteId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
}

public class ExpenseCategory : BaseEntity, ISiteScoped
{
    public long ExpenseCategoryId { get; set; }
    public long SiteId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
}

public class CashAccount : BaseEntity, ISiteScoped
{
    public long CashAccountId { get; set; }
    public long SiteId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal OpeningBalance { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<Income> Incomes { get; set; } = new List<Income>();
    public ICollection<Expense> Expenses { get; set; } = new List<Expense>();
    public ICollection<Collection> Collections { get; set; } = new List<Collection>();
}

public class BankAccount : BaseEntity, ISiteScoped
{
    public long BankAccountId { get; set; }
    public long SiteId { get; set; }
    public string BankName { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public string Iban { get; set; } = string.Empty;
    public string? Branch { get; set; }
    public string Currency { get; set; } = "TRY";
    public decimal OpeningBalance { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<Income> Incomes { get; set; } = new List<Income>();
    public ICollection<Expense> Expenses { get; set; } = new List<Expense>();
    public ICollection<Collection> Collections { get; set; } = new List<Collection>();
}

public class Income : BaseEntity, ISiteScoped
{
    public long IncomeId { get; set; }
    public long SiteId { get; set; }
    public long IncomeCategoryId { get; set; }
    public long? VillaId { get; set; }
    public long? CashAccountId { get; set; }
    public long? BankAccountId { get; set; }
    public DateTime IncomeDate { get; set; } = DateTime.UtcNow;
    public decimal Amount { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
    public string? Description { get; set; }
    public string? ReceiptNo { get; set; }
    public string? DocumentPath { get; set; }

    public IncomeCategory? Category { get; set; }
    public Villa? Villa { get; set; }
}

public class Expense : BaseEntity, ISiteScoped
{
    public long ExpenseId { get; set; }
    public long SiteId { get; set; }
    public long ExpenseCategoryId { get; set; }
    public long? CashAccountId { get; set; }
    public long? BankAccountId { get; set; }
    public DateTime ExpenseDate { get; set; } = DateTime.UtcNow;
    public decimal Amount { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
    public string? Vendor { get; set; }
    public string? InvoiceNo { get; set; }
    public string? Description { get; set; }
    public string? DocumentPath { get; set; }

    public ExpenseCategory? Category { get; set; }
}

public class Transfer : BaseEntity, ISiteScoped
{
    public long TransferId { get; set; }
    public long SiteId { get; set; }
    public FinancialAccountType FromType { get; set; }
    public long FromAccountId { get; set; }
    public FinancialAccountType ToType { get; set; }
    public long ToAccountId { get; set; }
    public DateTime TransferDate { get; set; } = DateTime.UtcNow;
    public decimal Amount { get; set; }
    public string? Description { get; set; }
}

public class Voucher : BaseEntity, ISiteScoped
{
    public long VoucherId { get; set; }
    public long SiteId { get; set; }
    public string VoucherNo { get; set; } = string.Empty;
    public DateTime VoucherDate { get; set; } = DateTime.UtcNow;
    public string? Description { get; set; }
    public bool IsPosted { get; set; }

    public ICollection<VoucherLine> Lines { get; set; } = new List<VoucherLine>();
}

public class VoucherLine : BaseEntity
{
    public long VoucherLineId { get; set; }
    public long VoucherId { get; set; }
    public string AccountCode { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }

    public Voucher? Voucher { get; set; }
}

public class Budget : BaseEntity, ISiteScoped
{
    public long BudgetId { get; set; }
    public long SiteId { get; set; }
    public int Year { get; set; }
    public string Category { get; set; } = string.Empty;
    public decimal PlannedAmount { get; set; }
    public string? Notes { get; set; }
}
