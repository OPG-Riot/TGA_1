using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace WpfApp1.Pages.Tables
{
    public partial class AddCategoryPage : Page
    {
        private readonly int? _editId;

        public AddCategoryPage(int? categoryId)
        {
            InitializeComponent();
            _editId = categoryId;
            Loaded += AddCategoryPage_Loaded;
        }

        private void AddCategoryPage_Loaded(object sender, RoutedEventArgs e)
        {
            if (_editId.HasValue)
            {
                title.Text = "Редактирование категории";
                var cat = Entities.GetContext().Category.AsNoTracking().FirstOrDefault(c => c.ID == _editId.Value);
                if (cat != null) tbName.Text = cat.Name;
            }
            else
            {
                title.Text = "Новая категория";
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            string name = (tbName.Text ?? string.Empty).Trim();
            if (name.Length == 0)
            {
                MessageBox.Show("Введите название категории.");
                return;
            }

            var ctx = Entities.GetContext();

            // Проверка уникальности (без учета регистра)
            bool exists = ctx.Category.Any(c => c.ID != (_editId ?? 0) &&
                                                c.Name.ToLower() == name.ToLower());
            if (exists)
            {
                MessageBox.Show("Категория с таким названием уже существует.");
                return;
            }

            try
            {
                if (_editId.HasValue)
                {
                    var tracked = ctx.Category.FirstOrDefault(c => c.ID == _editId.Value);
                    if (tracked == null)
                    {
                        MessageBox.Show("Не найдено в контексте.");
                        return;
                    }
                    tracked.Name = name;
                }
                else
                {
                    ctx.Category.Add(new Category { Name = name });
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

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.GoBack();
        }
    }
}
