using Microsoft.Win32;
using System;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace WpfApp1.Pages
{
    public partial class RegPage : Page
    {
        // исходный путь выбранной пользователем картинки (до копирования)
        private string _selectedPhotoSourcePath;

        public RegPage()
        {
            InitializeComponent();
            comboBxRole.SelectedIndex = 0;
            // превью по умолчанию (если есть images/default.png)
            TryShowPreview(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images", "default.png"));
        }

        // SHA1 в верхнем HEX (как в методичке)
        public static string GetHash(string password)
        {
            using (var sha = SHA1.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
                var sb = new StringBuilder(bytes.Length * 2);
                foreach (var b in bytes) sb.Append(b.ToString("X2"));
                return sb.ToString();
            }
        }

        private void btnPickPhoto_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "Выберите фото",
                Filter = "Картинки|*.png;*.jpg;*.jpeg;*.bmp",
                Multiselect = false
            };
            if (dlg.ShowDialog() == true)
            {
                _selectedPhotoSourcePath = dlg.FileName;
                TryShowPreview(_selectedPhotoSourcePath);
            }
        }

        private void TryShowPreview(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.UriSource = new Uri(path, UriKind.Absolute);
                    bmp.EndInit();
                    bmp.Freeze();
                    imgPreview.Source = bmp;
                }
            }
            catch { /* ignore */ }
        }

        private void regButton_Click(object sender, RoutedEventArgs e)
        {
            // 1) все поля заполнены
            if (string.IsNullOrWhiteSpace(txtbxLog.Text) ||
                string.IsNullOrWhiteSpace(txtbxFIO.Text) ||
                string.IsNullOrWhiteSpace(passBxFrst.Password) ||
                string.IsNullOrWhiteSpace(passBxScnd.Password))
            {
                MessageBox.Show("Заполните все поля!");
                return;
            }

            // 2) логин уникален
            var exists = Entities.GetContext().User
                .AsNoTracking()
                .FirstOrDefault(u => u.Login == txtbxLog.Text);
            if (exists != null)
            {
                MessageBox.Show("Пользователь с таким логином уже существует!");
                return;
            }

            // 3) правила пароля
            string p = passBxFrst.Password;

            if (p.Length < 6)
            {
                MessageBox.Show("Пароль слишком короткий, минимум 6 символов!");
                return;
            }

            bool onlyLatinAndDigits = true;
            bool hasDigit = false;

            foreach (char ch in p)
            {
                if (char.IsDigit(ch)) hasDigit = true;

                bool isLatinLetter = (ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z');
                if (!(isLatinLetter || char.IsDigit(ch)))
                {
                    onlyLatinAndDigits = false;
                    break;
                }
            }

            if (!onlyLatinAndDigits)
            {
                MessageBox.Show("Используйте только латинские буквы и цифры!");
                return;
            }

            if (!hasDigit)
            {
                MessageBox.Show("Пароль должен содержать хотя бы одну цифру!");
                return;
            }

            // 4) совпадение паролей
            if (passBxFrst.Password != passBxScnd.Password)
            {
                MessageBox.Show("Пароли не совпадают!");
                return;
            }

            // 5) подготовим путь фото (если пользователь выбрал)
            string relativePhoto = null;
            try
            {
                if (!string.IsNullOrWhiteSpace(_selectedPhotoSourcePath) && File.Exists(_selectedPhotoSourcePath))
                {
                    string imagesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images");
                    if (!Directory.Exists(imagesDir)) Directory.CreateDirectory(imagesDir);

                    // формируем понятное имя файла: login_yyyyMMddHHmmss.ext
                    string ext = Path.GetExtension(_selectedPhotoSourcePath);
                    string safeLogin = txtbxLog.Text.Replace(" ", "_");
                    string fileName = $"{safeLogin}_{DateTime.Now:yyyyMMddHHmmss}{ext}";
                    string destPath = Path.Combine(imagesDir, fileName);

                    File.Copy(_selectedPhotoSourcePath, destPath, true);

                    // относительный путь, который будем хранить в БД
                    relativePhoto = Path.Combine("images", fileName);
                }
            }
            catch
            {
                // не критично – просто оставим без фото
                relativePhoto = null;
            }

            // 6) добавление пользователя
            string role = (comboBxRole.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "User";

            var user = new User
            {
                Login = txtbxLog.Text,
                Password = GetHash(passBxFrst.Password),
                Role = role,
                FIO = txtbxFIO.Text,
                Photo = relativePhoto // может быть null
            };

            Entities.GetContext().User.Add(user);
            Entities.GetContext().SaveChanges();

            MessageBox.Show("Пользователь успешно зарегистрирован!");
            NavigationService?.Navigate(new AuthPage());
        }
    }
}
