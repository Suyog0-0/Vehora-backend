namespace VehoraBackend.DTOs;

// Auth
public record LoginRequest(string Email, string Password);
public record LoginResponse(string Token, string Role, string FullName, int StaffId);

// Staff
public record CreateStaffRequest(string FullName, string Email, string Password, string Role, string Phone);
public record UpdateStaffRequest(string FullName, string Email, string Role, string Phone, bool IsActive);
public record StaffResponse(int Id, string FullName, string Email, string Role, string Phone, bool IsActive, DateTime CreatedAt);

// Parts
public record CreatePartRequest(string Name, string Category, decimal Price, int StockQuantity, string? Description);
public record UpdatePartRequest(string Name, string Category, decimal Price, int StockQuantity, string? Description);
public record PartResponse(int Id, string Name, string Category, decimal Price, int StockQuantity, string? Description, DateTime UpdatedAt);

// Vendors
public record CreateVendorRequest(string Name, string ContactPerson, string Phone, string Email, string Address);
public record UpdateVendorRequest(string Name, string ContactPerson, string Phone, string Email, string Address);
public record VendorResponse(int Id, string Name, string ContactPerson, string Phone, string Email, string Address, DateTime CreatedAt);

// Customers
public record CreateCustomerRequest(string FullName, string Phone, string Email, string Address, string VehicleNumber, string VehicleMake, string VehicleModel, int VehicleYear);
public record UpdateCustomerRequest(string FullName, string Phone, string Email, string Address, string VehicleNumber, string VehicleMake, string VehicleModel, int VehicleYear);
public record CustomerResponse(int Id, string FullName, string Phone, string Email, string Address, string VehicleNumber, string VehicleMake, string VehicleModel, int VehicleYear, string RegisteredBy, DateTime CreatedAt);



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
public record TopSpenderResponse(
    int CustomerId,
    string FullName,
    string Phone,
    string Email,
    decimal TotalSpent,
    int TotalInvoices
);


public record RegularCustomerResponse(
    int CustomerId,
    string FullName,
    string Phone,
    string Email,
    int PurchaseCount,
    DateTime LastPurchaseDate
);


public record OverdueCreditResponse(
    int CustomerId,
    string FullName,
    string Phone,
    string Email,
    decimal OutstandingAmount,
    int OldestOverdueDays
);




