using SV22T1020216.DataLayers.SQLServer;
using SV22T1020216.Models.Common;
using SV22T1020216.Models.Partner;

namespace SV22T1020216.BusinessLayer
{
    public static class PartnerDataService
    {
        #region Supplier

        public static async Task<PagedResult<Supplier>> ListSuppliersAsync(PaginationSearchInput input)
            => await new SupplierRepository(Configuration.ConnectionString).ListAsync(input);

        public static async Task<Supplier?> GetSupplierAsync(int supplierID)
            => await new SupplierRepository(Configuration.ConnectionString).GetAsync(supplierID);

        public static async Task<int> AddSupplierAsync(Supplier data)
            => await new SupplierRepository(Configuration.ConnectionString).AddAsync(data);

        public static async Task<bool> UpdateSupplierAsync(Supplier data)
            => await new SupplierRepository(Configuration.ConnectionString).UpdateAsync(data);

        public static async Task<bool> DeleteSupplierAsync(int supplierID)
        {
            var db = new SupplierRepository(Configuration.ConnectionString);
            if (await db.IsUsed(supplierID)) return false;
            return await db.DeleteAsync(supplierID);
        }

        public static async Task<bool> IsUsedSupplierAsync(int supplierID)
            => await new SupplierRepository(Configuration.ConnectionString).IsUsed(supplierID);

        #endregion

        #region Customer

        public static async Task<PagedResult<Customer>> ListCustomersAsync(PaginationSearchInput input)
            => await new CustomerRepository(Configuration.ConnectionString).ListAsync(input);

        public static async Task<Customer?> GetCustomerAsync(int customerID)
            => await new CustomerRepository(Configuration.ConnectionString).GetAsync(customerID);

        public static async Task<int> AddCustomerAsync(Customer data)
            => await new CustomerRepository(Configuration.ConnectionString).AddAsync(data);

        public static async Task<bool> UpdateCustomerAsync(Customer data)
            => await new CustomerRepository(Configuration.ConnectionString).UpdateAsync(data);

        public static async Task<bool> DeleteCustomerAsync(int customerID)
        {
            var db = new CustomerRepository(Configuration.ConnectionString);
            if (await db.IsUsed(customerID)) return false;
            return await db.DeleteAsync(customerID);
        }

        public static async Task<bool> IsUsedCustomerAsync(int customerID)
            => await new CustomerRepository(Configuration.ConnectionString).IsUsed(customerID);

        public static async Task<bool> ValidatelCustomerEmailAsync(string email, int customerID = 0)
            => await new CustomerRepository(Configuration.ConnectionString).ValidateEmailAsync(email, customerID);

        public static async Task<bool> ChangeCustomerPasswordAsync(int customerID, string newPassword)
            => await new CustomerRepository(Configuration.ConnectionString).ChangePasswordAsync(customerID, newPassword);

        #endregion

        #region Shipper

        public static async Task<PagedResult<Shipper>> ListShippersAsync(PaginationSearchInput input)
            => await new ShipperRepository(Configuration.ConnectionString).ListAsync(input);

        public static async Task<Shipper?> GetShipperAsync(int shipperID)
            => await new ShipperRepository(Configuration.ConnectionString).GetAsync(shipperID);

        public static async Task<int> AddShipperAsync(Shipper data)
            => await new ShipperRepository(Configuration.ConnectionString).AddAsync(data);

        public static async Task<bool> UpdateShipperAsync(Shipper data)
            => await new ShipperRepository(Configuration.ConnectionString).UpdateAsync(data);

        public static async Task<bool> DeleteShipperAsync(int shipperID)
        {
            var db = new ShipperRepository(Configuration.ConnectionString);
            if (await db.IsUsed(shipperID)) return false;
            return await db.DeleteAsync(shipperID);
        }

        public static async Task<bool> IsUsedShipperAsync(int shipperID)
            => await new ShipperRepository(Configuration.ConnectionString).IsUsed(shipperID);

        #endregion
    }
}
