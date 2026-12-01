using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using ParkingApp.Models.DTOs;
using ParkingApp.Models.Helpers;

namespace ParkingApp.Client
{
    public partial class FormHistory : Form
    {
        private const int PageSize = 25;

        private readonly HttpClient _client;
        private readonly string _apiUrl;
        private readonly JsonSerializerOptions _jsonOptions;

        private int _pageIndex;
        private HistoryPageDTO? _page;

        public FormHistory(HttpClient client, string apiUrl, JsonSerializerOptions jsonOptions)
        {
            InitializeComponent();
            _client = client;
            _apiUrl = apiUrl;
            _jsonOptions = jsonOptions;

            dgvIstoric.ColumnCount = 7;
            dgvIstoric.Columns[0].Name = "Plăcuță";
            dgvIstoric.Columns[1].Name = "Loc";
            dgvIstoric.Columns[2].Name = "Țară";
            dgvIstoric.Columns[3].Name = "Status";
            dgvIstoric.Columns[4].Name = "Intrare";
            dgvIstoric.Columns[5].Name = "Ieșire";
            dgvIstoric.Columns[6].Name = "Durată";

            chkDe.CheckedChanged += (s, e) => dtpDe.Enabled = chkDe.Checked;
            chkPana.CheckedChanged += (s, e) => dtpPana.Enabled = chkPana.Checked;

            Load += async (s, e) => await LoadHistoryAsync();
        }

        private async void btnCauta_Click(object sender, EventArgs e) => await SearchAsync();

        private Task SearchAsync()
        {
            _pageIndex = 0;
            return LoadHistoryAsync();
        }

        private async void btnAnterior_Click(object sender, EventArgs e)
        {
            _pageIndex = Math.Max(0, _pageIndex - 1);
            await LoadHistoryAsync();
        }

        private async void btnUrmator_Click(object sender, EventArgs e)
        {
            _pageIndex++;
            await LoadHistoryAsync();
        }

        private async Task LoadHistoryAsync()
        {
            try
            {
                var offset = _pageIndex * PageSize;
                var url = $"{_apiUrl}/History?plate={Uri.EscapeDataString(txtFiltruPlaca.Text)}&offset={offset}&postsPerPage={PageSize}";
                var response = await _client.GetFromJsonAsync<APIResponse<HistoryPageDTO?>>(url, _jsonOptions);
                _page = response?.data;

                // If deletions/exits shrank the data below the current page, snap back
                if (_page is not null && _page.Items.Count == 0 && _pageIndex > 0)
                {
                    _pageIndex = Math.Max(0, _page.Pagination.MaxPages - 1);
                    offset = _pageIndex * PageSize;
                    url = $"{_apiUrl}/History?plate={Uri.EscapeDataString(txtFiltruPlaca.Text)}&offset={offset}&postsPerPage={PageSize}";
                    response = await _client.GetFromJsonAsync<APIResponse<HistoryPageDTO?>>(url, _jsonOptions);
                    _page = response?.data;
                }

                lblEroare.Visible = false;
                AfiseazaPagina();
            }
            catch (Exception)
            {
                lblEroare.Text = "Nu se poate contacta API-ul de parcare.";
                lblEroare.Visible = true;
            }
        }

        private void AfiseazaPagina()
        {
            dgvIstoric.Rows.Clear();
            if (_page is null) return;

            foreach (var row in _page.Items)
            {
                var esteInauntru = row.ExitTimeUtc is null;
                var status = esteInauntru ? "Inside" : "Left";
                var iesire = esteInauntru ? "—" : TimeFormat.Local(row.ExitTimeUtc!.Value);
                var durata = esteInauntru
                    ? $"{TimeFormat.Duration(DateTime.UtcNow - row.EntryTimeUtc)} so far"
                    : TimeFormat.Duration(row.Duration!.Value);

                dgvIstoric.Rows.Add(
                    row.Plate,
                    $"S{row.SpotNumber}",
                    row.Country,
                    status,
                    TimeFormat.Local(row.EntryTimeUtc),
                    iesire,
                    durata);
            }

            var maxPages = Math.Max(1, _page.Pagination.MaxPages);
            lblPagina.Text = $"Pagina {_pageIndex + 1} din {maxPages} · {_page.Pagination.TotalCount} înregistrări";
            btnAnterior.Enabled = _pageIndex > 0;
            btnUrmator.Enabled = _pageIndex + 1 < _page.Pagination.MaxPages;
        }

        private async void btnExportCSV_Click(object sender, EventArgs e)
        {
            try
            {
                var url = BuildExportUrl();
                var bytes = await _client.GetByteArrayAsync(url);
                var caleFisier = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "history-export.csv");
                await File.WriteAllBytesAsync(caleFisier, bytes);
                MessageBox.Show($"Istoricul a fost exportat în:\n{caleFisier}", "Export CSV Reușit",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Eroare la exportul istoricului: {ex.Message}", "Eroare",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string BuildExportUrl()
        {
            var url = $"{_apiUrl}/History/export";
            var query = new System.Collections.Generic.List<string>();

            if (!string.IsNullOrWhiteSpace(txtFiltruPlaca.Text))
            {
                query.Add($"plate={Uri.EscapeDataString(txtFiltruPlaca.Text)}");
            }
            if (chkDe.Checked)
            {
                query.Add($"from={Uri.EscapeDataString(dtpDe.Value.Date.ToString("yyyy-MM-dd"))}");
            }
            if (chkPana.Checked)
            {
                // Include the entire end day.
                var endOfDay = dtpPana.Value.Date.AddDays(1).AddTicks(-1);
                query.Add($"to={Uri.EscapeDataString(endOfDay.ToString("O"))}");
            }

            return query.Count > 0 ? $"{url}?{string.Join('&', query)}" : url;
        }
    }
}
