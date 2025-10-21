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

namespace WpfApp1.Pages.Tables
{
    public partial class AddUserPage : Page
    {
        private readonly int? _editId;
        private string _selectedPhotoSourcePath;
        private string _existingPhotoPath; // если редактируем

        public AddUserPage(int? userId)
        {
            InitializeComponent();
            _editId = userId;
            Loaded += AddUserPage_Loaded;
            cbRole.SelectedIndex = 0;
        }

        private void AddUserPage_Loaded(object sender, RoutedEventArgs e)
        {
            // превью default
            TryShowPreview(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images", "default.png"));

            if (_editId.HasValue)
            {
                title.Text = "Редактирование пользователя";
                var u = Entities.GetContext().User.AsNoTracking().FirstOrDefault(x => x.ID == _editId.Value);
                if (u != null)
                {
                    tbLogin.Text = u.Login;
                    tbFio.Text = u.FIO;
                    _existingPhotoPath = u.Photo;
                    if (!string.IsNullOrWhiteSpace(u.Photo))
                    {
                        var abs = Path.IsPathRooted(u.Photo) ? u.Photo :
                                  Path.Combine(AppDomain.CurrentDomain.BaseDirectory, u.Photo);
                        TryShowPreview(abs);
                    }
                    // роль
                    if (string.Equals(u.Role, "Admin", StringComparison.OrdinalIgnoreCase)) cbRole.SelectedIndex = 1;
                    else cbRole.SelectedIndex = 0;

                    // пароли оставляем пустыми — смена пароля только если пользователь введёт новые
                }
            }
            else
            {
                title.Text = "Новый пользователь";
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
            catch { }
        }

        private static string GetHash(string password)
        {
            using (var sha = SHA1.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
                var sb = new StringBuilder(bytes.Length * 2);
                foreach (var b in bytes) sb.Append(b.ToString("X2"));
                return sb.ToString();
            }
        }

        private void BtnPickPhoto_Click(object sender, RoutedEventArgs e)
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

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            // 1) базовая валидация
            if (string.IsNullOrWhiteSpace(tbLogin.Text) ||
                string.IsNullOrWhiteSpace(tbFio.Text))
            {
                MessageBox.Show("Заполните логин и ФИО.");
                return;
            }

            var ctx = Entities.GetContext();

            // уникальность логина
            bool loginTaken = ctx.User.Any(u => u.ID != (_editId ?? 0) &&
                                                u.Login.ToLower() == tbLogin.Text.ToLower());
            if (loginTaken)
            {
                MessageBox.Show("Логин уже занят.");
                return;
            }

            // обработка фото (копируем в images)
            string relativePhoto = _existingPhotoPath;
            try
            {
                if (!string.IsNullOrWhiteSpace(_selectedPhotoSourcePath) && File.Exists(_selectedPhotoSourcePath))
                {
                    string imagesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images");
                    if (!Directory.Exists(imagesDir)) Directory.CreateDirectory(imagesDir);

                    string ext = Path.GetExtension(_selectedPhotoSourcePath);
                    string safeLogin = tbLogin.Text.Replace(" ", "_");
                    string fileName = $"{safeLogin}_{DateTime.Now:yyyyMMddHHmmss}{ext}";
                    string destPath = Path.Combine(imagesDir, fileName);

                    File.Copy(_selectedPhotoSourcePath, destPath, true);
                    relativePhoto = Path.Combine("images", fileName);
                }
            }
            catch { }

            string role = (cbRole.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "User";

            try
            {
                if (_editId.HasValue)
                {
                    var tracked = ctx.User.FirstOrDefault(x => x.ID == _editId.Value);
                    if (tracked == null) { MessageBox.Show("Не найдено в контексте."); return; }

                    tracked.Login = tbLogin.Text;
                    tracked.FIO = tbFio.Text;
                    tracked.Role = role;
                    tracked.Photo = relativePhoto;

                    // смена пароля — только если введены оба поля
                    if (!string.IsNullOrEmpty(pbPass1.Password) || !string.IsNullOrEmpty(pbPass2.Password))
                    {
                        if (pbPass1.Password != pbPass2.Password)
                        {
                            MessageBox.Show("Пароли не совпадают.");
                            return;
                        }
                        if (!ValidatePassword(pbPass1.Password, out string err))
                        {
                            MessageBox.Show(err); return;
                        }
                        tracked.Password = GetHash(pbPass1.Password);
                    }
                }
                else
                {
                    // для нового пользователя пароль обязателен
                    if (string.IsNullOrEmpty(pbPass1.Password) || pbPass1.Password != pbPass2.Password)
                    {
                        MessageBox.Show("Введите пароль и подтвердите его.");
                        return;
                    }
                    if (!ValidatePassword(pbPass1.Password, out string err))
                    {
                        MessageBox.Show(err); return;
                    }

                    ctx.User.Add(new User
                    {
                        Login = tbLogin.Text,
                        FIO = tbFio.Text,
                        Role = role,
                        Photo = relativePhoto,
                        Password = GetHash(pbPass1.Password)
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

        private bool ValidatePassword(string p, out string error)
        {
            error = null;
            if (p.Length < 6) { error = "Пароль слишком короткий (мин. 6)."; return false; }
            bool onlyLatinOrDigit = true, hasDigit = false;
            foreach (char ch in p)
            {
                if (char.IsDigit(ch)) hasDigit = true;
                bool isLatin = (ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z');
                if (!(isLatin || char.IsDigit(ch))) { onlyLatinOrDigit = false; break; }
            }
            if (!onlyLatinOrDigit) { error = "Только латиница и цифры."; return false; }
            if (!hasDigit) { error = "Добавьте хотя бы одну цифру."; return false; }
            return true;
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e) => NavigationService?.GoBack();
    }
}
