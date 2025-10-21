using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data.Entity; // AsNoTracking
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace WpfApp1.Pages
{
    public partial class UserPage : Page
    {
        private ICollectionView _view;

        public UserPage()
        {
            InitializeComponent();
            Loaded += UserPage_Loaded;
        }

        private void UserPage_Loaded(object sender, RoutedEventArgs e)
        {
            Reload();
            cbSort.SelectedIndex = 0; // ФИО ▲
        }

        private void Reload()
        {
            var list = Entities.GetContext().User.AsNoTracking().ToList();
            _view = CollectionViewSource.GetDefaultView(list);
            _view.Filter = FilterPredicate;
            dgUsers.ItemsSource = _view;
            ApplySort();
        }

        private bool FilterPredicate(object obj)
        {
            var u = obj as User;
            if (u == null) return false;

            if (chkAdminsOnly != null && chkAdminsOnly.IsChecked == true &&
                !string.Equals(u.Role, "Admin", StringComparison.OrdinalIgnoreCase))
                return false;

            string q = (tbSearch != null ? tbSearch.Text : string.Empty);
            q = (q ?? string.Empty).Trim();
            if (q.Length > 0)
            {
                var fio = u.FIO ?? string.Empty;
                if (fio.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0)
                    return false;
            }

            return true;
        }

        private void ApplySort()
        {
            if (_view == null) return;
            using (_view.DeferRefresh())
            {
                _view.SortDescriptions.Clear();
                switch (cbSort.SelectedIndex)
                {
                    case 0:
                        _view.SortDescriptions.Add(new SortDescription(nameof(User.FIO), ListSortDirection.Ascending));
                        break;
                    case 1:
                        _view.SortDescriptions.Add(new SortDescription(nameof(User.FIO), ListSortDirection.Descending));
                        break;
                    case 2:
                        _view.SortDescriptions.Add(new SortDescription(nameof(User.Role), ListSortDirection.Ascending));
                        break;
                    case 3:
                        _view.SortDescriptions.Add(new SortDescription(nameof(User.Role), ListSortDirection.Descending));
                        break;
                }
            }
        }

        private void tbSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_view != null) _view.Refresh();
        }

        private void chkAdminsOnly_Changed(object sender, RoutedEventArgs e)
        {
            if (_view != null) _view.Refresh();
        }

        private void cbSort_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplySort();
        }

        private void btnClear_Click(object sender, RoutedEventArgs e)
        {
            tbSearch.Text = string.Empty;
            chkAdminsOnly.IsChecked = false;
            cbSort.SelectedIndex = 0;
            if (_view != null) _view.Refresh();
            ApplySort();
        }

        private void btnChangePhoto_Click(object sender, RoutedEventArgs e)
        {
            var selected = dgUsers.SelectedItem as User;
            if (selected == null)
            {
                MessageBox.Show("Выберите пользователя в таблице.");
                return;
            }

            var dlg = new OpenFileDialog
            {
                Title = "Выберите фото",
                Filter = "Картинки|*.png;*.jpg;*.jpeg;*.bmp",
                Multiselect = false
            };
            if (dlg.ShowDialog() != true) return;

            try
            {
                string imagesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images");
                if (!Directory.Exists(imagesDir)) Directory.CreateDirectory(imagesDir);

                string ext = Path.GetExtension(dlg.FileName);
                string safeLogin = (selected.Login ?? "user").Replace(" ", "_");
                string fileName = $"{safeLogin}_{DateTime.Now:yyyyMMddHHmmss}{ext}";
                string destPath = Path.Combine(imagesDir, fileName);

                File.Copy(dlg.FileName, destPath, true);

                string relative = Path.Combine("images", fileName);

                // обновляем реальную сущность из контекста (так как список был AsNoTracking)
                var tracked = Entities.GetContext().User.FirstOrDefault(u => u.ID == selected.ID);
                if (tracked == null)
                {
                    MessageBox.Show("Не удалось найти пользователя в контексте.");
                    return;
                }

                tracked.Photo = relative;
                Entities.GetContext().SaveChanges();

                MessageBox.Show("Фото обновлено.");
                Reload(); // перезагружаем таблицу
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при сохранении фото: " + ex.Message);
            }
        }
    }
}
