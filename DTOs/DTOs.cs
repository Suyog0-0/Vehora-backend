namespace VehoraBackend.DTOs;

// Auth
public record LoginRequest(string Email, string Password);
public record LoginResponse(string Token, string Role, string FullName, int StaffId);

// Customer self-registration (public endpoint)
public record CustomerRegisterRequest(
    string FullName,
    string Phone,
    string Email,
    string Password,
    string Address,
    string VehicleNumber,
    string VehicleMake,
    string VehicleModel,
    int VehicleYear
);

// Staff
public record CreateStaffRequest(string FullName, string Email, string Password, string Role, string Phone);
public record UpdateStaffRequest(string FullName, string Email, string Role, string Phone, bool IsActive);
public record StaffResponse(int Id, string StaffId, string FullName, string Email, string Role, string Phone, bool IsActive, DateTime CreatedAt, bool IsDefault);

// Parts
public record CreatePartRequest(string Name, string Category, decimal Price, int StockQuantity, string? Description);
public record UpdatePartRequest(string Name, string Category, decimal Price, int StockQuantity, string? Description);
public record PartResponse(int Id, string Name, string Category, decimal Price, int StockQuantity, string? Description, DateTime UpdatedAt);

// Parts available summary for customer dashboard
public record PartsAvailableSummaryResponse(int TotalAvailableParts);

// Vendors
public record CreateVendorRequest(string Name, string ContactPerson, string Phone, string Email, string Address);
public record UpdateVendorRequest(string Name, string ContactPerson, string Phone, string Email, string Address);
public record VendorResponse(int Id, string VendorId, string Name, string ContactPerson, string Phone, string Email, string Address, DateTime CreatedAt, bool IsDefault);

// Vendor names list
public record VendorNameItem(string Name);
public record VendorNamesResponse(List<VendorNameItem> Vendors);

// Customers (admin-managed)
public record CreateCustomerRequest(string FullName, string Phone, string Email, string Password, string Address, string VehicleNumber, string VehicleMake, string VehicleModel, int VehicleYear);
public record UpdateCustomerRequest(string FullName, string Phone, string Email, string Address, string VehicleNumber, string VehicleMake, string VehicleModel, int VehicleYear, bool ChangePassword, string? CurrentPassword, string? NewPassword, string? ConfirmNewPassword);
public record CustomerResponse(int Id, string CustomerId, string FullName, string Phone, string Email, string Address, string VehicleNumber, string VehicleMake, string VehicleModel, int VehicleYear, string RegisteredBy, DateTime CreatedAt, bool IsDefault);

// Customer's own profile — includes ProfilePictureUrl
public record CustomerProfileResponse(
    int Id,
    string CustomerId,
    string FullName,
    string Email,
    string Phone,
    string Address,
    string VehicleNumber,
    string VehicleMake,
    string VehicleModel,
    int VehicleYear,
    string RegisteredBy,
    DateTime CreatedAt,
    string? ProfilePictureUrl,
    bool IsDefault
);

public record UpdateCustomerProfileRequest(
    string FullName,
    string Phone,
    string Email,
    string Address,
    string VehicleNumber,
    string VehicleMake,
    string VehicleModel,
    int VehicleYear,
    string? CurrentPassword,
    string? NewPassword
);

// Financial Reports
public record FinancialReportResponse(
    string Period,
    decimal TotalRevenue,
    decimal TotalExpenses,
    decimal NetProfit,
    int TotalSalesInvoices,
    int TotalPurchaseInvoices
);

// Customer Reports
public record TopSpenderResponse(int CustomerId, string FullName, string Phone, string Email, decimal TotalSpent, int TotalInvoices);
public record RegularCustomerResponse(int CustomerId, string FullName, string Phone, string Email, int PurchaseCount, DateTime LastPurchaseDate);
public record OverdueCreditResponse(int CustomerId, string FullName, string Phone, string Email, decimal OutstandingAmount, int OldestOverdueDays);

// Service Appointments
public record CreateServiceAppointmentRequest(DateTime ScheduledDate, string ServiceType, string VehicleDetails, string? Notes);
public record UpdateServiceAppointmentRequest(DateTime ScheduledDate, string ServiceType, string VehicleDetails, string? Notes);
public record ServiceAppointmentResponse(int Id, DateTime ScheduledDate, string ServiceType, string VehicleDetails, string Status, string? Notes, DateTime CreatedAt, DateTime UpdatedAt);

// Part Requests
public record CreatePartRequestRequest(string PartName, string Category, string? Manufacturer, string? PartNumber, string VehicleCompatibility, int QuantityRequested, decimal? MaxPrice, string? Description);
public record UpdatePartRequestRequest(string PartName, string Category, string? Manufacturer, string? PartNumber, string VehicleCompatibility, int QuantityRequested, decimal? MaxPrice, string? Description);
public record PartRequestResponse(int Id, string PartName, string Category, string? Manufacturer, string? PartNumber, string VehicleCompatibility, int QuantityRequested, decimal? MaxPrice, string? Description, string Status, DateTime CreatedAt, DateTime UpdatedAt);

// Service Reviews
public record CreateServiceReviewRequest(int Rating, string Title, string ReviewText, bool WouldRecommend, string? ServiceType);
public record UpdateServiceReviewRequest(int Rating, string Title, string ReviewText, bool WouldRecommend, string? ServiceType);
public record ServiceReviewResponse(int Id, int Rating, string Title, string ReviewText, bool WouldRecommend, string? ServiceType, bool IsApproved, DateTime CreatedAt, DateTime UpdatedAt);

// Customer History
public record CustomerServiceHistoryItem(int Id, DateTime ServiceDate, string ServiceType, string Status, decimal? Cost);
public record CustomerPurchaseHistoryItem(int Id, string PartName, string Category, int Quantity, decimal UnitPrice, decimal TotalPrice, DateTime PurchaseDate);
public record CustomerHistoryResponse(List<CustomerServiceHistoryItem> ServiceHistory, List<CustomerPurchaseHistoryItem> PurchaseHistory);

// API Response Wrapper
public record ApiResponse<T>(bool Success, string Message, T Data, DateTime Timestamp);

// Purchase Invoices
public record CreatePurchaseInvoiceRequest(int VendorId, DateTime InvoiceDate, string? Notes, List<CreatePurchaseInvoiceItemRequest> Items);
public record CreatePurchaseInvoiceItemRequest(int PartId, int Quantity, decimal UnitPrice);
public record PurchaseInvoiceItemResponse(int Id, int PartId, string PartName, string PartCategory, int Quantity, decimal UnitPrice, decimal TotalPrice);
public record PurchaseInvoiceResponse(int Id, int VendorId, string VendorName, string CreatedByName, DateTime InvoiceDate, decimal TotalAmount, string? Notes, DateTime CreatedAt, List<PurchaseInvoiceItemResponse> Items);

// Sales Invoices
public record CreateSalesInvoiceRequest(int CustomerId, DateTime InvoiceDate, bool IsPaid, string? Notes, List<CreateSalesInvoiceItemRequest> Items);
public record CreateSalesInvoiceItemRequest(int PartId, int Quantity, decimal UnitPrice);
public record SalesInvoiceItemResponse(int Id, int PartId, string PartName, string PartCategory, int Quantity, decimal UnitPrice, decimal TotalPrice);
public record SalesInvoiceResponse(int Id, int CustomerId, string CustomerName, string CustomerPhone, string VehicleNumber, string CreatedByName, DateTime InvoiceDate, decimal SubTotal, decimal DiscountAmount, decimal TotalAmount, bool IsPaid, string? Notes, DateTime CreatedAt, bool EmailSent, DateTime? EmailSentAt, string? EmailSentTo, List<SalesInvoiceItemResponse> Items);

// Profile
public record ProfileResponse(int Id, string FullName, string Email, string Phone, string Role, bool IsActive, DateTime CreatedAt, bool IsDefault);
public record UpdateProfileRequest(string FullName, string Email, string Phone, string? CurrentPassword, string? NewPassword);

public record SendInvoiceEmailRequest(string? ToEmail);

public record SendInvoiceEmailResponse(
    int InvoiceId,
    string SentTo,
    DateTime SentAt,
    string Message
);
