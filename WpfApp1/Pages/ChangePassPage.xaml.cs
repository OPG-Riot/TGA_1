using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace WpfApp1.Pages
{
    public partial class ChangePassPage : Page
    {
        public ChangePassPage()
        {
            InitializeComponent();
        }

        // SHA1 в верхнем HEX — как в остальных местах проекта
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

        private static bool ValidatePassword(string p, out string error)
        {
            error = null;
            if (string.IsNullOrEmpty(p) || p.Length < 6)
            {
                error = "Пароль слишком короткий (минимум 6).";
                return false;
            }

            bool onlyLatinOrDigit = true, hasDigit = false;
            foreach (char ch in p)
            {
                if (char.IsDigit(ch)) hasDigit = true;
                bool isLatin = (ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z');
                if (!(isLatin || char.IsDigit(ch))) { onlyLatinOrDigit = false; break; }
            }
            if (!onlyLatinOrDigit) { error = "Только латинские буквы и цифры."; return false; }
            if (!hasDigit) { error = "Добавьте хотя бы одну цифру."; return false; }
            return true;
        }

        private void BtnChange_Click(object sender, RoutedEventArgs e)
        {
            // 1) проверим ввод
            if (string.IsNullOrWhiteSpace(tbLogin.Text) ||
                string.IsNullOrEmpty(pbOld.Password) ||
                string.IsNullOrEmpty(pbNew1.Password) ||
                string.IsNullOrEmpty(pbNew2.Password))
            {
                MessageBox.Show("Заполните все поля.");
                return;
            }

            if (pbNew1.Password != pbNew2.Password)
            {
                MessageBox.Show("Новые пароли не совпадают.");
                return;
            }

            if (!ValidatePassword(pbNew1.Password, out string err))
            {
                MessageBox.Show(err);
                return;
            }

            try
            {
                var ctx = Entities.GetContext();
                string oldHash = GetHash(pbOld.Password);

                var user = ctx.User.FirstOrDefault(u => u.Login == tbLogin.Text && u.Password == oldHash);
                if (user == null)
                {
                    MessageBox.Show("Неверный логин или текущий пароль.");
                    return;
                }

                // 2) меняем пароль
                user.Password = GetHash(pbNew1.Password);
                ctx.SaveChanges();

                MessageBox.Show("Пароль успешно изменён.");
                NavigationService?.GoBack();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка смены пароля: " + ex.Message);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e) => NavigationService?.GoBack();
    }
}
