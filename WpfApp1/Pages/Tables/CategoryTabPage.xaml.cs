using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace WpfApp1.Pages.Tables
{
    public partial class CategoryTabPage : Page
    {
        public CategoryTabPage()
        {
            InitializeComponent();
            Loaded += CategoryTabPage_Loaded;
            IsVisibleChanged += CategoryTabPage_IsVisibleChanged;
        }

        private void CategoryTabPage_Loaded(object sender, RoutedEventArgs e)
        {
            Reload();
        }

        private void CategoryTabPage_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (IsVisible) Reload();
        }

        private void Reload()
        {
            dg.ItemsSource = Entities.GetContext()
                .Category
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .ToList();
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new AddCategoryPage(null));
        }

        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            var selected = dg.SelectedItem as Category;
            if (selected == null)
            {
                MessageBox.Show("Выберите категорию.");
                return;
            }

            NavigationService?.Navigate(new AddCategoryPage(selected.ID));
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            var selected = dg.SelectedItem as Category;
            if (selected == null)
            {
                MessageBox.Show("Выберите категорию.");
                return;
            }

            if (MessageBox.Show($"Удалить категорию «{selected.Name}»?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            try
            {
                var ctx = Entities.GetContext();
                var tracked = ctx.Category.FirstOrDefault(c => c.ID == selected.ID);
                if (tracked == null)
                {
                    MessageBox.Show("Не найдено в контексте.");
                    return;
                }

                // Проверка на связанные платежи
                if (ctx.Payment.Any(p => p.CategoryID == tracked.ID))
                {
                    MessageBox.Show("Нельзя удалить: есть связанные платежи.");
                    return;
                }

                ctx.Category.Remove(tracked);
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
