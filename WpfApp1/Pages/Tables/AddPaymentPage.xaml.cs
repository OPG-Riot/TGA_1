using System;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace WpfApp1.Pages.Tables
{
    public partial class AddPaymentPage : Page
    {
        private readonly int? _editId;

        public AddPaymentPage(int? paymentId)
        {
            InitializeComponent();
            _editId = paymentId;
            Loaded += AddPaymentPage_Loaded;
        }

        private void AddPaymentPage_Loaded(object sender, RoutedEventArgs e)
        {
            var ctx = Entities.GetContext();
            cbUser.ItemsSource = ctx.User.AsNoTracking().OrderBy(u => u.FIO).ToList();
            cbCategory.ItemsSource = ctx.Category.AsNoTracking().OrderBy(c => c.Name).ToList();

            if (_editId.HasValue)
            {
                title.Text = "Редактирование платежа";
                var p = ctx.Payment.AsNoTracking().FirstOrDefault(x => x.ID == _editId.Value);
                if (p != null)
                {
                    cbUser.SelectedValue = p.UserID;
                    cbCategory.SelectedValue = p.CategoryID;
                    dpDate.SelectedDate = p.Date;
                    tbName.Text = p.Name;
                    tbNum.Text = p.Num.ToString();
                    tbPrice.Text = p.Price.ToString(CultureInfo.InvariantCulture);
                }
            }
            else
            {
                title.Text = "Новый платёж";
                dpDate.SelectedDate = DateTime.Today;
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (cbUser.SelectedValue == null || cbCategory.SelectedValue == null ||
                dpDate.SelectedDate == null || string.IsNullOrWhiteSpace(tbName.Text) ||
                string.IsNullOrWhiteSpace(tbNum.Text) || string.IsNullOrWhiteSpace(tbPrice.Text))
            {
                MessageBox.Show("Заполните все поля.");
                return;
            }

            if (!int.TryParse(tbNum.Text, out int num) || num <= 0)
            {
                MessageBox.Show("Кол-во должно быть положительным целым.");
                return;
            }

            if (!decimal.TryParse(tbPrice.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal price) || price < 0)
            {
                MessageBox.Show("Цена некорректна.");
                return;
            }

            try
            {
                var ctx = Entities.GetContext();

                if (_editId.HasValue)
                {
                    var tracked = ctx.Payment.FirstOrDefault(x => x.ID == _editId.Value);
                    if (tracked == null) { MessageBox.Show("Не найдено в контексте."); return; }

                    tracked.UserID = (int)cbUser.SelectedValue;
                    tracked.CategoryID = (int)cbCategory.SelectedValue;
                    tracked.Date = dpDate.SelectedDate.Value;
                    tracked.Name = tbName.Text.Trim();
                    tracked.Num = num;
                    tracked.Price = price;
                }
                else
                {
                    ctx.Payment.Add(new Payment
                    {
                        UserID = (int)cbUser.SelectedValue,
                        CategoryID = (int)cbCategory.SelectedValue,
                        Date = dpDate.SelectedDate.Value,
                        Name = tbName.Text.Trim(),
                        Num = num,
                        Price = price
                    });
                }

                ctx.SaveChanges();
                MessageBox.Show("Сохранено.");
                NavigationService?.GoBack();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения: " + ex.Message);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e) => NavigationService?.GoBack();
    }
}
