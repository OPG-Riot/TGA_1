using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.IO;
using System.Reflection;

namespace WpfApp1.Pages.Tables
{
    public partial class PaymentTabPage : Page
    {
        public PaymentTabPage()
        {
            InitializeComponent();
            Loaded += PaymentTabPage_Loaded;
            IsVisibleChanged += PaymentTabPage_IsVisibleChanged;
        }

        private void PaymentTabPage_Loaded(object sender, RoutedEventArgs e) => Reload();

        private void PaymentTabPage_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (IsVisible) Reload();
        }

        private void Reload()
        {
            var ctx = Entities.GetContext();
            var list = ctx.Payment.AsNoTracking()
                        .Include(p => p.User)
                        .Include(p => p.Category)
                        .ToList()
                        .Select(p => new PaymentView
                        {
                            ID = p.ID,
                            UserID = p.UserID,
                            CategoryID = p.CategoryID,
                            UserFIO = p.User?.FIO,
                            CategoryName = p.Category?.Name,
                            Date = p.Date,
                            Name = p.Name,
                            Num = p.Num,
                            Price = p.Price,
                            Total = Math.Round((double)(p.Price * p.Num), 2)
                        })
                        .OrderBy(x => x.Date)
                        .ToList();

            dg.ItemsSource = list;
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new AddPaymentPage(null));
        }

        private PaymentView GetSelected() => dg.SelectedItem as PaymentView;

        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            var pv = GetSelected();
            if (pv == null) { MessageBox.Show("Выберите запись."); return; }
            NavigationService?.Navigate(new AddPaymentPage(pv.ID));
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            var pv = GetSelected();
            if (pv == null) { MessageBox.Show("Выберите запись."); return; }

            if (MessageBox.Show($"Удалить платёж «{pv.Name}»?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

            try
            {
                var ctx = Entities.GetContext();
                var tracked = ctx.Payment.FirstOrDefault(x => x.ID == pv.ID);
                if (tracked == null) { MessageBox.Show("Не найдено в контексте."); return; }

                ctx.Payment.Remove(tracked);
                ctx.SaveChanges();
                MessageBox.Show("Удалено.");
                Reload();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка удаления: " + ex.Message);
            }
        }

        // ==== ВЫГРУЗКА В WORD/EXCEL ЧЕРЕЗ INTEROP ====

        private void BtnExportWord_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                                           $"Payments_{DateTime.Now:yyyyMMdd_HHmmss}.docx");
                ExportToWordInterop(path);
                MessageBox.Show("Документ Word создан:\n" + path);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка Word: " + ex.Message);
            }
        }

        private void BtnExportExcel_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                                           $"Payments_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
                ExportToExcelInterop(path);
                MessageBox.Show("Файл Excel создан:\n" + path);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка Excel: " + ex.Message);
            }
        }

        /// <summary>
        /// Требуются ссылки (References → Add Reference → COM):
        ///  - Microsoft Word 16.0 Object Library
        /// </summary>
        private void ExportToWordInterop(string filePath)
        {
            // собираем актуальные данные из грида
            var rows = (dg.ItemsSource as System.Collections.IEnumerable)
                        .Cast<PaymentView>()
                        .ToList();

            if (rows.Count == 0) throw new InvalidOperationException("Нет данных для выгрузки.");

            dynamic word = Activator.CreateInstance(Type.GetTypeFromProgID("Word.Application"));
            word.Visible = false;
            try
            {
                dynamic doc = word.Documents.Add();
                dynamic par = doc.Paragraphs.Add();
                par.Range.Text = "Отчёт по платежам";
                par.Range.Font.Bold = 1;
                par.Range.Font.Size = 16;
                par.Alignment = 1; // центр
                par.Range.InsertParagraphAfter();

                dynamic par2 = doc.Paragraphs.Add();
                par2.Range.Text = $"Сформировано: {DateTime.Now:dd.MM.yyyy HH:mm}";
                par2.Range.Font.Bold = 0;
                par2.Range.Font.Size = 11;
                par2.Alignment = 0; // left
                par2.Range.InsertParagraphAfter();

                // таблица
                int rowsCount = rows.Count + 1;
                int cols = 7;
                dynamic table = doc.Tables.Add(doc.Paragraphs.Add().Range, rowsCount, cols);
                table.Borders.Enable = 1;

                string[] headers = { "ID", "Пользователь", "Категория", "Дата", "Название", "Кол-во", "Цена" };
                for (int c = 1; c <= cols; c++)
                    table.Cell(1, c).Range.Text = headers[c - 1];

                for (int r = 0; r < rows.Count; r++)
                {
                    var it = rows[r];
                    int rr = r + 2;
                    table.Cell(rr, 1).Range.Text = it.ID.ToString();
                    table.Cell(rr, 2).Range.Text = it.UserFIO;
                    table.Cell(rr, 3).Range.Text = it.CategoryName;
                    table.Cell(rr, 4).Range.Text = it.Date.ToString("dd.MM.yyyy");
                    table.Cell(rr, 5).Range.Text = it.Name;
                    table.Cell(rr, 6).Range.Text = it.Num.ToString();
                    table.Cell(rr, 7).Range.Text = it.Price.ToString("0.##");
                }

                doc.SaveAs2(filePath);
                doc.Close();
            }
            finally
            {
                word.Quit(false);
            }
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            if (NavigationService?.CanGoBack == true)
                NavigationService.GoBack();
        }


        /// <summary>
        /// Требуются ссылки (References → Add Reference → COM):
        ///  - Microsoft Excel 16.0 Object Library
        /// </summary>
        private void ExportToExcelInterop(string filePath)
        {
            var rows = (dg.ItemsSource as System.Collections.IEnumerable)
                        .Cast<PaymentView>()
                        .ToList();

            if (rows.Count == 0) throw new InvalidOperationException("Нет данных для выгрузки.");

            dynamic excel = Activator.CreateInstance(Type.GetTypeFromProgID("Excel.Application"));
            excel.Visible = false;
            try
            {
                dynamic wb = excel.Workbooks.Add();
                dynamic ws = wb.ActiveSheet;

                string[] headers = { "ID", "Пользователь", "Категория", "Дата", "Название", "Кол-во", "Цена", "Сумма" };
                for (int c = 0; c < headers.Length; c++)
                    ws.Cells[1, c + 1].Value = headers[c];

                int r = 2;
                foreach (var it in rows)
                {
                    ws.Cells[r, 1].Value = it.ID;
                    ws.Cells[r, 2].Value = it.UserFIO;
                    ws.Cells[r, 3].Value = it.CategoryName;
                    ws.Cells[r, 4].Value = it.Date.ToString("dd.MM.yyyy");
                    ws.Cells[r, 5].Value = it.Name;
                    ws.Cells[r, 6].Value = it.Num;
                    ws.Cells[r, 7].Value = it.Price;
                    ws.Cells[r, 8].Value = it.Total;
                    r++;
                }

                // немного форматирования
                ws.Range["A1:H1"].Font.Bold = true;
                ws.Columns.AutoFit();

                wb.SaveAs(filePath);
                wb.Close();
            }
            finally
            {
                excel.Quit();
            }
        }

        private class PaymentView
        {
            public int ID { get; set; }
            public int UserID { get; set; }
            public int CategoryID { get; set; }
            public string UserFIO { get; set; }
            public string CategoryName { get; set; }
            public DateTime Date { get; set; }
            public string Name { get; set; }
            public int Num { get; set; }
            public decimal Price { get; set; }
            public double Total { get; set; }
        }
    }
}
