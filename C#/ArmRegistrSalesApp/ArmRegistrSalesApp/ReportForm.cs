using System;
using System.Data;
using System.Threading.Tasks;
using System.Windows.Forms;
using Npgsql;

namespace ArmRegistrSalesApp
{
    public partial class ReportForm : Form
    {
        private readonly string _connectionString;

        public ReportForm(string connectionString)
        {
            InitializeComponent();
            _connectionString = connectionString;
        }

        private async void ReportForm_Load(object sender, EventArgs e)
        {
            await LoadYearsAsync();
            if (cmbYear.SelectedItem != null)
                await CalculateAsync();
        }

        private async void btnCalculate_Click(object sender, EventArgs e)
        {
            await CalculateAsync();
        }

        /// <summary>
        /// Заполняет список годов, реально присутствующих в данных о продажах,
        /// чтобы пользователь мог выбрать только существующий отчётный период.
        /// </summary>
        private async Task LoadYearsAsync()
        {
            try
            {
                using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();
                using var cmd = new NpgsqlCommand(
                    "SELECT DISTINCT EXTRACT(YEAR FROM contract_date)::int AS y FROM sales ORDER BY y;", conn);
                using var reader = await cmd.ExecuteReaderAsync();

                cmbYear.Items.Clear();
                while (await reader.ReadAsync())
                {
                    cmbYear.Items.Add(reader.GetInt32(0));
                }
                if (cmbYear.Items.Count > 0)
                    cmbYear.SelectedIndex = cmbYear.Items.Count - 1;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось получить список годов: " + ex.Message,
                    "Отчёт по кварталам", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Аналитический запрос распределения выручки по кварталам выбранного
        /// года. Лицензия действует с valid_from по valid_until ровно 1 год;
        /// если этот период пересекается с границами квартала лишь частично,
        /// выручка признаётся пропорционально числу дней пересечения.
        /// </summary>
        private async Task CalculateAsync()
        {
            if (cmbYear.SelectedItem == null) return;
            int year = (int)cmbYear.SelectedItem;

            const string sql = @"
                WITH params AS (
                    SELECT @year AS report_year
                ),
                quarters AS (
                    SELECT
                        prm.report_year,
                        q AS quarter_num,
                        make_date(prm.report_year, (q - 1) * 3 + 1, 1) AS q_start,
                        (make_date(prm.report_year, (q - 1) * 3 + 1, 1)
                            + interval '3 month' - interval '1 day')::date AS q_end
                    FROM params prm
                    CROSS JOIN (VALUES (1),(2),(3),(4)) qs(q)
                ),
                sale_info AS (
                    SELECT
                        s.id AS sale_id, s.product_id, s.quantity,
                        s.valid_from, s.valid_until,
                        p.product_name,
                        COALESCE(ep.price, 0) AS price
                    FROM sales s
                    JOIN products p        ON p.id = s.product_id
                    JOIN edition_prices ep ON ep.edition_id = s.edition_id
                    WHERE s.valid_from IS NOT NULL AND s.valid_until IS NOT NULL
                ),
                quarter_calc AS (
                    SELECT
                        qr.quarter_num, si.product_id, si.product_name,
                        COUNT(DISTINCT si.sale_id) AS licenses_count,
                        ROUND(SUM(
                            si.price * si.quantity *
                            GREATEST(
                                (LEAST(si.valid_until, qr.q_end) - GREATEST(si.valid_from, qr.q_start) + 1), 0
                            )::numeric
                            / (si.valid_until - si.valid_from + 1)
                        ), 2) AS revenue
                    FROM quarters qr
                    CROSS JOIN sale_info si
                    WHERE si.valid_from <= qr.q_end
                      AND si.valid_until >= qr.q_start
                    GROUP BY qr.quarter_num, si.product_id, si.product_name
                )
                SELECT
                    product_name AS ""Продукт"",
                    MAX(CASE WHEN quarter_num = 1 THEN licenses_count END) AS ""Лицензии Q1"",
                    MAX(CASE WHEN quarter_num = 1 THEN revenue END)        AS ""Выручка Q1"",
                    MAX(CASE WHEN quarter_num = 2 THEN licenses_count END) AS ""Лицензии Q2"",
                    MAX(CASE WHEN quarter_num = 2 THEN revenue END)        AS ""Выручка Q2"",
                    MAX(CASE WHEN quarter_num = 3 THEN licenses_count END) AS ""Лицензии Q3"",
                    MAX(CASE WHEN quarter_num = 3 THEN revenue END)        AS ""Выручка Q3"",
                    MAX(CASE WHEN quarter_num = 4 THEN licenses_count END) AS ""Лицензии Q4"",
                    MAX(CASE WHEN quarter_num = 4 THEN revenue END)        AS ""Выручка Q4"",
                    ROUND(SUM(revenue), 2) AS ""Итого выручка за год""
                FROM quarter_calc
                GROUP BY product_id, product_name
                HAVING SUM(revenue) > 0
                ORDER BY product_name;";

            try
            {
                using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();
                using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("year", year);

                using var reader = await cmd.ExecuteReaderAsync();
                var table = new DataTable();
                table.Load(reader);
                dgvReport.DataSource = table;

                decimal total = 0;
                foreach (DataRow row in table.Rows)
                {
                    if (row["Итого выручка за год"] != DBNull.Value)
                        total += Convert.ToDecimal(row["Итого выручка за год"]);
                }
                lblTotal.Text = $"Итого за {year} год: {total:N2} \u20bd";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при расчёте отчёта: " + ex.Message,
                    "Отчёт по кварталам", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
