using System;
using System.Linq;
using System.Net.Mail;
using iMPrints.Domain.Constants;
using iMPrints.Domain.Dtos;

namespace iMPrints.Domain.Validation
{
    /// <summary>Shared entry rules: the desktop view can give immediate feedback; the API rechecks every write.</summary>
    public static class CrmInputValidation
    {
        // EF decimal(18,2): sixteen integral digits and two fractional digits.
        public static bool ValidAmount(decimal amount) =>
            amount >= 0 && amount <= 9999999999999999.99m && decimal.Round(amount, 2) == amount;

        // SQL DateTime2 accepts earlier dates, but the WinForms DateTimePicker cannot display them.
        // Allow valid operational/historical dates without silently changing the date.
        public static bool ValidDate(DateTime value) => value.Date >= new DateTime(1753, 1, 1) && value.Date <= new DateTime(9998, 12, 31);

        private static bool TooLong(string value, int max) => (value ?? "").Trim().Length > max;
        private static bool ValidOptionalEmail(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return true;
            string text = value.Trim();
            try { return string.Equals(new MailAddress(text).Address, text, StringComparison.OrdinalIgnoreCase); }
            catch (FormatException) { return false; }
        }

        public static string Validate(CustomerDto dto)
        {
            if (dto == null) return "Record data is required.";
            if (!dto.KeepLegacyName)
            {
                if (string.IsNullOrWhiteSpace(dto.FirstName)) return "First name is required.";
                if (string.IsNullOrWhiteSpace(dto.LastName)) return "Last name is required.";
            }
            if ((dto.KeepLegacyName || dto.KeepLegacyAddress) && dto.Id <= 0) return "New customers must use separate name and address fields.";
            if (TooLong(dto.FirstName, 80)) return "First name is too long (max 80 characters).";
            if (TooLong(dto.MiddleName, 80)) return "Middle name is too long (max 80 characters).";
            if (TooLong(dto.LastName, 80)) return "Last name is too long (max 80 characters).";
            if (TooLong(dto.Suffix, 20)) return "Suffix is too long (max 20 characters).";
            if (TooLong(dto.HouseUnit, 60)) return "House unit is too long (max 60 characters).";
            if (TooLong(dto.StreetName, 100)) return "Street name is too long (max 100 characters).";
            if (TooLong(dto.Barangay, 80)) return "Barangay is too long (max 80 characters).";
            if (TooLong(dto.City, 80)) return "City is too long (max 80 characters).";
            if (TooLong(dto.Province, 80)) return "Province is too long (max 80 characters).";
            if (TooLong(dto.PostalCode, 12)) return "Postal code is too long (max 12 characters).";
            if (TooLong(dto.Country, 60)) return "Country is too long (max 60 characters).";
            if (TooLong(dto.Email, 150)) return "Email is too long (max 150 characters).";
            if (!ValidOptionalEmail(dto.Email)) return "Enter a valid email address or leave it blank.";
            if (TooLong(dto.Phone, 30)) return "Phone is too long (max 30 characters).";
            return null;
        }

        public static string Validate(InquiryDto dto)
        {
            if (dto == null) return "Record data is required.";
            if (!ValidDate(dto.InquiryDate) || dto.InquiryDate.Date > DateTime.Today) return "Choose a valid non-future inquiry date.";
            if (dto.CustomerId <= 0) return "Please select a customer.";
            if (!Lookups.ServiceTypes.Contains(dto.ServiceRequested)) return "Please select a valid service.";
            if (!Lookups.InquiryStatuses.Contains(dto.Status)) return "Please select a valid status.";
            if ((dto.Description ?? "").Length > 1000) return "Description is too long (max 1000 characters).";
            return null;
        }

        public static string Validate(FollowUpDto dto)
        {
            if (dto == null) return "Record data is required.";
            if (!ValidDate(dto.DueDate)) return "Choose a valid follow-up due date.";
            if (TooLong(dto.Notes, 1000)) return "Notes are too long (max 1000 characters).";
            if (dto.CustomerId <= 0) return "Please select a customer.";
            if (string.IsNullOrWhiteSpace(dto.Subject)) return "Subject is required.";
            if (dto.Subject.Length > 150) return "Subject is too long (max 150 characters).";
            if (!Lookups.FollowUpStatuses.Contains(dto.Status)) return "Please select a valid status.";
            return null;
        }

        public static string Validate(LeadDto dto)
        {
            if (dto == null) return "Record data is required.";
            if (string.IsNullOrWhiteSpace(dto.FullName)) return "Lead name is required.";
            if (dto.FullName.Length > 150) return "Lead name is too long (max 150 characters).";
            if (TooLong(dto.Contact, 150)) return "Contact is too long (max 150 characters).";
            if (TooLong(dto.Notes, 1000)) return "Notes are too long (max 1000 characters).";
            if (!Lookups.ServiceTypes.Contains(dto.ServiceInterest)) return "Please select a service of interest.";
            if (!Lookups.LeadSources.Contains(dto.Source)) return "Please select a lead source.";
            if (!Lookups.LeadStages.Contains(dto.Stage)) return "Please select a pipeline stage.";
            return null;
        }

        public static string Validate(EquipmentDto dto)
        {
            if (dto == null) return "Equipment payload is required.";
            if (string.IsNullOrWhiteSpace(dto.EquipmentCode)) return "Equipment code is required.";
            if (dto.EquipmentCode.Trim().Length > 50) return "Equipment code is too long (max 50 characters).";
            if (string.IsNullOrWhiteSpace(dto.Name)) return "Name is required.";
            if (dto.Name.Trim().Length > 200) return "Name is too long (max 200 characters).";
            if (TooLong(dto.Type, 50)) return "Equipment type is too long (max 50 characters).";
            if (TooLong(dto.Model, 100)) return "Model is too long (max 100 characters).";
            if (TooLong(dto.Status, 20)) return "Status is too long (max 20 characters).";
            if (dto.NextMaintenanceDue.HasValue && !ValidDate(dto.NextMaintenanceDue.Value)) return "Choose a valid maintenance date.";
            return null;
        }

        public static string Validate(InventoryItemDto dto)
        {
            if (dto == null) return "Inventory payload is required.";
            if (string.IsNullOrWhiteSpace(dto.ItemCode)) return "Item code is required.";
            if (dto.ItemCode.Trim().Length > 50) return "Item code is too long (max 50 characters).";
            if (string.IsNullOrWhiteSpace(dto.Name)) return "Name is required.";
            if (dto.Name.Trim().Length > 200) return "Name is too long (max 200 characters).";
            if (dto.UnitPrice < 0) return "Unit price cannot be negative.";
            if (dto.QuantityOnHand < 0) return "Quantity on hand cannot be negative.";
            if (dto.ReorderLevel < 0) return "Reorder level cannot be negative.";
            if (TooLong(dto.Category, 50)) return "Category is too long (max 50 characters).";
            if (TooLong(dto.Unit, 20)) return "Unit is too long (max 20 characters).";
            if (!ValidAmount(dto.UnitPrice) || !ValidAmount(dto.QuantityOnHand) || !ValidAmount(dto.ReorderLevel))
                return "Price, quantity and reorder level must fit the database precision (up to two decimal places).";
            return null;
        }

        public static string Validate(ReturnFeedbackDto dto)
        {
            if (dto == null) return "Record data is required.";
            if (!ValidDate(dto.DateRecorded) || dto.DateRecorded.Date > DateTime.Today) return "Choose a valid non-future record date.";
            if (!dto.PrintOrderId.HasValue || dto.PrintOrderId <= 0) return "Please select a purchase order.";
            if (dto.CustomerId <= 0) return "Please select a customer.";
            if (!Lookups.FeedbackTypes.Contains(dto.Type)) return "Please select a valid type.";
            if (string.IsNullOrWhiteSpace(dto.Subject)) return "Subject is required.";
            if (dto.Subject.Length > 150) return "Subject is too long (max 150 characters).";
            if (!Lookups.FeedbackStatuses.Contains(dto.Status)) return "Please select a valid status.";
            if (dto.Rating < 0 || dto.Rating > 5) return "Rating must be from 0 to 5.";
            if ((dto.Details ?? "").Length > 1000) return "Details are too long (max 1000 characters).";
            return null;
        }
    }
}
