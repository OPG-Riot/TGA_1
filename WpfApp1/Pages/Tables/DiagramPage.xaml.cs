using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

// Алиасы, чтобы не путаться с WPF типами
using WF = System.Windows.Forms;
using Charting = System.Windows.Forms.DataVisualization.Charting;

namespace WpfApp1.Pages
{
    public partial class DiagramPage : Page
    {
        private Charting.Chart _chart;

        public DiagramPage()
        {
            InitializeComponent();
            Loaded += DiagramPage_Loaded;
        }

        private void DiagramPage_Loaded(object sender, RoutedEventArgs e)
        {
            // Инициализируем Chart (WinForms)
            _chart = new Charting.Chart();
            _chart.ChartAreas.Add(new Charting.ChartArea("area"));
            _chart.Legends.Add(new Charting.Legend("legend"));
            _chart.Dock = WF.DockStyle.Fill;
            chartHost.Child = _chart;

            // Данные для фильтров
            cbUser.ItemsSource = Entities.GetContext().User.AsNoTracking()
                .OrderBy(u => u.FIO).ToList();

            dpFrom.SelectedDate = new DateTime(DateTime.Today.Year, 1, 1);
            dpTo.SelectedDate = DateTime.Today;
            cbType.SelectedIndex = 0;

            BuildChart();
        }

        private void FilterChanged(object sender, EventArgs e)
        {
            if (!IsLoaded) return;
            BuildChart();
        }


        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            if (NavigationService?.CanGoBack == true)
                NavigationService.GoBack();
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e) => BuildChart();

        private void BuildChart()
        {
            try
            {
                _chart.Series.Clear();
                var series = new Charting.Series("s") { ChartArea = "area" };
                bool isPie = cbType.SelectedIndex == 0;
                series.ChartType = isPie ? Charting.SeriesChartType.Pie : Charting.SeriesChartType.Column;

                var ctx = Entities.GetContext();
                var q = ctx.Payment.AsNoTracking()
                                   .Include(p => p.Category)
                                   .Include(p => p.User)
                                   .AsQueryable();

                if (cbUser.SelectedValue != null)
                {
                    int uid = (int)cbUser.SelectedValue;
                    q = q.Where(p => p.UserID == uid);
                }

                DateTime? from = dpFrom.SelectedDate, to = dpTo.SelectedDate;
                if (from.HasValue) q = q.Where(p => p.Date >= from.Value);
                if (to.HasValue) q = q.Where(p => p.Date <= to.Value);

                var data = q.ToList()
                            .GroupBy(p => p.Category?.Name ?? "Без категории")
                            .Select(g => new { Category = g.Key, Sum = g.Sum(x => x.Price * x.Num) })
                            .OrderByDescending(x => x.Sum)
                            .ToList();

                foreach (var item in data)
                {
                    // AddY возвращает индекс точки
                    int idx = series.Points.AddY((double)item.Sum);
                    var point = series.Points[idx];
                    point.AxisLabel = item.Category;
                    point.LegendText = $"{item.Category} = {Math.Round((double)item.Sum, 2)}";
                }

                _chart.Series.Add(series);
                _chart.Titles.Clear();
                string userTitle = cbUser.SelectedItem is User u ? u.FIO : "Все пользователи";
                _chart.Titles.Add($"Суммы по категориям — {userTitle}");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка построения диаграммы: " + ex.Message);
            }
        }
    }
}
