using System;

namespace ArmRegistrSalesApp.Models
{
    /// <summary>
    /// Одна строка файла импорта (CSV или Excel) с данными о продаже
    /// лицензии. Соответствует столбцам технической таблицы staging_sales.
    /// </summary>
    public class ImportRow
    {
        public string OrgName { get; set; }
        public string Inn { get; set; }
        public string OrgType { get; set; }
        public string Address { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }

        public string ProductCode { get; set; }
        public int? EditionYear { get; set; }
        public decimal? Price { get; set; }

        public string ContractNumber { get; set; }
        public string Status { get; set; }
        public DateTime? ContractDate { get; set; }
        public DateTime? PaymentDate { get; set; }
        public DateTime? ActivationDate { get; set; }
        public DateTime? ValidFrom { get; set; }
        public DateTime? ValidUntil { get; set; }
        public int? Quantity { get; set; }
        public string LicenseKey { get; set; }
        public string DeliveryMethod { get; set; }
    }
}
