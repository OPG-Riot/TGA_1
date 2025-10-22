using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace WpfApp1.Pages
{
    public partial class AuthPage : Page
    {
        private int _failedAttempts = 0;
        private string _captchaCode;

        public AuthPage()
        {
            InitializeComponent();

            // Таймер обновления даты и времени
            var timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            timer.Tick += (s, e) =>
            {
                txtDateTime.Text = DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss");
            };
            timer.Start();
        }

        // SHA1 в верхнем HEX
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

        private void EnsureCaptchaShown()
        {
            if (CaptchaPanel.Visibility != Visibility.Visible)
            {
                CaptchaPanel.Visibility = Visibility.Visible;
                GenerateCaptcha();
                CaptchaInput.Text = string.Empty;
            }
        }

        private void GenerateCaptcha()
        {
            const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            var rnd = new Random();
            var sb = new StringBuilder(5);
            for (int i = 0; i < 5; i++)
                sb.Append(alphabet[rnd.Next(alphabet.Length)]);

            _captchaCode = sb.ToString();
            CaptchaLabel.Text = _captchaCode;
        }

        private bool CheckCaptchaIfNeeded()
        {
            if (CaptchaPanel.Visibility != Visibility.Visible)
                return true;

            var input = (CaptchaInput.Text ?? string.Empty).Trim();
            if (!string.Equals(input, _captchaCode, StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("Неверная капча. Попробуйте ещё раз.");
                GenerateCaptcha();
                CaptchaInput.Text = string.Empty;
                return false;
            }
            return true;
        }

        private void ButtonEnter_OnClick(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TextBoxLogin.Text) || string.IsNullOrWhiteSpace(PasswordBox.Password))
            {
                MessageBox.Show("Введите логин и пароль");
                return;
            }

            // если уже были неудачные попытки — проверяем капчу
            if (_failedAttempts >= 3 && !CheckCaptchaIfNeeded())
                return;

            string hashed = GetHash(PasswordBox.Password);

            var user = Entities.GetContext().User
                .AsNoTracking()
                .FirstOrDefault(u => u.Login == TextBoxLogin.Text && u.Password == hashed);

            if (user == null)
            {
                _failedAttempts++;
                if (_failedAttempts == 3)
                {
                    MessageBox.Show("3 неудачные попытки. Подтвердите, что вы не робот.");
                    EnsureCaptchaShown();
                }
                else if (_failedAttempts > 3)
                {
                    GenerateCaptcha();
                }

                MessageBox.Show("Пользователь с такими данными не найден!");
                return;
            }

            // Успех — сбрасываем капчу
            _failedAttempts = 0;
            CaptchaPanel.Visibility = Visibility.Collapsed;
            CaptchaInput.Text = string.Empty;

            // Переход по роли
            switch (user.Role)
            {
                case "Admin":
                    NavigationService?.Navigate(new AdminPage());
                    break;
                case "User":
                default:
                    NavigationService?.Navigate(new UserPage());
                    break;
            }
        }

        private void ButtonReg_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new RegPage());
        }

        private void ButtonChangePassword_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new ChangePassPage());
        }

        private void BtnRefreshCaptcha_Click(object sender, RoutedEventArgs e)
        {
            GenerateCaptcha();
            CaptchaInput.Text = string.Empty;
        }
    }
}
