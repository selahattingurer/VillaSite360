namespace VillaSite360.Domain.Enums;

public enum SiteStatus { Passive = 0, Active = 1 }

public enum VillaStatus { Passive = 0, Active = 1, UnderMaintenance = 2 }

public enum AccountType { Villa = 1, Owner = 2, Tenant = 3, CommonArea = 4, Other = 5 }

public enum TransactionDirection { Debit = 1, Credit = 2 }

public enum DueStatus { Open = 1, PartiallyPaid = 2, Paid = 3, Cancelled = 4 }

public enum CollectionStatus { Active = 1, Cancelled = 2 }

public enum PaymentMethod { Cash = 1, BankTransfer = 2, CreditCard = 3, Online = 4, Other = 5 }

public enum DueScope { AllVillas = 1, Block = 2, SelectedVillas = 3 }

public enum TicketStatus { Open = 1, Assigned = 2, InProgress = 3, Completed = 4, Cancelled = 5 }

public enum TicketPriority { Low = 1, Normal = 2, High = 3, Urgent = 4 }

public enum AssetStatus { Active = 1, UnderMaintenance = 2, Retired = 3 }

public enum LeaveStatus { Pending = 1, Approved = 2, Rejected = 3, Cancelled = 4 }

public enum AdvanceStatus { Pending = 1, Approved = 2, Rejected = 3, Paid = 4 }

public enum AnnouncementTarget { All = 1, Block = 2, Villas = 3, Owners = 4, Tenants = 5 }

public enum AnnouncementType { Info = 1, Warning = 2, Maintenance = 3, Finance = 4, Event = 5 }

public enum FinancialAccountType { Cash = 1, Bank = 2 }

public enum NotificationType { Info = 1, Success = 2, Warning = 3, Error = 4 }
