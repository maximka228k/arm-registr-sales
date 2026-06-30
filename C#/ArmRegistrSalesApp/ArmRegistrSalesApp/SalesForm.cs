using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using ArmRegistrSalesApp.Models;
using ClosedXML.Excel;
using CsvHelper;
using CsvHelper.Configuration;
using Npgsql;
using NpgsqlTypes;

namespace ArmRegistrSalesApp
{
    public partial class SalesForm : Form
    {
        private readonly string _conn;

        public SalesForm()
        {
            InitializeComponent();
            _conn = ConfigurationManager.ConnectionStrings["Default"].ConnectionString;
        }

        private async void SalesForm_Load(object sender, EventArgs e)
        {
            await LoadSalesGridAsync();
        }

        private async void btnRefresh_Click(object sender, EventArgs e)
        {
            await LoadSalesGridAsync();
        }

        private void btnReport_Click(object sender, EventArgs e)
        {
            using var form = new ReportForm(_conn);
            form.ShowDialog(this);
        }

        /// <summary>
        /// Загружает сводную таблицу продаж (с раскрытыми наименованиями
        /// заказчика и продукта) в DataGridView. Выполняется асинхронно,
        /// поэтому не блокирует интерфейс на время обращения к базе данных.
        /// </summary>
        private async Task LoadSalesGridAsync()
        {
            const string sql = @"
                SELECT
                    s.contract_number  AS ""№ договора"",
                    c.org_name         AS ""Заказчик"",
                    c.org_type         AS ""Тип организации"",
                    p.product_name     AS ""Продукт"",
                    le.edition_year    AS ""Редакция"",
                    ep.price           AS ""Цена"",
                    s.quantity         AS ""Кол-во"",
                    s.status           AS ""Статус"",
                    s.contract_date    AS ""Дата договора"",
                    s.valid_from       AS ""Действует с"",
                    s.valid_until      AS ""Действует по"",
                    s.delivery_method  AS ""Доставка""
                FROM sales s
                JOIN clients c           ON c.id = s.client_id
                JOIN products p          ON p.id = s.product_id
                JOIN license_editions le ON le.id = s.edition_id
                JOIN edition_prices ep   ON ep.edition_id = s.edition_id
                ORDER BY s.contract_date DESC;";

            try
            {
                using var conn = new NpgsqlConnection(_conn);
                await conn.OpenAsync();
                using var cmd = new NpgsqlCommand(sql, conn);
                using var reader = await cmd.ExecuteReaderAsync();

                var table = new DataTable();
                table.Load(reader);
                dgvSales.DataSource = table;

                lblStatus.ForeColor = Color.DarkGreen;
                lblStatus.Text = $"Загружено записей: {table.Rows.Count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить данные из базы: " + ex.Message,
                    "Подключение к базе данных", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void btnImport_Click(object sender, EventArgs e)
        {
            if (openFileDialog1.ShowDialog() != DialogResult.OK)
                return;

            btnImport.Enabled = false;
            lblStatus.ForeColor = Color.DarkBlue;
            lblStatus.Text = "Импорт выполняется...";

            try
            {
                var (inserted, updated) = await ImportFileAsync(openFileDialog1.FileName);

                lblStatus.ForeColor = Color.DarkGreen;
                lblStatus.Text = $"Импорт завершён: добавлено {inserted}, обновлено {updated}.";

                await LoadSalesGridAsync();
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.DarkRed;
                lblStatus.Text = "Ошибка импорта.";
                MessageBox.Show(ex.Message, "Ошибка импорта файла",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnImport.Enabled = true;
            }
        }

        /// <summary>
        /// Загружает строки файла во временную таблицу staging_sales быстрым
        /// бинарным протоколом (COPY ... FROM STDIN BINARY), затем вызывает
        /// хранимую функцию merge_staging_sales(), которая распределяет
        /// данные по нормализованным таблицам без создания дублей.
        /// </summary>
        private async Task<(long Inserted, long Updated)> ImportFileAsync(string filePath)
        {
            string ext = Path.GetExtension(filePath).ToLowerInvariant();
            List<ImportRow> rows = ext == ".xlsx" ? ReadExcel(filePath) : ReadCsv(filePath);

            if (rows.Count == 0)
                throw new Exception("Файл не содержит данных для импорта.");

            int withContractDate = rows.Count(r => r.ContractDate.HasValue);
            if (withContractDate == 0)
            {
                throw new Exception(
                    $"Не удалось распознать ни одной даты договора ни в одной из {rows.Count} строк файла. " +
                    "Проверьте формат дат в столбце «Дата договора».");
            }
            if (withContractDate < rows.Count * 0.9)
            {
                var dlgResult = MessageBox.Show(
                    $"Дата договора не распознана в {rows.Count - withContractDate} из {rows.Count} строк. Продолжить импорт?",
                    "Предупреждение", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (dlgResult != DialogResult.Yes)
                    return (0, 0);
            }

            using var conn = new NpgsqlConnection(_conn);
            await conn.OpenAsync();
            using var transaction = await conn.BeginTransactionAsync();

            try
            {
                using (var truncateCmd = new NpgsqlCommand("TRUNCATE staging_sales", conn))
                {
                    await truncateCmd.ExecuteNonQueryAsync();
                }

                using (var writer = await conn.BeginBinaryImportAsync(
                    "COPY staging_sales (org_name, inn, org_type, address, phone, email, product_code, " +
                    "edition_year, price, contract_number, status, contract_date, payment_date, " +
                    "activation_date, valid_from, valid_until, quantity, license_key, delivery_method) " +
                    "FROM STDIN (FORMAT BINARY)"))
                {
                    int rowIndex = 0;
                    foreach (var r in rows)
                    {
                        try
                        {
                            await writer.StartRowAsync();
                            await writer.WriteAsync(r.OrgName ?? string.Empty);
                            await writer.WriteAsync(r.Inn ?? string.Empty);
                            await writer.WriteAsync(r.OrgType ?? string.Empty);
                            await writer.WriteAsync(r.Address ?? string.Empty);
                            await writer.WriteAsync(r.Phone ?? string.Empty);
                            await writer.WriteAsync(r.Email ?? string.Empty);
                            await writer.WriteAsync(r.ProductCode ?? string.Empty);

                            if (r.EditionYear.HasValue) await writer.WriteAsync(r.EditionYear.Value);
                            else await writer.WriteNullAsync();

                            if (r.Price.HasValue) await writer.WriteAsync(r.Price.Value, NpgsqlDbType.Numeric);
                            else await writer.WriteNullAsync();

                            await writer.WriteAsync(r.ContractNumber ?? string.Empty);
                            await writer.WriteAsync(string.IsNullOrWhiteSpace(r.Status) ? "Договор сформирован" : r.Status);

                            if (r.ContractDate.HasValue) await writer.WriteAsync(r.ContractDate.Value, NpgsqlDbType.Date);
                            else await writer.WriteNullAsync();
                            if (r.PaymentDate.HasValue) await writer.WriteAsync(r.PaymentDate.Value, NpgsqlDbType.Date);
                            else await writer.WriteNullAsync();
                            if (r.ActivationDate.HasValue) await writer.WriteAsync(r.ActivationDate.Value, NpgsqlDbType.Date);
                            else await writer.WriteNullAsync();
                            if (r.ValidFrom.HasValue) await writer.WriteAsync(r.ValidFrom.Value, NpgsqlDbType.Date);
                            else await writer.WriteNullAsync();
                            if (r.ValidUntil.HasValue) await writer.WriteAsync(r.ValidUntil.Value, NpgsqlDbType.Date);
                            else await writer.WriteNullAsync();

                            await writer.WriteAsync(r.Quantity ?? 1);

                            if (string.IsNullOrWhiteSpace(r.LicenseKey)) await writer.WriteNullAsync();
                            else await writer.WriteAsync(r.LicenseKey);

                            if (string.IsNullOrWhiteSpace(r.DeliveryMethod)) await writer.WriteNullAsync();
                            else await writer.WriteAsync(r.DeliveryMethod);
                        }
                        catch (Exception rowEx)
                        {
                            throw new Exception(
                                $"Ошибка в строке файла №{rowIndex + 2} (договор: {r.ContractNumber}, заказчик: {r.OrgName}): {rowEx.Message}",
                                rowEx);
                        }
                        rowIndex++;
                    }
                    await writer.CompleteAsync();
                }

                long inserted, updated;
                using (var mergeCmd = new NpgsqlCommand("SELECT * FROM merge_staging_sales()", conn))
                using (var reader = await mergeCmd.ExecuteReaderAsync())
                {
                    await reader.ReadAsync();
                    inserted = reader.GetInt64(0);
                    updated = reader.GetInt64(1);
                }

                await transaction.CommitAsync();
                return (inserted, updated);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        private List<ImportRow> ReadCsv(string filePath)
        {
            var rows = new List<ImportRow>();
            using var reader = new StreamReader(filePath, Encoding.GetEncoding(1251));
            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                Delimiter = ";",
                HeaderValidated = null,
                MissingFieldFound = null
            };
            using var csv = new CsvReader(reader, config);

            csv.Read();
            csv.ReadHeader();
            while (csv.Read())
            {
                rows.Add(new ImportRow
                {
                    OrgName = csv.GetField(0),
                    Inn = csv.GetField(1),
                    OrgType = csv.GetField(2),
                    Address = csv.GetField(3),
                    Phone = csv.GetField(4),
                    Email = csv.GetField(5),
                    ProductCode = csv.GetField(6),
                    EditionYear = int.TryParse(csv.GetField(7), out var ey) ? ey : (int?)null,
                    Price = decimal.TryParse(csv.GetField(8), NumberStyles.Any, CultureInfo.InvariantCulture, out var pr) ? pr : (decimal?)null,
                    ContractNumber = csv.GetField(9),
                    Status = csv.GetField(10),
                    ContractDate = ParseDate(csv.GetField(11)),
                    PaymentDate = ParseDate(csv.GetField(12)),
                    ActivationDate = ParseDate(csv.GetField(13)),
                    ValidFrom = ParseDate(csv.GetField(14)),
                    ValidUntil = ParseDate(csv.GetField(15)),
                    Quantity = int.TryParse(csv.GetField(16), out var q) ? q : (int?)null,
                    LicenseKey = csv.GetField(17),
                    DeliveryMethod = csv.GetField(18)
                });
            }
            return rows;
        }

        private List<ImportRow> ReadExcel(string filePath)
        {
            var rows = new List<ImportRow>();
            using var workbook = new XLWorkbook(filePath);
            var ws = workbook.Worksheet(1);
            bool isFirstRow = true;

            foreach (var row in ws.RowsUsed())
            {
                if (isFirstRow) { isFirstRow = false; continue; }

                rows.Add(new ImportRow
                {
                    OrgName = row.Cell(1).GetString().Trim(),
                    Inn = row.Cell(2).GetString().Trim(),
                    OrgType = row.Cell(3).GetString().Trim(),
                    Address = row.Cell(4).GetString().Trim(),
                    Phone = row.Cell(5).GetString().Trim(),
                    Email = row.Cell(6).GetString().Trim(),
                    ProductCode = row.Cell(7).GetString().Trim(),
                    EditionYear = int.TryParse(row.Cell(8).GetString().Trim(), out var ey) ? ey : (int?)null,
                    Price = decimal.TryParse(row.Cell(9).GetString().Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out var pr) ? pr : (decimal?)null,
                    ContractNumber = row.Cell(10).GetString().Trim(),
                    Status = row.Cell(11).GetString().Trim(),
                    ContractDate = ParseDate(row.Cell(12).GetString()),
                    PaymentDate = ParseDate(row.Cell(13).GetString()),
                    ActivationDate = ParseDate(row.Cell(14).GetString()),
                    ValidFrom = ParseDate(row.Cell(15).GetString()),
                    ValidUntil = ParseDate(row.Cell(16).GetString()),
                    Quantity = int.TryParse(row.Cell(17).GetString().Trim(), out var q) ? q : (int?)null,
                    LicenseKey = row.Cell(18).GetString().Trim(),
                    DeliveryMethod = row.Cell(19).GetString().Trim()
                });
            }
            return rows;
        }

        private static DateTime? ParseDate(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            text = text.Trim();

            string[] formats =
            {
                "dd.MM.yyyy",
                "d.M.yyyy",
                "dd.MM.yyyy H:mm:ss",
                "yyyy-MM-dd",
                "yyyy-MM-dd HH:mm:ss"
            };

            if (DateTime.TryParseExact(text, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
                return d;

            // запасной вариант — если формат даты в файле отличается от ожидаемого
            if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d2))
                return d2;

            return null;
        }
    }
}
