using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace WpfApp1.Pages.Tables
{
    public partial class UsersTabPage : Page
    {
        public UsersTabPage()
        {
            InitializeComponent();
            Loaded += UsersTabPage_Loaded;
            IsVisibleChanged += UsersTabPage_IsVisibleChanged;
        }

        private void UsersTabPage_Loaded(object sender, RoutedEventArgs e) => Reload();

        private void UsersTabPage_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (IsVisible) Reload();
        }

        private void Reload()
        {
            dg.ItemsSource = Entities.GetContext().User
                .AsNoTracking()
                .OrderBy(u => u.FIO)
                .ToList();
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new AddUserPage(null));
        }

        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            var u = dg.SelectedItem as User;
            if (u == null)
            {
                MessageBox.Show("Выберите пользователя.");
                return;
            }

            NavigationService?.Navigate(new AddUserPage(u.ID));
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            var u = dg.SelectedItem as User;
            if (u == null)
            {
                MessageBox.Show("Выберите пользователя.");
                return;
            }

            if (MessageBox.Show($"Удалить пользователя «{u.FIO}»?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            try
            {
                var ctx = Entities.GetContext();
                var tracked = ctx.User.FirstOrDefault(x => x.ID == u.ID);
                if (tracked == null)
                {
                    MessageBox.Show("Не найдено в контексте.");
                    return;
                }

                if (ctx.Payment.Any(p => p.UserID == tracked.ID))
                {
                    MessageBox.Show("Нельзя удалить: есть связанные платежи.");
                    return;
                }

                ctx.User.Remove(tracked);
                ctx.SaveChanges();
                MessageBox.Show("Удалено.");
                Reload();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка удаления: " + ex.Message);
            }
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            if (NavigationService?.CanGoBack == true)
                NavigationService.GoBack();
            else
                MessageBox.Show("Предыдущая страница недоступна.");
        }
    }
}
